using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
[assembly:AssemblyTitle("Svara Studio")]
[assembly:AssemblyProduct("Svara Studio")]
[assembly:AssemblyVersion("3.2.0.0")]
[assembly:AssemblyFileVersion("3.2.0.0")]

partial class Audio {
 const int SampleRate=48000, Frames=480;
 [DllImport(lib)]static extern int waveOutPause(IntPtr h);
 [DllImport(lib)]static extern int waveOutRestart(IntPtr h);
 [DllImport(lib)]static extern int waveOutGetNumDevs();
 [DllImport(lib)]static extern int waveOutGetDevCapsW(UIntPtr id,out Caps c,int size);
 public static string[] Outputs(){
  int count=waveOutGetNumDevs();var names=new List<string>{"Windows default"};
  for(uint i=0;i<count;i++){
   Caps c;int code=waveOutGetDevCapsW((UIntPtr)i,out c,84);
   names.Add(code==0?c.name:"Output "+(i+1));
  }return names.ToArray();
 }
 // Audio-thread resources. No WPF, file IO or native allocation in the fill loop.
 readonly object gate=new object();
 readonly AutoResetEvent wake=new AutoResetEvent(false);
 readonly ManualResetEvent ready=new ManualResetEvent(false);
 Thread worker;
 volatile bool shutdown;
 public volatile string Problem;
 public volatile int CompletedBlocks,Starved;
 [DllImport("avrt.dll",CharSet=CharSet.Unicode)] static extern IntPtr AvSetMmThreadCharacteristics(string task,ref uint index);
 [DllImport("avrt.dll")] static extern bool AvRevertMmThreadCharacteristics(IntPtr handle);
 public volatile int EffectiveDepth;
 public volatile bool Scheduled;
 int pressure;
 public volatile int LargestBatch;
 void ObserveQueue(int remaining,bool active){
  if(!active)return;
  if(remaining==0){Starved++;pressure=2;}
  else if(remaining==1)pressure++;else pressure=0;
  if(pressure>=2){EffectiveDepth=EffectiveDepth<7?7:9;pressure=0;}
 }
 public int OutputIndex=-1,Depth=5;
 public volatile int Volume=46;
 public volatile bool Loop,Paused;
 public volatile int Peak,Position;
 public volatile bool HasTrack;
 readonly short[] pcmOut=new short[Frames*2];
 readonly double[] tones=new double[Frames];
 readonly double[] left=new double[Frames],right=new double[Frames];
 readonly Voice[] bank=new Voice[48];
 static readonly float[] table=Enumerable.Range(0,16384).Select(i=>(float)Math.Sin(i*Math.PI/8192)).ToArray();
 static double Sine(double p){return table[((int)p)&16383];}
 struct Voice {public double velocity,step,decay,level;public int note,pos,total,release;}
 uint noiseSeed=14451;
 double gainNow,masterRamp,previousLeft,previousRight;
 byte[] track;
 int playIndex,trackChannels;
 bool timing,pattern;
 int tempo=72,clockStep,beatMask0,beatMask1,beatMask2;
 double nextTick;
 public volatile int ClockIndex;
 public bool StartOutput(){
  if(worker!=null&&worker.IsAlive)return Problem==null&&!shutdown;
  Problem=null;shutdown=false;ready.Reset();
  worker=new Thread(StreamLoop){Name="Svara playback",IsBackground=true,Priority=ThreadPriority.AboveNormal};worker.Start();
  return ready.WaitOne(1700)&&Problem==null;
 }
 void StreamLoop(){
  IntPtr mm=IntPtr.Zero;uint index=0;pressure=0;EffectiveDepth=Depth;LargestBatch=0;Block[] blocks=new Block[9];int prepared=0;
  try{
   Format f=new Format(SampleRate);f.ch=2;f.align=4;f.bytes=SampleRate*4;
   Check(waveOutOpen(out output,OutputIndex,ref f,wake.SafeWaitHandle.DangerousGetHandle(),IntPtr.Zero,0x50000));
   for(int i=0;i<blocks.Length;i++){
    var b=new Block(Frames*4);blocks[i]=b;Check(waveOutPrepareHeader(output,b.p,size));prepared++;}
   try{mm=AvSetMmThreadCharacteristics("Pro Audio",ref index);Scheduled=mm!=IntPtr.Zero;}catch{Scheduled=false;}
   ready.Set();int first=0,queued=0,idle=0;bool priming=false;
   while(!shutdown){
    bool active;lock(gate)active=HasWork();
    if(!active&&queued==0){wake.WaitOne(250);continue;}
    int was=queued;
    while(queued>0&&blocks[first].Done){first=(first+1)%blocks.Length;queued--;CompletedBlocks++;}
    if(queued<was){
     if(active&&idle==0){
      LargestBatch=Math.Max(LargestBatch,was-queued);
      if(queued<=2||was-queued>=3)EffectiveDepth=Math.Max(EffectiveDepth,queued<=1?9:7);
      ObserveQueue(queued,true);
     }
    }
    if(active)idle=0;
    if(HasTrack&&EffectiveDepth<5)EffectiveDepth=5;
    while(queued<EffectiveDepth&&!shutdown){
     lock(gate){
      if(HasWork())idle=0;else if(++idle>8)break;
      Fill();
     }
     if(queued==0){Check(waveOutPause(output));priming=true;}
     var b=blocks[(first+queued)%blocks.Length];
     Marshal.Copy(pcmOut,0,b.data,pcmOut.Length);
     Check(waveOutWrite(output,b.p,size));queued++;
    }
    if(priming){Check(waveOutRestart(output));priming=false;}
    wake.WaitOne(queued>0?5:40);
   }
  }catch(Exception e){Problem=e.Message;}
  finally{
   if(mm!=IntPtr.Zero)AvRevertMmThreadCharacteristics(mm);Scheduled=false;
   if(output!=IntPtr.Zero){
    waveOutReset(output);
    for(int i=0;i<blocks.Length;i++)if(blocks[i]!=null&&(i>=prepared||waveOutUnprepareHeader(output,blocks[i].p,size)==0))blocks[i].Free();
    waveOutClose(output);output=IntPtr.Zero;
   }ready.Set();
  }
 }
 bool HasWork(){
  if(timing||pattern||(track!=null&&!Paused)||masterRamp>0)return true;
  for(int i=0;i<bank.Length;i++)if(bank[i].total>0)return true;return false;
 }
 void Insert(int note,double gain,int delay){
  int ix=0;double quiet=double.MaxValue;
  for(int i=0;i<bank.Length;i++){
   if(bank[i].total==0){ix=i;break;}
   if(bank[i].level<quiet){quiet=bank[i].level;ix=i;}
  }
  double freq=note>=0?Pitch.Hz(note):note==-1?1010:note==-2?760:60;
  int total=note>=0?53280:note>=-2?3200:note==-3?15000:10560;
  bank[ix]=new Voice{note=note,step=freq*16384/SampleRate,level=gain,pos=-delay,total=total,
    release=note>=0?4100:660,velocity=gain,decay=Math.Exp(-(note>=0?4.3:note>=-2?74:note==-3?16:note==-4?27:68)/SampleRate)};
 }
 public bool Sound(int[] notes,double gain){
  if(!StartOutput())return false;lock(gate){foreach(int n in notes)Insert(n,gain/Math.Sqrt(notes.Length),0);}
  wake.Set();return true;
 }
 public void Rhythm(bool click,bool grid,int bpm,int m0,int m1,int m2){
  if((click||grid)&&!StartOutput())return;
  lock(gate){
   if(timing==click&&pattern==grid&&tempo==bpm&&m0==beatMask0&&m1==beatMask1&&m2==beatMask2)return;
   if((!timing&&!pattern)||grid!=pattern){nextTick=0;clockStep=0;}
   timing=click;pattern=grid;tempo=bpm;beatMask0=m0;beatMask1=m1;beatMask2=m2;
  }wake.Set();
 }
 void Schedule(){
  if(!timing&&!pattern)return;
  while(nextTick<Frames){
   int at=(int)Math.Round(nextTick);ClockIndex=clockStep;
   if(timing&&clockStep%4==0)Insert(clockStep==0?-1:-2,.15,at);
   if(pattern){
    int bit=1<<clockStep;
    if((beatMask0&bit)!=0)Insert(-3,.31,at);
    if((beatMask1&bit)!=0)Insert(-4,.24,at);
    if((beatMask2&bit)!=0)Insert(-5,.17,at);
   }
   nextTick+=15.0*SampleRate/tempo;clockStep=(clockStep+1)%16;
  }nextTick-=Frames;
 }
 void Voices(){
  Array.Clear(tones,0,Frames);
  for(int i=0;i<bank.Length;i++){
   Voice v=bank[i];if(v.total==0)continue;
   for(int j=0;j<Frames&&v.pos<v.total;j++,v.pos++){
    if(v.pos<0)continue;
    double p=v.pos*v.step,x;
    if(v.note>=0){
     x=.82*Sine(p)+((v.note<115)?.16*Sine(p*2):0)+((v.note<105)?.048*Sine(p*3):0);
    }else if(v.note>=-2)x=.68*Sine(p);
    else if(v.note==-3)x=Sine(p+19100*(1-Math.Exp(-v.pos/920.0)));
    else{
     noiseSeed=unchecked(noiseSeed*1664525u+1013904223u);
     x=(noiseSeed/2147483648.0-1)*.63+(v.note==-4?.32*Sine(p*3):0);
    }
    double up=Math.Min(1,v.pos/(v.note>=0?315.0:80.0));
    double down=Math.Min(1,(v.total-v.pos)/(double)v.release);
    tones[j]+=x*v.level*(up*up*(3-2*up))*(down*down*(3-2*down));v.level*=v.decay;
   }
   if(v.pos>=v.total)v.total=0;bank[i]=v;
  }
 }
 static double ReadSample(byte[] b,int p){return (short)(b[p]|(b[p+1]<<8))/32768.0;}
 void Fill(){
  Schedule();Voices();double target=Volume*.01,peak=0;
  for(int j=0;j<Frames;j++){
   double l=0,r=0;
   if(track!=null&&!Paused){
    int offset=44+playIndex*2*trackChannels;
    double ramp=Math.Min(1,Math.Min(playIndex,(track.Length-offset)/(2*trackChannels))/300.0);
    l=ramp*ReadSample(track,offset);r=trackChannels==1?l:ramp*ReadSample(track,offset+2);
    if(offset+trackChannels*2>=track.Length){
     if(Loop)playIndex=0;else{track=null;HasTrack=false;}
    }else playIndex++;
   }
   if(masterRamp>0){
    double weight=masterRamp/360.0;
    l=l*(1-weight)+previousLeft*weight;r=r*(1-weight)+previousRight*weight;masterRamp--;
   }
   left[j]=(tones[j]+l);right[j]=(tones[j]+r);
   gainNow+=(target-gainNow)*.009;
   double lv=Math.Tanh(left[j]*gainNow)*.73,rv=Math.Tanh(right[j]*gainNow)*.73;
   peak=Math.Max(peak,Math.Max(Math.Abs(lv),Math.Abs(rv)));
   pcmOut[2*j]=(short)(lv*32767);pcmOut[2*j+1]=(short)(rv*32767);
  }
  Position=playIndex;Peak=(int)(100*peak);
 }
 void SmoothStop(){
  previousLeft=left[Frames-1];previousRight=right[Frames-1];masterRamp=360;
  Array.Clear(bank,0,bank.Length);
 }
 public void PlayFile(byte[] wav,bool loop,int offset=0){
  if(wav==null||wav.Length<=44||BitConverter.ToInt32(wav,24)!=48000||!(wav[22]==1||wav[22]==2)||wav[34]!=16)throw new ArgumentException("Invalid playback format");
  if(!StartOutput())throw new Exception(Problem??"Could not open the output device");
  lock(gate){SmoothStop();track=wav;trackChannels=wav[22];Position=playIndex=Math.Max(0,Math.Min((wav.Length-44)/(2*trackChannels)-1,offset));Loop=loop;Paused=false;HasTrack=true;}wake.Set();
 }
 public void PauseTrack(){
  lock(gate){if(track==null)return;SmoothStop();Paused=!Paused;}wake.Set();
 }
 public void Silence(){
  lock(gate){SmoothStop();HasTrack=false;Paused=false;track=null;Position=playIndex=0;timing=pattern=false;}
  wake.Set();
 }
 public void ResetOutput(){
  Silence();shutdown=true;wake.Set();
  if(worker!=null){if(!worker.Join(1800)){Problem="Output is busy. Close Svara and try again.";return;}worker=null;}
  EffectiveDepth=Starved=CompletedBlocks=Peak=0;Problem=null;
 }
 public void Dispose(){
  Stop();ResetOutput();if(worker==null){wake.Dispose();ready.Dispose();}GC.KeepAlive(callback);
 }
}
