using System;
using System.Linq;
using System.Text;
using System.IO;
using System.Collections.Generic;
using System.IO.Compression;
partial class Studio {
 void StageTests(StringBuilder log){
  using(var f=File.OpenRead("Legacy30.svara")){
   Song legacy=Song.Read(f);
   Assert(legacy.tempo==93&&legacy.parts[0].take[22]==13&&legacy.parts[0].clips[0].pcm[40]==26&&legacy.parts[2].lanes[0][0].key==62,"Legacy 3.0 failed");
   log.AppendLine("Svara 3.0 project verified with audio clip, take, tempo and melody intact.");
  }
  pro=false;ReplaceSong(new Song(),"");song.tempo=100;
  var tracks=new List<double>();
  foreach(int note in new[]{57,57,59,64,55}){
   for(int i=0;i<30;i++){
    double key=note+.52*Math.Sin(i*.628)+(i<3?-.45:0);
    tracks.Add(i>=26||i==11?0:Pitch.Hz(i>=15&&i<=17?key+12:key));
   }
  }
  var path=Hum.Decode(tracks,100);
  Assert(path.Select(x=>x.key).SequenceEqual(new[]{57,57,59,64,55}),"Vibrato, repeated notes, octave outliers "+string.Join(",",path.Select(x=>x.key)));
  Assert(Hum.Pulse(path,100)==100,"Pulse estimate");
  Assert(path.All(x=>x.curve.Length>20)&&Hum.Bend(path[0],.33,100)==1&&Hum.Bend(path[0],.33,0)!=1,"Expressive bend");
  var stepwise=new List<double>();foreach(int n in new[]{52,53,54,53,52})for(int i=0;i<12;i++)stepwise.Add(Pitch.Hz(n));
  Assert(Hum.Decode(stepwise,100).Select(n=>n.key).SequenceEqual(new[]{52,53,54,53,52}),"Half-step changes");
  var random=new Random(19);var samples=new byte[5*30*1920];var detector=new Audio();var readings=new List<double>();
  double phase=0;int[] source={49,52,55,55,57};
  for(int j=0;j<150;j++){
   var buf=new short[960];int t=j%30;
   for(int p=0;p<960;p++){
    int ix=j*960+p;
    double f=Pitch.Hz(source[j/30]+.33*Math.Sin(ix*2*Math.PI*5.4/48000));
    phase+=2*Math.PI*f/48000;
    buf[p]=(short)((t>=24?0:Math.Min(1,(t+p/960.0)/3.0)*5400*(Math.Sin(phase)+.85*Math.Sin(2*phase)+.25*Math.Sin(3*phase)))+120*(random.NextDouble()-.5));
   }
   Buffer.BlockCopy(buf,0,samples,1920*j,1920);readings.Add(detector.Analyze(buf,.0022));
  }
  detector.Dispose();var tune=Hum.Decode(readings,100);
  Assert(tune.Select(h=>h.key).SequenceEqual(source),"Voice simulation "+string.Join(",",tune.Select(h=>h.key)));
  ApplyMelody(tune,samples,true);
  for(int mode=0;mode<3;mode++){
   var retry=Rescan(samples,100,mode);
   Assert(retry.Select(r=>r.key).SequenceEqual(source),"Rescan "+mode+" "+string.Join(",",retry.Select(r=>r.key)));
   if(mode==1){RetryPanel(mode,retry);Snap("retry");ClosePanel();}
  }
  log.AppendLine("All three retry modes recovered the five expected notes from synthetic PCM including a repeat.");
  var copy=song.Copy();string details=Vault.Plan(copy,0,"Make this verse drier and closer");
  Assert(copy.parts[0].feel.space==-80&&Part.feel.space==0&&details.Contains("Space"),"Non-destructive direction");
  ApplyPlan(copy,0);UndoVibe();Assert(Part.feel.space==0,"Undo vibe");
  var dry=Render.AudioMix(song,new[]{0});
  for(int i=0;i<3;i++){
   var v=song.Copy();Vault.Apply(v,0,i);
   Assert(v.parts[0].lanes[0].Select(h=>h.key).SequenceEqual(source)&&!Render.AudioMix(v,new[]{0}).SequenceEqual(dry),"Card preserves notes and changes audio");
  }
  var muted=new float[24000];for(int i=0;i<muted.Length;i++)muted[i]=.0004f;
  Vault.Clean(muted,75,0);Assert(muted.Last()<.0001,"Quiet tail");
  for(int i=0;i<4;i++)Remember((byte[])samples.Clone());
  Assert(Candidates().Length==4,"Take limit");
  var pool=Candidates();pool[0].pcm=new byte[samples.Length];
  var comp=Comp(pool,100);Assert(comp.name.Contains("2")&&comp.pcm.Any(x=>x!=0),"Bar comp picks signal");
  using(var ms=new MemoryStream()){
   song.Write(ms);ms.Position=0;var read=Song.Read(ms);
   Assert(read.parts[0].older.Length==3&&read.parts[0].lanes[0][0].curve.SequenceEqual(tune[0].curve),"Expression/take persistence");
  }
  var midi=Encoding.ASCII.GetString(Render.Midi(song,new[]{0,1}));
  Assert(midi.Contains("Verse")&&midi.Contains("Chorus"),"MIDI markers");
  Draw();Snap("hum");TakeBank();Snap("bank");ClosePanel();MacroPanel();Snap("macros");ClosePanel();
  var old=Part.lanes[1].Where(n=>n.at<16||n.at>=32).Select(h=>h.key).ToArray();
  Reroll(-1,1,1);
  Assert(old.SequenceEqual(Part.lanes[1].Where(n=>n.at<16||n.at>=32).Select(h=>h.key)),"Range reroll");
  log.AppendLine("Passed synthetic PCM vibrato, harmonics, quiet noise, repeats, octave errors, semitone transitions, timing, note curves, tempo suggestion, three vibes, plan preview and undo, cleanup, take bank, bar comp, MIDI markers and bounded re-roll.");
 }
}
