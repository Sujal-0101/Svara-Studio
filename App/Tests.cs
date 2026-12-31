using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Controls;
using System.Text;
partial class Studio {
 void Snap(string name){
  root.Measure(new Size(1180,780));root.Arrange(new Rect(0,0,1180,780));root.UpdateLayout();
  var image=new RenderTargetBitmap(1180,780,96,96,PixelFormats.Pbgra32);image.Render(root);
  var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(image));
  using(var stream=File.Create(name+".png"))encoder.Save(stream);
 }
 void Assert(bool ok,string s){if(!ok)throw new Exception(s);}
 void Tests(){
  StringBuilder log=new StringBuilder();var r=new Random(4);
  int total=0;double worst=0;
  foreach(int wave in new[]{0,1,2})for(int n=36;n<=84;n++)foreach(double detune in new[]{-.22,0,.22}){
   double[] w=new double[720];for(int j=0;j<w.Length;j++){
    double t=j/12000.0,p=t*2*Math.PI*Pitch.Hz(n)*Math.Pow(2,detune/12);
    w[j]=.18*(Math.Sin(p)+(wave==0?0:.75*Math.Sin(2*p)+.4*Math.Sin(3*p)))*Math.Exp(wave==2?-7*t:0)+(wave==2?.007*(r.NextDouble()-.5):0);
   }
   double h=a.detector.Find(w,.004);double err=Math.Abs(Pitch.Number(h)-n-detune)*100;worst=Math.Max(worst,err);total++;
   Assert(err<10,"Pitch "+n+" error "+err);
  }
  log.AppendLine(total+" pitch checks passed. Worst cents error "+worst);
  for(int k=0;k<100;k++) Assert(a.detector.Find(Enumerable.Range(0,720).Select(j=>k==0?0:r.NextDouble()*.09-.045).ToArray(),.004)==0,"Noise");
  log.AppendLine("Silence and 99 random noise windows rejected.");
  log.AppendLine("Format query only, input / output: "+Audio.CheckFormat(true)+" / "+Audio.CheckFormat(false));
  Snap("home");Inputs();Snap("input");ClosePanel();Menu();Snap("lessons");ClosePanel();
  log.AppendLine("Mic devices: "+string.Join(" | ",Audio.Devices(false)));log.AppendLine("MIDI devices: "+string.Join(" | ",Audio.Devices(true)));
  for(int i=1;i<6;i++){Navigate(i);Snap("view"+i);}
  Navigate(0);Tap(61);Assert(miss==1&&step==0,"Wrong key");Tap(60);Assert(step==1,"Good key");
  Reset();suppress=0;for(int i=0;i<8;i++)MicFrame(Pitch.Hz(60));Assert(step==1,"Mic held note");
  Reset();MidiEvent(144+60*256+100*65536);MidiEvent(128+60*256);Assert(step==1&&held.Count==0,"MIDI");
  Set("lesson0",6);mockMidi=true;Reset();Draw();
  foreach(int n in new[]{60,64,67,68})MidiEvent(144+n*256+100*65536);
  CheckChord();Assert(step==0&&miss==1,"Extra held note");MidiEvent(144+68*256);
  CheckChord();Assert(step==1,"Chord check");Assert(Audio.Chord(new[]{59,62,67})=="G major / B","Inversion");mockMidi=false;
  log.AppendLine("Simulated MIDI triad, extra note, inversion and velocity-zero release passed.");
  for(int p=0;p<3;p++){
   Navigate(p);for(int k=0;k<Lesson.All[p].Length;k++){
    Set("lesson"+p,k);Reset();Draw();if(Free)continue;
    foreach(int[] chord in Current.seq)foreach(int n in chord)Tap(n);Assert(finished,"Exercise "+p+" "+k);
   }
  }
  Navigate(3);for(int j=0;j<Lesson.Live.Length;j++){Set("lesson3",j);for(int i=0;i<Lesson.Live[j].Length/2;i++){
   Set("liveStep"+j,i);Draw();root.Measure(new Size(1180,780));root.Arrange(new Rect(0,0,1180,780));
   foreach(TextBlock b in root.Children.OfType<TextBlock>())if(b.FontSize==20){
    var formatted=new FormattedText(b.Text,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),20,Brushes.White,1);formatted.MaxTextWidth=b.Width;Assert(formatted.Height<=b.Height,"Overflow Live "+j+"/"+i);}
  }}
  Navigate(1);Set("lesson1",0);Reset();Draw();suppress=0;
  foreach(int n in new[]{40,45,50,55,59,64}){
   acceptAfter=0;
   for(int f=0;f<32;f++){
    short[] buf=new short[960];
    if(f<21)for(int j=0;j<960;j++){double t=(960*f+j)/48000.0,p=t*6.283185307*Pitch.Hz(n);
     buf[j]=(short)(10000*Math.Exp(-4*t)*(Math.Sin(p)+.6*Math.Sin(2*p)+.25*Math.Sin(3*p)));}
    MicFrame(a.Analyze(buf,.004));
   }
  }
  Assert(finished&&miss==0,"PCM simulated guitar");log.AppendLine("All six simulated guitar strings passed from 48 kHz PCM through tuner scoring.");
  var oldFolder=folder;folder=System.IO.Path.GetFullPath("save-test");testing=false;
  Set("trial",1);Save();Set("trial",2);Save();data.Clear();LoadData();testing=true;folder=oldFolder;
  Assert(Get("trial")==2,"Local store");log.AppendLine("Temporary progress save, replacement and reload passed.");
  Navigate(6);Snap("stageEmpty");pro=true;Draw();Snap("composer");BuildSection();song.Extend(0);Draw();Snap("song");pro=false;Draw();Snap("stage");Repair();Snap("repair");ClosePanel();Direction("Give the hook a huge lift");Snap("diff");ClosePanel();pro=true;Draw();EditLane(0);Snap("editor");ClosePanel();Mixer();Snap("mix");ClosePanel();
  using(var buffer=new MemoryStream()){
    song.Write(buffer);buffer.Position=0;Song copy=Song.Read(buffer);
    Assert(copy.parts[0].lanes[0].Count==song.parts[0].lanes[0].Count,"Song reload");
    byte[] audio=Render.AudioMix(copy,Order(true));Assert(audio.Length>1000000&&audio.Skip(44).Any(v=>v!=0),"Wave");
    byte[] midi=Render.Midi(copy,Order(true));Assert(midi.Length>240,"MIDI export");
    log.AppendLine("Project round trip, stereo WAV and multitrack MIDI passed.");
  }
  var sh=new Song();sh.prompt="dreamy flute, piano chords, A minor, 83 bpm, no drums";
  Assert(sh.Interpret()>0&&sh.tempo==83&&sh.mode==1&&sh.tonic==9&&!sh.drums&&sh.patch[0]==5&&sh.patch[1]==0,"Text controls");
  var hzFrames=new System.Collections.Generic.List<double>();
  int[] motif={55,60,62,59,57};
  foreach(int key in motif){
   for(int i=0;i<29;i++){
    short[] buf=new short[960];
    if(i<21)for(int j=0;j<960;j++){double t=(960*i+j)/48000.0,p=t*2*Math.PI*Pitch.Hz(key)+.12*Math.Sin(29*t);
     buf[j]=(short)(8100*(Math.Sin(p)+.28*Math.Sin(2*p)+.07*Math.Sin(3*p)));}
    hzFrames.Add(a.Analyze(buf,.004));
   }
  }
  sh.parts[0].lanes[0]=Song.Extract(hzFrames,83);sh.Compose(0,false);sh.Extend(0);
  Assert(sh.parts[0].lanes[0].Select(v=>v.key).SequenceEqual(motif)&&sh.parts[0].lanes[3].Count==0,"Preserve hum");
  sh.parts[0].take=new byte[1800000];sh.parts[0].words="मेरो गीत · mélodie";
  using(var ms=new MemoryStream()){sh.Write(ms);ms.Position=0;var re=Song.Read(ms);Assert(re.parts[0].take.Length==1800000&&re.parts[0].words==sh.parts[0].words,"Project take and lyric reload");}
  log.AppendLine("Simulated five-note hum through PCM, note extraction and arrangement passed. Prompt, raw take and multilingual lyrics verified.");
  AddedTests(log);StudioThreeTests(log);StageTests(log);ReleaseChecks(log);Navigate(7);Snap("school");
  for(int i=0;i<5;i++)for(int j=0;j<6;j++){
   Set("course",i);Set("read"+i,j);Draw();string[] fields=courses[i][j].Split('|');
   Assert(fields.Length==9,"Lesson content");int destination=int.Parse(fields[7]);if(destination<3)Assert(int.Parse(fields[8])<Lesson.All[destination].Length,"Lesson link");
   foreach(TextBlock b in root.Children.OfType<TextBlock>().Where(b=>b.FontSize==19||b.FontSize==20||b.FontSize==17)){
    var f=new FormattedText(b.Text,System.Globalization.CultureInfo.CurrentCulture,FlowDirection.LeftToRight,new Typeface("Segoe UI"),b.FontSize,Brushes.White,1);f.MaxTextWidth=b.Width;
    Assert(f.Height<=b.Height+1,"Overlong lesson "+i+"/"+j+" "+b.Text);
   }
  }log.AppendLine("30 starter lessons rendered and links checked.");
  bool[,] sample=new bool[3,16];sample[0,0]=sample[1,0]=sample[2,15]=true;
  File.WriteAllBytes("test.mid",BeatFile.Midi(sample,90));log.AppendLine("Exercises, views, live steps, MIDI events and single-note scoring passed.");File.WriteAllText("tests.log",log.ToString());
 }
}
