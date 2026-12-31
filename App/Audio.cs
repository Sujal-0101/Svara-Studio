using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Linq;

class Pitch {
 public static string[] Names="C C♯ D D♯ E F F♯ G G♯ A A♯ B".Split(' ');
 public static string Name(int n){return Names[n%12]+(n/12-1);}
 public static double Hz(double n){return 440*Math.Pow(2,(n-69)/12.0);}
 public static double Number(double h){return 69+12*Math.Log(h/440,2);}
 public double level, confidence;
 readonly double[] diff=new double[256];
 readonly double[] raw=new double[256];
 // YIN on 12 kHz samples. Use a fixed window so long lags are comparable.
 public double Find(double[] x,double threshold) {
  const int N=500, last=220;
  double power=0; for(int i=0;i<N;i++) power+=x[i]*x[i];
  level=Math.Sqrt(power/N); confidence=0; if(level<threshold)return 0;
  double total=0;diff[0]=1;
  for(int k=1;k<=last;k++){
   double d=0;for(int i=0;i<N;i++){double e=x[i]-x[i+k];d+=e*e;}
   raw[k]=d;total+=d;diff[k]=total>1e-12?d*k/total:1;
  }
  int p=0;
  for(int k=8;k<last;k++) if(diff[k]<0.16 && diff[k]<=diff[k-1]){
   while(k<last && diff[k+1]<diff[k])k++;
   p=k;break;
  }
  if(p==0 || p>=last)return 0;
  double a=raw[p-1],b=raw[p],c=raw[p+1];
  double delta=(a-c)/(2*(a-2*b+c)+1e-20);
  confidence=1-diff[p];return 12000/(p+Math.Max(-.5,Math.Min(.5,delta)));
 }
}

partial class Audio : IDisposable {
 [StructLayout(LayoutKind.Sequential,Pack=2)]
 struct Format {public ushort tag,ch;public int rate,bytes;public ushort align,bits,extra;
  public Format(int sr){tag=ch=1;rate=sr;bytes=sr*2;align=2;bits=16;extra=0;}}
 [StructLayout(LayoutKind.Sequential)]
 struct Header {public IntPtr data;public int length,recorded;public IntPtr user;public int flags,loops;public IntPtr next,res;}
 [StructLayout(LayoutKind.Sequential,CharSet=CharSet.Unicode)]
 struct Caps {public ushort mid,pid;public uint version;[MarshalAs(UnmanagedType.ByValTStr,SizeConst=32)]public string name;public uint formats;public ushort channels,r;}
 const string lib="winmm.dll";
 [DllImport(lib)]static extern int waveInGetNumDevs();
 [DllImport(lib)]static extern int midiInGetNumDevs();
 [DllImport(lib)]static extern int waveInGetDevCapsW(UIntPtr i,out Caps c,int n);
 [DllImport(lib)]static extern int midiInGetDevCapsW(UIntPtr i,out Caps c,int n);
 [DllImport(lib)]static extern int waveInOpen(out IntPtr h,int id,ref Format f,IntPtr cb,IntPtr user,int flags);
 [DllImport(lib)]static extern int waveInStart(IntPtr h);
 [DllImport(lib)]static extern int waveInReset(IntPtr h);
 [DllImport(lib)]static extern int waveInClose(IntPtr h);
 [DllImport(lib)]static extern int waveInPrepareHeader(IntPtr h,IntPtr p,int n);
 [DllImport(lib)]static extern int waveInUnprepareHeader(IntPtr h,IntPtr p,int n);
 [DllImport(lib)]static extern int waveInAddBuffer(IntPtr h,IntPtr p,int n);
 delegate void MidiCallback(IntPtr h,int msg,IntPtr user,UIntPtr p,UIntPtr t);
 [DllImport(lib)]static extern int midiInOpen(out IntPtr h,int id,MidiCallback cb,IntPtr user,int flags);
 [DllImport(lib)]static extern int midiInStart(IntPtr h);
 [DllImport(lib)]static extern int midiInReset(IntPtr h);
 [DllImport(lib)]static extern int midiInClose(IntPtr h);
 [DllImport(lib)]static extern int waveOutOpen(out IntPtr h,int id,ref Format f,IntPtr cb,IntPtr user,int flags);
 [DllImport(lib)]static extern int waveOutWrite(IntPtr h,IntPtr p,int n);
 [DllImport(lib)]static extern int waveOutReset(IntPtr h);
 [DllImport(lib)]static extern int waveOutClose(IntPtr h);
 [DllImport(lib)]static extern int waveOutPrepareHeader(IntPtr h,IntPtr p,int n);
 [DllImport(lib)]static extern int waveOutUnprepareHeader(IntPtr h,IntPtr p,int n);
 static int size=Marshal.SizeOf(typeof(Header));
 class Block {
  public IntPtr p,data;
  public Block(int bytes){data=Marshal.AllocHGlobal(bytes);p=Marshal.AllocHGlobal(size);
   Marshal.StructureToPtr(new Header{data=data,length=bytes},p,false);}
  public bool Done{get{return (Marshal.ReadInt32(p,IntPtr.Size*2+8)&1)!=0;}}
  public void Free(){Marshal.FreeHGlobal(p);Marshal.FreeHGlobal(data);}
 }
 public static IEnumerable<string> Devices(bool midi) {
  int count=midi?midiInGetNumDevs():waveInGetNumDevs();
  for(uint i=0;i<count;i++){
   Caps c;int r=midi?midiInGetDevCapsW((UIntPtr)i,out c,76):waveInGetDevCapsW((UIntPtr)i,out c,80);
   string s=r==0?c.name:"Device "+i;
   if(s.Contains(" (")&&!s.EndsWith(")"))s=s.Substring(0,s.IndexOf(" ("));
   yield return s;
  }
 }
 public static int CheckFormat(bool mic){
  IntPtr handle;Format f=new Format(48000);
  return mic?waveInOpen(out handle,-1,ref f,IntPtr.Zero,IntPtr.Zero,1):waveOutOpen(out handle,-1,ref f,IntPtr.Zero,IntPtr.Zero,1);
 }
 public bool Mic{get{return input!=IntPtr.Zero;}}
 public bool Midi{get{return controller!=IntPtr.Zero;}}
 public static string Chord(IEnumerable<int> keys){
  int[] tones=keys.Select(x=>x%12).Distinct().ToArray();
  if(tones.Length<3||tones.Length>4)return "";
  foreach(int root in tones){
   string pattern=string.Join("-",tones.Select(x=>(x+12-root)%12).OrderBy(x=>x));
   string type="";
   switch(pattern){
    case "0-4-7":type=" major";break;
    case "0-3-7":type=" minor";break;
    case "0-3-6":type=" diminished";break;
    case "0-4-8":type=" augmented";break;
    case "0-4-7-11":type="maj7";break;
    case "0-4-7-10":type="7";break;
    case "0-3-7-10":type="m7";break;
   }
   if(type!="")return Pitch.Names[root]+type+(keys.Min()%12==root?"":" / "+Pitch.Names[keys.Min()%12]);
  }return "";
 }
 IntPtr input,controller,output;
 readonly Queue<Block> buffers=new Queue<Block>();

