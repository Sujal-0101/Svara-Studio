using System;
using System.Linq;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Windows;
partial class Studio {
 static List<Hit> Rescan(byte[] raw,int tempo,int mode){
  int frames=Math.Min((int)Math.Ceiling(48000.0/tempo),(raw.Length+1919)/1920);
  if(frames==0)return new List<Hit>();
  var levels=new double[frames];var frame=new short[960];
  for(int j=0;j<frames;j++){
   double sum=0;
   for(int i=j*1920;i+1<Math.Min(raw.Length,(j+1)*1920);i+=2){
    double x=(short)(raw[i]|raw[i+1]<<8)/32768.0;sum+=x*x;
   }
   levels[j]=Math.Sqrt(sum/960);
  }
  Array.Sort(levels);
  double floor=levels[frames/10],signal=levels[frames*9/10];
  double gate=Math.Max(.00055,Math.Min(signal*.16,Math.Max(floor*1.8,signal*.022)));
  var readings=new List<double>();
  using(var pitch=new Audio()){
   for(int j=0;j<frames;j++){
    Array.Clear(frame,0,960);Buffer.BlockCopy(raw,j*1920,frame,0,Math.Min(1920,raw.Length-j*1920));
    readings.Add(pitch.Analyze(frame,gate));
   }
  }
  return Hum.Decode(CleanReadings(readings,raw),tempo,mode);
 }
 async void RetryHum(int mode){
  Hush();
  if(Part.take.Length==0){MessageBox.Show(this,"Record a hum with Tune + band or Tune only first. For a WAV, use Audio clips and Extract melody.","Retry hum");return;}
  var d=Dialog("Reading your original take",210);
  T(d,"Checking the quiet parts and finding note changes.",30,82,592,80,17,dim);
  var token=overlay;int bpm=song.tempo;var raw=Part.take;
  try{
   var notes=await Task.Run(()=>Rescan(raw,bpm,mode));
   if(overlay==token&&IsVisible)RetryPanel(mode,notes);
  }catch(Exception ex){if(overlay==token){ClosePanel();notice.Text=ex.Message;}}
 }
 void RetryPanel(int mode,List<Hit> notes){
  var d=Dialog("Retry hum   /   "+Song.Sections[section],551);
  T(d,"Smooth joins brief pitch slips. Quick listens for shorter notes. The original recording stays untouched.",31,77,591,72,17,dim);
  string[] labels={"Balanced","Smooth","Quick"};
  for(int i=0;i<3;i++){
   int k=i;Btn(d,labels[i],31+i*199,151,190,46,()=>RetryHum(k),mode==i?mint:sub,mode==i?dark:ink);
  }
  T(d,"Current   "+Part.lanes[0].Count+" notes     /     New   "+notes.Count+" notes     /     "+song.tempo+" bpm",31,218,595,31,17,mint,true);
  T(d,notes.Count==0?"No clear pitches. Try again with a single voice.":string.Join("   ",notes.Take(18).Select(n=>Pitch.Name(n.key)))+(notes.Count>18?" ...":""),31,256,592,65,17,ink);
  Btn(d,"Original",31,325,185,46,TakePlayback);
  if(notes.Count>0)Btn(d,"Hear new notes",226,325,209,46,()=>AuditionRetry(notes),sub,mint);
  Btn(d,"Stop",445,325,177,46,Hush);
  T(d,"Uses the first four bars at this tempo. Tune only replaces Melody. Tune + band also replaces chords, bass and drums.",31,392,591,66,15,dim);
  Btn(d,"Back",31,472,144,51,Repair);
  if(notes.Count>0){
   Btn(d,"Tune only",185,472,195,51,()=>ApplyMelody(notes,null,false));
   Btn(d,"Tune + band",390,472,232,51,()=>ApplyMelody(notes,null,true),mint,dark);
  }
 }
 async void AuditionRetry(List<Hit> notes){
  Hush();var token=overlay;long job=generation;var copy=song.Copy();int q=section;
  copy.parts[q].lanes[0]=notes;copy.parts[q].feel.octave=0;
  try{
   var wave=await Task.Run(()=>Render.AudioMix(copy,new[]{q},0));
   if(overlay==token&&generation==job&&IsVisible)StartPlayer(wave,(wave.Length-44)/192.0,new[]{q});
  }catch(Exception e){if(overlay==token)notice.Text=e.Message;}
 }
}
