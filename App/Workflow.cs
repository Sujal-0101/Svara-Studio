using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Collections.Generic;

partial class Studio {
 bool backingOn;
 byte[] cue;
 System.Windows.Controls.TextBlock deskInfo;
 void StartCue(){
  if(cue==null)return;
  byte[] wav=cue;cue=null;
  try{a.PlayFile(wav,false);recordShift=-10*Math.Max(a.Depth,a.EffectiveDepth);}catch(Exception ex){recordStats.Text="Backing unavailable. "+ex.Message;}
 }
 async void Arm(bool midi,int id){
  if(captureMode<2||!backingOn){StartCapture(midi,id);return;}
  Song copy=song.Copy();if(captureMode==6)copy.vocalMute=true;else copy.audioMute[captureMode-2]=true;
  int part=section;
  var seq=captureMode==6?copy.Order:new[]{part};
  if(!seq.Any(q=>Enumerable.Range(0,12).Any(i=>copy.Enabled(i)&&copy.Content(q,i)))){
   MessageBox.Show(this,"There are no other tracks to play. Switch backing off or add music first.","Backing");return;
  }
  var d=Dialog("Preparing the backing",202);
  T(d,"Put on headphones. Start playing after the count-in.",30,80,592,80,18,dim);
  var token=overlay;
  try{
   var audio=await Task.Run(()=>Render.AudioMix(copy,seq));
   if(overlay!=token||!IsVisible)return;
   if(!a.StartOutput())throw new Exception(a.Problem??"No audio device.");cue=audio;StartCapture(midi,id);
  }catch(Exception ex){if(overlay==token){ClosePanel();notice.Text=ex.Message;}}
 }
 static List<Hit> DetectClip(Clip sample,int tempo,double gate){
  var pitch=new Audio();
  try{
   int unit=(int)Math.Round(720000.0/tempo);
   float[] buffer=new float[unit*64];sample.Mix(buffer,unit);
   short[] frame=new short[960];var hz=new List<double>();
   for(int j=0;j<buffer.Length;j+=960){
    for(int i=0;i<960;i++)frame[i]=j+i<buffer.Length?(short)(32767*buffer[j+i]):(short)0;
    hz.Add(pitch.Analyze(frame,gate));
   }
   return Song.Extract(hz,tempo);
  }finally{pitch.Dispose();}
 }
 async void Transcribe(int id){
  Clip source=Part.clips[id].Copy();if(source.pcm.Length==0){deskInfo.Text="Import or record audio first.";return;}
  int speed=song.tempo;double gate=sensitivities[Sense()];
  var d=Dialog("Listening for a melody",200);
  T(d,"Looking for single notes in the edited audio. Your clip stays on its track.",30,80,590,80,18,dim);
  var token=overlay;
  try{
   var row=await Task.Run(()=>DetectClip(source,speed,gate));
   if(overlay!=token)return;
   if(row.Count==0){Desk(2);deskInfo.Text="No stable notes. Try a single voice.";return;}
   var panel=Dialog("Use "+row.Count+" detected notes?",358);
   T(panel,"This replaces Melody in "+Song.Sections[section]+". The audio clip stays in the mix. Turn its track off in Mixer to hear the notes without the recording.",30,84,593,114,17,dim);
   Btn(panel,"Cancel",31,219,152,55,()=>Desk(2));
   for(int j=0;j<2;j++){bool band=j==1;
    Btn(panel,band?"Tune + band":"Tune only",195+j*220,219,209,55,()=>{ApplyMelody(row,null,band);},band?mint:sub,band?dark:ink);
   }
   T(panel,"Tune + band replaces chords, bass and drums too.",31,294,594,35,15,peach);
  }catch(Exception e){if(overlay==token){Desk(2);deskInfo.Text=e.Message;}}
 }
 void ApplyMelody(List<Hit> notes,byte[] raw,bool band){
  if(notes.Count>512){Draw();notice.Text="Too many notes. Try a shorter take.";return;}
  Mark();Part.lanes[0]=notes;Remember(raw);
  Part.feel.pulse=Hum.Pulse(notes,song.tempo);Part.feel.octave=0;
  if(band){song.FitKey(notes);song.Compose(section,false);}
  Draw();notice.Text=notes.Count+" notes captured. "+(band?"Backing updated. ":"")+"Play Section or tap the notes to edit.";
 }
 void Independent(){
  int[] order=(int[])song.Order.Clone();
  int free=Array.FindIndex(song.parts,p=>!order.Contains(Array.IndexOf(song.parts,p))&&p.words.Length==0&&p.take.Length==0&&p.lanes.All(l=>l.Count==0)&&p.clips.All(c=>c.pcm.Length==0));
  if(free<0){deskInfo.Text="No empty, unused section is available.";return;}
  Mark();song.parts[free]=song.parts[order[slot]].Copy();order[slot]=free;song.custom=order;section=free;Draw();Desk(3);deskInfo.Text="Independent copy in "+Song.Sections[free]+".";
 }
 void Manual(){
  try{
   string file=System.IO.Path.Combine(folder,"Svara-3.2-Guide.html");Directory.CreateDirectory(folder);
   using(var input=typeof(Studio).Assembly.GetManifestResourceStream("Guide")){
    if(input==null)throw new IOException("Guide is unavailable in this build.");
    using(var output=File.Create(file))input.CopyTo(output);
   }
   System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(file){UseShellExecute=true});
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"Offline guide");}
 }
}