 readonly Queue<int> events=new Queue<int>();
 readonly short[] pcm=new short[960];
 public short[] Frame{get{return pcm;}}
 public readonly double[] window=new double[720];
 public readonly Pitch detector=new Pitch();
 readonly MidiCallback callback;
 public Audio(){callback=delegate(IntPtr h,int msg,IntPtr u,UIntPtr p,UIntPtr t){
  if(msg==0x3c3){int e=(int)p.ToUInt64();if((e&0xe0)==0x80)lock(events)events.Enqueue(e);}
 };}
 public int ReadMidi(){lock(events)return events.Count>0?events.Dequeue():-1;}
 public void Start(bool midi,int id){
  Stop();try{
   if(midi){Check(midiInOpen(out controller,id,callback,IntPtr.Zero,0x30000));Check(midiInStart(controller));}
   else{
    Format f=new Format(48000);Check(waveInOpen(out input,id,ref f,IntPtr.Zero,IntPtr.Zero,0));
    for(int i=0;i<12;i++){Block b=new Block(1920);buffers.Enqueue(b);Check(waveInPrepareHeader(input,b.p,size));Check(waveInAddBuffer(input,b.p,size));}
    Check(waveInStart(input));
   }
  }catch{Stop();throw;}
 }
 static void Check(int r){if(r!=0)throw new Exception("Windows audio error "+r);}
 public void Pump(Action<double> got,double gate,bool skipPitch=false) {
  int count=buffers.Count;
  while(count-->0 && buffers.Peek().Done){
   Block b=buffers.Dequeue();buffers.Enqueue(b);
   Marshal.Copy(b.data,pcm,0,960);Check(waveInAddBuffer(input,b.p,size));
   got(skipPitch?0:Analyze(pcm,gate));
  }
 }
 public double Analyze(short[] frame,double gate){
  Array.Copy(window,240,window,0,480);
  for(int i=0;i<960;i+=4)window[480+i/4]=(frame[i]+frame[i+1]+frame[i+2]+frame[i+3])/131072.0;
  return detector.Find(window,gate);
 }
 public void Stop(){
  if(Mic){waveInReset(input);while(buffers.Count>0){Block b=buffers.Dequeue();if(waveInUnprepareHeader(input,b.p,size)==0)b.Free();}
   waveInClose(input);input=IntPtr.Zero;Array.Clear(window,0,window.Length);}
  if(Midi){midiInReset(controller);midiInClose(controller);controller=IntPtr.Zero;}
  lock(events)events.Clear();
 }
}
