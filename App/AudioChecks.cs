using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.IO.Compression;
partial class Audio {
 public static void PlaybackChecks(StringBuilder log){
  using(var s=new Audio()){
   s.Volume=100;
   s.Insert(69,.38,0);
   int last=0,peak=0,edge=0,zero=0,all=0;
   for(int i=0;i<125;i++){
    s.Fill();
    for(int j=0;j<Frames;j++){
     int v=s.pcmOut[j*2];if(i<60&&last<=0&&v>0)zero++;
     int delta=Math.Abs(v-last);peak=Math.Max(peak,Math.Abs(v));all=Math.Max(all,delta);if(j==0)edge=Math.Max(edge,delta);last=v;
    }
   }
   if(zero!=264||edge>600||peak<4000||last!=0)throw new Exception("Tone stability: "+zero+", "+edge+", "+peak);
   log.AppendLine("A4: "+zero+" cycles in 600 ms; largest inter-block change "+edge+" vs "+all+" overall (PCM16). Tail reached zero.");
   int stressPeak=0;
   for(int k=0;k<260;k++){
    if(k%3==0)for(int j=0;j<8;j++)s.Insert(44+j*4,.5,0);
    s.Fill();foreach(var sample in s.pcmOut)stressPeak=Math.Max(stressPeak,Math.Abs((int)sample));
   }
   if(stressPeak>23921)throw new Exception("Headroom lost");
   log.AppendLine("48-voice stress peak "+stressPeak+" of 32767; bounded without sample wrap.");
   s.Silence();s.Fill();s.Fill();if(s.pcmOut.Any(v=>v!=0))throw new Exception("Stop fade");
  }
  using(var s=new Audio()){
   s.EffectiveDepth=5;s.ObserveQueue(1,true);s.ObserveQueue(1,true);
   if(s.EffectiveDepth!=7)throw new Exception("Warm fallback");
   s.ObserveQueue(0,true);if(s.EffectiveDepth!=9)throw new Exception("Underrun fallback");
   s.Starved=0;s.Depth=5;s.Volume=0;
   if(!s.StartOutput()){log.AppendLine("Physical output unavailable in this session: "+s.Problem);return;}
   s.Rhythm(true,true,124,257,4112,21845);
   for(int i=0;i<24;i++){s.Sound(new[]{48,60,64,67},.34);Thread.Sleep(210);}
   Thread.Sleep(530);
   int n=s.CompletedBlocks;log.AppendLine("Fallback tests 50/70/90 ms passed. Adaptive playback targeting 50 ms, ended at "+(10*s.EffectiveDepth)+" ms, MMCSS "+s.Scheduled+". "+n+" blocks in 5.57 seconds, "+s.Starved+" empty queues. Largest completion batch "+s.LargestBatch+". "+(s.Problem??""));
   if(n<435||s.Problem!=null)throw new Exception("Audio worker stalled");
   s.Silence();Thread.Sleep(215);s.Sound(new[]{64},.25);Thread.Sleep(400);
   if(s.CompletedBlocks-n<32)throw new Exception("Audio restart");
  }
 }
}
partial class Studio {
 void AddedTests(StringBuilder log){
  Audio.PlaybackChecks(log);Navigate(6);AudioSettings();Snap("audio");ClosePanel();
  int tone=Part.lanes[0][0].key;int percussion=Part.lanes[3][0].key;
  Assert(Transpose(1)&&Part.lanes[0][0].key==tone+1&&Part.lanes[3][0].key==percussion,"Transpose");
  History(false);Assert(Part.lanes[0][0].key==tone,"History");
  using(var m=new MemoryStream()){
   WriteTracks(m,song,new[]{0});m.Position=0;
   using(var zip=new ZipArchive(m,ZipArchiveMode.Read)){
    Assert(zip.Entries.Count==8&&zip.GetEntry("Reference/Master.wav")!=null,"Stem files");long sz=zip.Entries[0].Length;
    foreach(var f in zip.Entries.Take(4)){
     using(var b=new BinaryReader(f.Open())){var header=b.ReadBytes(44);Assert(f.Length==sz&&BitConverter.ToInt32(header,24)==48000&&header[22]==2,"Stem alignment");}
    }
   }
  }
  log.AppendLine("Transpose, drum preservation, undo and four aligned stereo 48 kHz WAV stems with MIDI passed.");
 }
}
