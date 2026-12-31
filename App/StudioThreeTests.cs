using System;
using System.Text;
using System.Linq;
using System.IO;
using System.IO.Compression;

partial class Studio {
 void StudioThreeTests(StringBuilder log){
  using(var guide=typeof(Studio).Assembly.GetManifestResourceStream("Guide")){
   if(guide!=null){
    using(var reader=new StreamReader(guide)){
     string html=reader.ReadToEnd();
     Assert(html.Contains("Tune + band")&&html.Contains("Make independent")&&html.Split(new[]{"data:image/png;"},StringSplitOptions.None).Length>=11,"Offline guide contents");
     log.AppendLine("Embedded offline manual verified, including stage screenshots.");
    }
   }
  }
  Navigate(6);ReplaceSong(new Song(),"");
  song.tempo=120;song.custom=new[]{0,4,0};song.swing=18;
  int size=64*6000;
  var raw=new byte[48000];
  for(int i=0;i<raw.Length/2;i++){
   short v=(short)(9000*Math.Sin(2*Math.PI*i/120));raw[2*i]=(byte)v;raw[2*i+1]=(byte)(v>>8);
  }
  using(var f=new MemoryStream(Render.Wave(raw,24000,1)))Part.clips[0]=global::Clip.Load(f,"Test signal",size);
  var clip=Part.clips[0];Assert(clip.pcm.Length==96000,"24 kHz resampling");
  var pitches=DetectClip(clip,120,.004);
  Assert(pitches.Count==1&&pitches[0].key==55,"Clip to melody (200 Hz)");
  ApplyMelody(pitches,clip.pcm,true);
  Assert(Part.lanes.Take(4).All(row=>row.Count>0)&&Part.take.Length==96000,"Automatic band");
  var backing=Part.lanes[1].ToArray();ApplyMelody(pitches,null,false);
  Assert(Part.lanes[1].SequenceEqual(backing)&&Part.take.Length==96000,"Preserve backing and take");
  foreach(var row in Part.lanes)row.Clear();
  clip.offset=3;clip.reverse=true;clip.start=10;clip.end=90;clip.normalize=true;
  float[] tmp=new float[size];clip.Mix(tmp,6000);
  Assert(tmp.Take(18000).All(v=>v==0)&&tmp.Skip(18001).Any(v=>v>.5)&&tmp.Skip(56400).All(v=>v==0),"Clip position and boundaries");
  Assert(HasMusic(Order(true)),"Clip-only project");
  clip.fine=-54;
  float[] early=new float[size];clip.Mix(early,6000);
  Assert(early.Skip(15400).Take(2450).Any(v=>v>.5),"Fine overdub timing");
  clip.fine=0;
  var baseline=Render.AudioMix(song,new[]{0},4);
  Assert(baseline.Length==44+size*4&&baseline.Skip(44).Any(v=>v!=0),"Audible audio lane");
  Mark();song.rack[4].fx[6]=90;song.parts[0].clips[0].start=33;
  History(false);Assert(song.rack[4].fx[6]==0&&Part.clips[0].start==10,"Undo FX and trim");
  foreach(var preset in Strip.Values.Skip(1)){
   song.rack[4].fx=(int[])preset.Clone();
   Assert(!Render.AudioMix(song,new[]{0},4).SequenceEqual(baseline),"FX processing");
  }
  song.rack[4].bypass=true;Assert(Render.AudioMix(song,new[]{0},4).SequenceEqual(baseline),"Bypass");
  song.rack[4].curve=new int[5];Assert(Render.AudioMix(song,new[]{0},4).Skip(44).All(v=>v==0),"Mute envelope");
  song.rack[4].curve=new[]{25,100,100,80,40};song.rack[4].bypass=false;
  Part.lanes[0].Add(new Hit(1,60,3));
  for(int p=0;p<Song.Sounds.Length;p++){
   song.patch[0]=p;Assert(Render.Midi(song,new[]{0}).Length>128,"Instrument MIDI");
   Assert(Render.AudioMix(song,new[]{0},0).Skip(44).Any(v=>v!=0),"Audible instrument");
  }
  Assert(song.Tick(1,120)==141&&song.Tick(2,120)==240,"Swing timing");
  using(var f=new MemoryStream()){
   song.Write(f);f.Position=0;Song s=Song.Read(f);
   Assert(s.Order.SequenceEqual(new[]{0,4,0})&&s.parts[0].clips[0].pcm.SequenceEqual(Part.clips[0].pcm)&&s.rack[4].curve[3]==80,"Version 3 round trip");
  }
  using(var f=new MemoryStream()){
   var v=song.Copy();v.parts=v.parts.Take(3).ToArray();v.Write(f);f.Position=0;
   Assert(Song.Read(f).parts.Length==8,"Three-section migration");
  }
  using(var f=new MemoryStream()){
   WriteTracks(f,song,Order(true));f.Position=0;
   using(var zip=new ZipArchive(f,ZipArchiveMode.Read))Assert(zip.Entries.Count==11&&zip.GetEntry("Reference/Verse-Original.wav")!=null&&zip.Entries.Take(6).All(t=>t.Length==44+3*size*4),"Aligned audio stems");
  }
  for(int tab=0;tab<4;tab++){Desk(tab);Snap("desk"+tab);}
  slot=0;MoveBlock(1);Assert(song.Order[0]==4&&song.Order[1]==0,"Reorder");
  Independent();Assert(section!=0&&song.Order[slot]==section&&Part.clips[0].pcm.Length>0,"Independent section");
  Part.clips[0].start=2;Assert(song.parts[0].clips[0].start==10,"Independent trim");
  if(File.Exists("Legacy21.svara"))using(var legacy=File.OpenRead("Legacy21.svara")){
   var old=Song.Read(legacy);
   Assert(old.parts.Length==8&&old.tempo==93&&old.patch[0]==2&&old.parts[0].take[22]==13&&old.parts[1].words.EndsWith("draft")&&old.parts[2].lanes[0].Single().vel==82,"Open 2.1 fixture");
   log.AppendLine("Project written by Svara 2.1 opened with notes, take, lyrics, instrument and tempo intact.");
  }
  var echo=new Song();echo.tempo=120;echo.space=80;echo.parts[0].lanes[0].Add(new Hit(63,60,1));
  var ringing=Render.AudioMix(echo,new[]{0,1});
  Assert(ringing.Skip(44+size*4).Take(60000).Any(v=>v!=0),"Cross-section release");
  echo.prompt="warm flute, tape keys chords, full band, no drums";echo.Interpret();
  Assert(echo.patch[0]==5&&echo.patch[1]==16&&!echo.drums,"Phrase ordering");
  bool rejected=false;try{using(var b=new MemoryStream(new byte[128]))global::Clip.Load(b,"invalid",size);}catch(InvalidDataException){rejected=true;}Assert(rejected,"Reject corrupt WAV");
  var big=new Song();big.tempo=50;big.custom=Enumerable.Range(0,20).Select(i=>i%8).ToArray();
  foreach(var p in big.parts){p.clips[0]=clip.Copy();p.lanes[0].Add(new Hit(60,60,4));}
  big.rack[4].fx=(int[])Strip.Values[1].Clone();
  var watch3=System.Diagnostics.Stopwatch.StartNew();
  var mix=Render.AudioMix(big,big.Order);Assert(mix.Length==44+20*64*14400*4,"80 bars");
  log.AppendLine("80 bars at 50 bpm rendered "+mix.Length+" bytes in "+watch3.ElapsedMilliseconds+" ms. Clip transcription, auto backing, isolated copy and corrupt WAV rejection passed.");
  section=0;
  ClosePanel();RecordPanel();Snap("modes");ClosePanel();Draw();
  log.AppendLine("Clip import, six lanes, FX, automation, instruments, swing, new and legacy section counts, timeline and stems passed.");
 }
}
