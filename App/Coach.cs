using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
partial class Studio {
 Lesson own;
 int[] studyNotes;
 int phrase;
 static int Fold(int n,int lo,int hi){
  while(n<lo)n+=12;while(n>hi)n-=12;return n;
 }
 void StudyChoice(){
  Hush();var d=Dialog("Learn your melody",440);
  var melody=Part.lanes[0].OrderBy(n=>n.at).ThenByDescending(n=>n.key).GroupBy(n=>n.at).Select(g=>g.First().key+12*Part.feel.octave).ToArray();
  if(melody.Length==0){
   T(d,"Record a hum or build a tune in this section first. You can also start with a guided exercise.",31,92,590,110,18,ink);
   Btn(d,"Start here",31,243,590,55,()=>Navigate(7),mint,dark);return;
  }
  T(d,Song.Sections[section]+"   /   "+melody.Length+" notes   /   "+((melody.Length+7)/8)+" practice rounds",31,85,590,41,20,mint,true);
  T(d,"Learn up to eight pitches at a time, at your pace. Simultaneous notes use the highest pitch. Notes outside the practice range move by octaves.",31,145,594,112,17,dim);
  for(int i=0;i<3;i++){int p=i;
   Btn(d,new[]{"Piano","Guitar","Voice"}[i],31+i*200,272,189,54,()=>BeginStudy(melody,p,0),i==0?mint:sub,i==0?dark:ink);
  }
  T(d,"Connect a mic or use the highlighted touch keys. These rounds count separately from the built-in lessons.",31,350,592,75,16,dim);
 }
 void BeginStudy(int[] notes,int targetPage,int round){
  studyNotes=notes;phrase=round;
  int lo=targetPage==1?40:targetPage==2?45:48,hi=targetPage==1?71:targetPage==2?72:72;
  var keys=notes.Skip(8*round).Take(8).Select(n=>Fold(n,lo,hi)).ToArray();
  var strings=targetPage!=1?new int[0]:keys.Select(n=>Enumerable.Range(0,6).Where(i=>n>=tuning[i]&&n-tuning[i]<=7).OrderBy(i=>n-tuning[i]).First()+1).ToArray();
  var l=new Lesson(Song.Sections[section]+"   /   Round "+(round+1)+" of "+((notes.Length+7)/8),"Your melody",string.Join(" ",keys),
   "Tap Hear for the next pitch. Match it, then leave a short gap before the next note. Timing is free.","","",""+string.Join("",strings));
  Hush();click=play=false;page=targetPage;own=l;Reset();Draw();
 }
 void NextStudy(){
  if((phrase+1)*8<studyNotes.Length)BeginStudy(studyNotes,page,phrase+1);else Navigate(6);
 }
 bool inspect;
 void NoteInspector(Hit original){
  Hush();var d=Dialog("Edit note   /   "+Song.Tracks[active],549);
  var row=Part.Row(active);var n=original.Copy();bool drum=active==3;
  var status=T(d,"",31,79,590,51,22,mint,true);
  Action refresh=()=>status.Text=Pitch.Name(n.key)+"   /   Bar "+(1+n.at/16)+"   /   Step "+(1+n.at%16);
  refresh();
  if(!drum)Dial(d,31,146,267,"Pitch (MIDI)",n.key,0,127,x=>{n.key=x;refresh();});
  else T(d,"Drum hit",31,157,230,40,17,dim);
  Dial(d,352,146,267,"Velocity",n.vel,1,127,x=>n.vel=x);
  var duration=Dial(d,352,232,267,"Length in steps",n.len,1,64-n.at,x=>n.len=x);
  Dial(d,31,232,267,"Start step",n.at+1,1,64,x=>{n.at=x-1;duration.Maximum=64-n.at;refresh();});
  T(d,"Four steps make a beat. A timing edit snaps this note to the grid. Pitch movement is kept unless you flatten it.",31,307,590,74,16,dim);
  Btn(d,"Hear pitch",31,389,162,45,()=>PreviewKey(n.key),sub,mint);
  Btn(d,"Flatten bend",202,389,195,45,()=>{n.curve=new byte[0];status.Text="Bend removed. Apply to keep.";},sub,lilac);
  Btn(d,"Delete note",408,389,212,45,()=>{Mark();row.Remove(original);PianoRoll();},sub,red);
  Btn(d,"Cancel",31,461,184,53,PianoRoll);
  Btn(d,"Apply note",227,461,393,53,()=>{
   if(row.Any(h=>h!=original&&h.key==n.key&&h.at<n.at+n.len&&h.at+h.len>n.at)){status.Text="Overlapping pitch. Move or shorten the note.";return;}
   Mark();if(n.at!=original.at||n.len!=original.len)n.on=n.off=0;row[row.IndexOf(original)]=n;barNo=n.at/16;
   baseKey=Song.Clamp(n.key-6,0,116);PianoRoll();
  },mint,dark);
 }
}
