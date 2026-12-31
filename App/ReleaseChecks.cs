using System;
using System.Linq;
using System.Text;
using System.IO;
using System.IO.Compression;
using System.Collections.Generic;
partial class Studio {
 void ReleaseChecks(StringBuilder log){
  Song migrated;
  using(var input=File.OpenRead("Legacy31.svara"))migrated=Song.Read(input);
  var v=migrated.parts[0];
  Assert(v.clips.Length==4&&v.clips[1].pcm[64]==54&&v.older.Length==1&&v.lanes[0].Single().curve[2]==130&&v.feel.pitch==47&&v.lanes.Length==8&&migrated.rack[3].fx[7]==68&&migrated.Order.SequenceEqual(new[]{0,2,0}),"3.1 compatibility");
  log.AppendLine("Loaded a project written by 3.1 with timing, expression, earlier take, clip, devices and order intact.");
  Navigate(6);ReplaceSong(new Song(),"");song.tempo=120;song.custom=new[]{0,1};song.seed=101;section=0;
  var hz=Enumerable.Repeat(220.0,48).ToList();byte[] raw=new byte[1920*48];
  for(int i=0;i<raw.Length/2;i++){
   int frame=i/960;short sample=(short)((frame==21||frame==22?220:6000)*Math.Sin(2*Math.PI*i*220/48000));
   raw[i*2]=(byte)sample;raw[i*2+1]=(byte)(sample>>8);
  }
  Assert(Hum.Decode(CleanReadings(hz,raw),120).Count==2,"Energy dip on repeated hum");
  song.Compose(0,true);song.Extend(0);song.parts[0].take=raw;song.parts[0].takeTempo=120;
  var talk=Vault.Plan(song,0,"Add strings and a pad layer, an arpeggio, make room for my voice and glue the mix");
  Assert(talk.Contains("Strings")&&Part.Row(8).Count>0&&Part.Row(11).Count>0&&song.duck[9]==45&&song.glue==36,"Layer intent");
  for(int i=4;i<=7;i++)Part.clips[i-4]=new Clip{pcm=raw,name="Signal"};
  copyMode=true;GridAction(0,0);GridAction(1,10);
  Assert(section==1&&Part.Row(10).Count>0&&Part.Row(10)[0]!=song.parts[0].Row(0)[0],"Independent note copy");
  copyMode=true;GridAction(0,5);GridAction(1,7);Assert(Part.clips[3].pcm.Length>0,"Independent clip copy");
  Assert(!Compatible(4,8)&&!Compatible(3,2),"Incompatible copy");
  section=0;Draw();Desk(4);Snap("grid");ClosePanel();deskLane=1;Desk(5);Snap("master");ClosePanel();
  mixPage=1;Desk(0);Snap("extra");ClosePanel();mixPage=0;
  EditLane(8);NoteInspector(Part.Row(8).First());Snap("note");ClosePanel();
  for(int i=0;i<12;i++){Assert(song.Enabled(i),"New lane enabled");song.Toggle(i);Assert(!song.Enabled(i),"Lane mute");song.Toggle(i);}
  var orig=Render.AudioMix(song,new[]{0},1);
  song.duck[1]=0;var open=Render.AudioMix(song,new[]{0},1);Assert(!open.SequenceEqual(orig),"Ducking effect");
  song.send[1]=92;Assert(!Render.AudioMix(song,new[]{0},1).SequenceEqual(open),"Room send");
  song.mono=true;
  var mono=Render.AudioMix(song,new[]{0});var m=MeasureMix(mono);
  Assert(m[0]>0&&m[0]<1&&m[1]>0&&Math.Abs(m[2]-1)<.00001,"Mono and level analysis");
  song.mono=false;
  var lowlevel=(byte[])raw.Clone();for(int k=0;k<lowlevel.Length;k+=2){short x=(short)(BitConverter.ToInt16(lowlevel,k)/90);lowlevel[k]=(byte)x;lowlevel[k+1]=(byte)(x>>8);}
  Assert(Rescan(lowlevel,120,0).Any(n=>n.key==57),"Low-level hum fallback");
  var mid=Render.Midi(song,song.Order);
  var file=new MidiInput(mid);
  Assert(file.bpm==120&&file.voices.Count==8&&file.Slice(0,0,false).Count==Part.lanes[0].Count,"All eight MIDI lanes and timing");
  Assert(file.Slice(3,0,true).All(n=>Song.Kit.Contains(n.key)),"Drum import");
  bool reject=false;try{new MidiInput(mid.Take(55).ToArray());}catch(InvalidDataException){reject=true;}
  Assert(reject,"Truncated MIDI");
  MidiPanel(file,0,0,8);Snap("midiIn");ClosePanel();
  log.AppendLine("Twelve tracks passed copy and mute checks. Room send, sidechain attenuation, mono correlation, arrangement layers, eight-track MIDI re-import, repeat separation and truncated MIDI rejection passed.");
  var sources=new[]{new Take{pcm=raw,bpm=120},new Take{pcm=new byte[raw.Length],bpm=120}};
  var selected=Comp(sources,120,new[]{1,-1,-1,-1});Assert(!selected.pcm.Any(b=>b!=0),"Manual bar choice");
  ChooseBars(sources,new[]{0,-1,-1,-1});Snap("comp");ClosePanel();
  song.SetVocal(raw,-50);song.vocalPreset=1;song.vocalEss=25;song.vocalNoise=15;
  SongVocal();Snap("vocal");ClosePanel();
  captureMode=6;CaptureOptions();Snap("longmode");ClosePanel();captureMode=0;
  var vocalOnly=Render.AudioMix(song,song.Order,12);Assert(MeasureMix(vocalOnly)[0]>0,"Song vocal solo");
  var only=new Song();only.tempo=120;only.custom=new[]{0,0};only.SetVocal(new byte[only.SongFrames()*2],0);
  Buffer.BlockCopy(raw,0,only.vocal,only.SongFrames(),raw.Length);
  var pass2=Render.SongMix(only,only.Order);
  Assert(!pass2.Skip(44).Take(only.SongFrames()*2).Any(n=>n!=0)&&pass2.Skip(44+only.SongFrames()*2).Any(n=>n!=0),"Distinct repeated vocal");
  Assert(MeasureMix(Render.AudioMix(only,new[]{0}))[0]==0,"Section isolation");
  only.vocalMute=true;Assert(MeasureMix(Render.SongMix(only,only.Order))[0]==0,"Mute song vocal");
  song.keySource=12;song.duck[0]=72;
  Assert(!Render.Stem(song,song.Order,0).SequenceEqual(Render.AudioMix(song,song.Order,0)),"Timeline vocal duck");
  song.keySource=4;
  var hi=Render.HiRes(song,song.Order);
  Assert(hi.Length==song.SongFrames()*6+44&&hi[34]==24&&hi[32]==6&&BitConverter.ToInt32(hi,28)==288000&&hi.Skip(44).Where((b,i)=>i%3==0).Any(b=>b!=0),"True 24 bit");
  using(var mem=new MemoryStream()){
   WriteTracks(mem,song,song.Order);mem.Position=0;
   using(var z=new ZipArchive(mem,ZipArchiveMode.Read)){
    var stems=z.Entries.Where(f=>char.IsDigit(f.FullName[0])).ToArray();
    Assert(stems.Length==13&&stems.All(f=>f.Length==44+song.SongFrames()*4)&&z.GetEntry("13-Song vocal.wav")!=null,"13 stems");
   }
  }
  log.AppendLine("Verified manual comp, continuous vocal over repeated blocks, section isolation, vocal mute, 24-bit stereo PCM direct output and 13 aligned 48 kHz stems.");
  var drafts=System.IO.Path.GetFullPath("test-recovery-"+Guid.NewGuid().ToString("N"));
  for(int i=0;i<4;i++)StoreRecovery(song.Copy(),drafts);
  var paths=BackupList(drafts);Assert(paths.Length==3,"Recovery rotation");
  using(var f=File.OpenRead(paths[0])){
   var restored=Song.Read(f);Assert(restored.vocal.SequenceEqual(raw)&&restored.vocalMs== -50&&restored.send[1]==92&&restored.parts[1].Row(10).Count>0&&restored.duck[9]==45,"Draft content");
  }
  Draw();StudyChoice();Snap("learnTune");ClosePanel();
  for(int p=0;p<3;p++){
   int prior=Get("done"+p+"."+Get("lesson"+p));
   BeginStudy(new[]{35,41,48,57,63,65,70,93,72},p,0);
   if(p==1)Snap("coach");
   for(int i=0;i<8;i++)Tap(Target[0]);Assert(finished,"Tune practice");
   NextStudy();Tap(Target[0]);Assert(finished&&Get("done"+p+"."+Index)==prior,"Independent song practice");NextStudy();Assert(page==6&&own==null,"Practice return");
  }
  log.AppendLine("Recovery rotation and reload passed. Personal practice rounds passed on piano, guitar and voice with built-in completion records unchanged.");
 }
}
