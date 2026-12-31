using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

using Microsoft.Win32;

partial class Studio {
 Song song=new Song();
 Scene Part{get{return song.parts[section];}}
 int section,active,barNo,baseKey=60,drawLen=2,drawVelocity=92;
 bool dirty,capturing,renderingExport;
 Stack<Song> undo=new Stack<Song>(),redo=new Stack<Song>();
 string songPath="";
 TextBlock transport,recordStats,clock;
 Border cursorLine;
 TextBox promptBox;
 bool loopMode;
 TextBlock lyricCue,nextCue;int lastCue=-1;
 Button pauseButton,loopButton;
 long generation;
 double playDuration;
 int[] playingOrder;
 readonly Dictionary<string,byte[]> previews=new Dictionary<string,byte[]>();
 void InvalidatePreview(){previews.Clear();generation++;}
 void Hush(){
  generation++;playDuration=0;playingOrder=null;
  a.Silence();if(pauseButton!=null)pauseButton.Content="Play";
  if(cursorLine!=null)cursorLine.Visibility=Visibility.Hidden;
  if(transport!=null)transport.Text="Ready";if(deskInfo!=null)deskInfo.Text="";
 }
 void Mark(){
  InvalidatePreview();Hush();dirty=true;edited++;lastActive=Now;
  if(undo.Count>=24)undo=new Stack<Song>(undo.Take(23).Reverse());
  undo.Push(song.Copy());redo.Clear();
 }
 void History(bool forward){
  var from=forward?redo:undo;if(from.Count==0){notice.Text="No more changes in that direction.";return;}
  copyMode=false;copySource=copyTrack=-1;InvalidatePreview();Hush();(forward?undo:redo).Push(song);song=from.Pop();dirty=true;edited++;Draw();
 }
 TextBox Field(Canvas c,string value,int x,int y,int w,int h,bool lines=false){
  return At(c,new TextBox{Text=value,Background=B(bg),Foreground=B(ink),CaretBrush=B(mint),SelectionBrush=B("#527A72"),BorderBrush=B(edge),FontSize=16,Padding=new Thickness(12,7,8,5),VerticalContentAlignment=lines?VerticalAlignment.Top:VerticalAlignment.Center,AcceptsReturn=lines,TextWrapping=lines?TextWrapping.Wrap:TextWrapping.NoWrap,VerticalScrollBarVisibility=lines?ScrollBarVisibility.Auto:ScrollBarVisibility.Hidden,MaxLength=lines?16000:500},x,y,w,h);
 }
 void Composer(){
  if(copyMode){copyMode=false;copySource=copyTrack=-1;}
  if(!pro){VoiceStage();return;}
  Btn(root,"Voice stage",429,27,134,46,()=>{Hush();pro=false;Draw();},lilac,dark);
  Btn(root,"Project  ⌄",571,27,116,46,Files);
  Btn(root,"Undo",695,27,79,46,()=>History(false),sub,undo.Count>0?ink:dim);
  Btn(root,"Redo",782,27,79,46,()=>History(true),sub,redo.Count>0?ink:dim);
  Btn(root,"Save",869,27,97,46,()=>SaveSong());
  Btn(root,"Export   ↗",974,27,169,46,Exports,mint,dark);
  Box(root,244,109,899,143,card,17,edge);
  T(root,"DESCRIBE YOUR SOUND",262,122,296,24,13,lilac,true);
  Btn(root,"Sound guide  ?",965,116,160,31,PaletteGuide,card,lilac,14);
  promptBox=Field(root,song.prompt,262,155,650,44);
  promptBox.TextChanged+=delegate{song.prompt=promptBox.Text;dirty=true;edited++;};
  Btn(root,"Build section",923,155,202,44,BuildSection,mint,dark);
  T(root,"Build keeps your tune and replaces its backing. Record to start with a hum.",263,212,664,29,15,dim);
  Btn(root,"Audio clips   "+Part.clips.Count(c=>c.pcm.Length>0)+"/4",937,206,188,35,()=>Desk(2),sub,peach,14);
  for(int i=0;i<3;i++){
   int q=i==2&&section>2?section:i;bool sel=q==section;
   Btn(root,Song.Sections[q]+(Enumerable.Range(0,12).Any(l=>song.Content(q,l))?"  •":""),244+i*103,268,97,43,()=>{Hush();section=q;Draw();},sel?"#27433D":sub,sel?mint:dim,15);}
  Btn(root,"●  Record",562,268,136,43,RecordPanel,"#462C34",red);
  Btn(root,"▷  Section",706,268,128,43,()=>Listen(false));
  Btn(root,"▷  Song",842,268,113,43,()=>Listen(true));
  Btn(root,"■  Stop",963,268,81,43,Hush);
  Btn(root,"Mix + FX",1052,268,91,43,()=>Desk(0));
  Box(root,244,326,899,261,card,17,edge);
  string[] colors={mint,lilac,peach,"#98BFFD"};
  T(root,"TAP TO EDIT",264,339,144,24,12,dim,true);
  for(int i=0;i<4;i++)T(root,"BAR  "+(i+1),453+i*147,339,115,23,12,dim,true);
  for(int r=0;r<4;r++){
   int lane=r,y=366+52*r;string color=song.mute[lane]?dim:colors[r];
   Btn(root,"",255,y,793,46,()=>EditLane(lane),"#222732",ink,14,7);
   T(root,Song.Tracks[r],267,y+3,132,22,15,color,true);
   T(root,Song.Sounds[song.patch[r]],267,y+24,154,22,13,dim);
   for(int k=0;k<16;k++)Line(root,451+k*36.75,y+2,451+k*36.75,y+43,k%4==0?"#505866":edge);
   var laneHits=Part.lanes[r];
   int min=laneHits.Count==0?0:laneHits.Min(n=>n.key),max=laneHits.Count==0?0:laneHits.Max(n=>n.key);
   foreach(var n in laneHits){
    var b=Box(root,452+n.at*9.1875,y+34-28.0*(n.key-min)/Math.Max(1,max-min),n.len*9.1875-1.6,6,color,2);
    b.IsHitTestVisible=false;b.Opacity=song.mute[r]?.3:.9;
   }
   if(laneHits.Count==0)T(root,r==0?"Hum, enter notes or build from words":"Empty",472,y+12,540,23,14,dim);
   Btn(root,song.mute[r]?"Off":"On",1061,y+3,65,39,()=>{Mark();song.mute[lane]=!song.mute[lane];Draw();},song.mute[r]?"#462C34":sub,song.mute[r]?red:mint,14);
  }
  cursorLine=Box(root,451,362,2,211,ink,1);cursorLine.IsHitTestVisible=false;cursorLine.Visibility=Visibility.Hidden;
  Btn(root,"Arrange song",244,602,162,44,ArrangePanel,lilac,dark);
  Btn(root,"Lyrics & ideas",414,602,148,44,Words);
  Btn(root,"New melody",570,602,146,44,NewMelody);
  Btn(root,"Original take",724,602,143,44,TakePlayback,sub,Part.take.Length==0?dim:ink);
  Btn(root,"−",884,602,47,44,()=>{Mark();song.tempo=Math.Max(50,song.tempo-2);Draw();});
  T(root,song.tempo+" bpm",931,612,160,27,17,ink,true,true);
  Btn(root,"+",1096,602,47,44,()=>{Mark();song.tempo=Math.Min(160,song.tempo+2);Draw();});
  transport=T(root,"Ready",245,663,382,29,16,mint,true);
  T(root,song.KeyName+"    /    "+(song.Order.Length*4+" bars")+"    /    "+(songPath==""?"Untitled":System.IO.Path.GetFileNameWithoutExtension(songPath))+(dirty?"  •":""),621,663,522,32,15,dim,true).TextAlignment=TextAlignment.Right;
  SongActions();
 }
 void BuildSection(){
  var preview=song.Copy();if(preview.Interpret()==0){PaletteGuide();return;}
  Mark();song=preview;
  bool has=Part.lanes[0].Count>0;
  song.seed++;if(has)song.FitKey(Part.lanes[0]);song.Compose(section,!has);
  Draw();notice.Text=(has?"Melody kept. ":"New melody. ")+Song.Sounds[song.patch[0]]+"   /   "+song.KeyName+"   /   "+song.tempo+" bpm.   Play Section to hear it.";
 }
 void NewMelody(){
  Mark();song.seed++;song.Compose(section,true);Draw();notice.Text="New melody and backing. Undo brings the old version back.";
 }
 void PaletteGuide(){
  var d=Dialog("Describe the sound in plain words",604);
  T(d,"The local engine reads these words and ignores unfamiliar ones. Tap an example, then Build section.",30,77,590,62,17,dim);
  string[] options={"Warm acoustic guitar, soft piano chords, gentle drums, 74 bpm","Dreamy glass bells, pad chords, A minor, no drums, 68 bpm","Bright electric piano, punchy drums, full band, 106 bpm","Bansuri flute, spacious guitar chords, D minor, 76 bpm"};
  for(int j=0;j<4;j++){string s=options[j];Btn(d,s,29,147+j*54,595,47,()=>{promptBox.Text=s;ClosePanel();},sub,mint,15);}
  T(d,"Try warm, bright, dark, dry, dreamy, intimate, sparse, steady or busy. The first instrument is the lead. Add “piano chords” or “pad chords” to choose a backing sound. Try “no bass”, “no drums”, “solo” or “full band”.",31,375,590,130,17);
  T(d,"Sound and tempo apply across the project. Build changes notes in the selected section only. Use Mix to fine-tune the sound.",31,506,590,86,16,dim);
 }
 void ArrangePanel(){
  var d=Dialog("Shape the song",450);
  T(d,"Choosing a preset replaces your custom Timeline order.",31,77,593,44,17,dim);
  string[] forms={"Verse  /  Chorus","Verse  /  Chorus  /  Verse  /  Chorus  /  Bridge  /  Chorus","Double each section of the 24-bar form"};
  for(int j=0;j<3;j++){int i=j;Btn(d,Song.FormNames[j]+"     "+forms[j],29,125+j*53,596,45,()=>{Mark();song.custom=new int[0];song.form=i;Draw();ArrangePanel();},song.custom.Length==0&&song.form==j?mint:sub,song.custom.Length==0&&song.form==j?dark:ink,14);}
  T(d,"Create variations uses "+Song.Sections[section]+" to update Verse, Chorus and Bridge. Your source and all raw audio stay intact. Keep sections leaves notes alone.",32,295,586,82,16,dim);
  Btn(d,"Keep sections",29,385,211,46,ClosePanel);
  Btn(d,"Create variations",249,385,375,46,()=>{if(!Part.lanes[0].Any()){ClosePanel();notice.Text="Record or build a melody first.";return;}Mark();song.Extend(section);Draw();notice.Text="Song arranged. Press Song to listen or Undo to go back.";},lilac,dark);
 }
 void Words(){
  var d=Dialog(Song.Sections[section]+"   /   Lyrics & ideas",511);
  T(d,"Type a lyric in any language, breath marks or a reminder of the feeling you want. Saved in your project.",32,78,593,65,17,dim);
  var box=Field(d,Part.words,31,149,592,262,true);
  Btn(d,"Keep these words",31,435,592,49,()=>{Mark();Part.words=box.Text;Draw();},mint,dark);
 }
 void Mixer(){
  var d=Dialog("Mix & sound",586);
  T(d,"Tap a sound to cycle instruments. The mix applies to all sections.",30,73,598,50,16,dim);
  T(d,"TRACK",31,126,114,24,12,dim,true);T(d,"SOUND",139,126,152,24,12,dim,true);T(d,"LEVEL",337,126,97,24,12,dim,true);T(d,"LEFT  /  RIGHT",485,126,132,24,12,dim,true);
  for(int i=0;i<4;i++){
   int q=i,y=156+i*60;
   T(d,Song.Tracks[i],31,y+9,103,26,16,ink,true);
   Btn(d,Song.Sounds[song.patch[i]],127,y,151,44,()=>{if(q==3)return;Mark();song.patch[q]=Song.NextPatch(song.patch[q]);Draw();Mixer();},sub,q==3?dim:mint);
   Adjust(d,292,y,song.volume[q],v=>song.volume[q]=Song.Clamp(v,0,100),5);
   Adjust(d,468,y,song.pan[q],v=>song.pan[q]=Song.Clamp(v,-100,100),10);
  }
  Line(d,31,404,619,404,edge);T(d,"Brightness",31,433,151,33,16);
  Adjust(d,156,424,song.light,v=>song.light=Song.Clamp(v,0,100),10);
  T(d,"Echo",387,433,70,31,16);Adjust(d,468,424,song.space,v=>song.space=Song.Clamp(v,0,100),10);
  Btn(d,"Play section",30,502,218,49,()=>{ClosePanel();Listen(false);},mint,dark);
  Btn(d,"Done",261,502,363,49,ClosePanel);
 }
 void Adjust(Canvas d,int x,int y,int value,Action<int> set,int inc){
  Btn(d,"−",x,y,42,44,()=>{Mark();set(value-inc);Draw();Mixer();});
  T(d,value.ToString(),x+42,y+10,61,27,15,ink,true,true);
  Btn(d,"+",x+103,y,42,44,()=>{Mark();set(value+inc);Draw();Mixer();});
 }
 void EditLane(int lane){
  Hush();inspect=false;active=lane;barNo=0;
  if(Part.Row(lane).Any()){var row=Part.Row(lane);baseKey=Song.Clamp((int)row.Average(n=>n.key)-6,0,116);barNo=row.Min(n=>n.at)/16;}
  else baseKey=lane==0?57:lane==1?48:36;
  PianoRoll();
 }
 void PianoRoll(){
  ClosePanel();overlay=At(root,new Canvas{Background=B("#DD080A0D")},0,0,1180,780);
  var d=At(overlay,new Canvas(),70,25,1040,730);Box(d,0,0,1040,730,card,19,edge);
  T(d,Song.Sections[section]+"   /   "+Song.Tracks[active],29,18,363,47,25,ink,true);
  for(int i=0;i<4;i++){int j=i;Btn(d,"Bar "+(i+1),390+i*117,18,108,42,()=>{barNo=j;PianoRoll();},i==barNo?mint:sub,i==barNo?dark:ink);}
  Btn(d,"Done",883,18,128,42,()=>Draw(),mint,dark);
  Btn(d,inspect?"Edit note":"Draw notes",25,70,148,37,()=>{inspect=!inspect;PianoRoll();},inspect?mint:sub,inspect?dark:mint,15);
  T(d,inspect?"Tap a filled block to change it.":"Tap to draw or erase. Tap Draw to switch.",184,79,312,36,14,dim);
  Btn(d,"Strength  "+drawVelocity,500,70,134,37,()=>{drawVelocity=drawVelocity==92?116:drawVelocity==116?58:92;PianoRoll();},sub,lilac);
  Btn(d,"Softer",646,70,105,37,()=>{Mark();foreach(var h in Part.Row(active).Where(h=>h.at/16==barNo))h.vel=Math.Max(1,h.vel-10);PianoRoll();});
  Btn(d,"Louder",762,70,105,37,()=>{Mark();foreach(var h in Part.Row(active).Where(h=>h.at/16==barNo))h.vel=Math.Min(127,h.vel+10);PianoRoll();});
  Btn(d,"Straighten",877,70,129,37,()=>{Mark();foreach(var h in Part.Row(active).Where(h=>h.at/16==barNo)){h.at=h.at/2*2;h.on=h.off=0;h.len=Math.Min(64-h.at,h.len);}PianoRoll();});
  bool kit=active==3;var row=Part.Row(active);
  for(int c=0;c<16;c++)T(d,c%4==0?(1+c/4).ToString():new[]{"","e","+","a"}[c%4],122+c*55,113,51,27,14,c%4==0?mint:dim,true,true);
  for(int y=0;y<(kit?3:12);y++){
   int n=kit?Song.Kit[y]:baseKey+11-y;int h=kit?141:35;
   Btn(d,kit?new[]{"Hat","Snare","Kick"}[y]:Pitch.Name(n),23,140+y*h,86,h-3,()=>PreviewKey(n),card,Pitch.Names[n%12].Length==1?ink:lilac);
   for(int i=0;i<16;i++){
    int pos=barNo*16+i;Hit hit=row.FirstOrDefault(k=>k.key==n&&k.at<=pos&&k.at+k.len>pos);
    Btn(d,hit!=null&&hit.at==pos?"•":"",122+i*55,140+y*h,53,h-3,()=>{
     if(inspect){if(hit!=null)NoteInspector(hit);return;}
     if(hit==null&&row.Count>=512){MessageBox.Show("This track is full. Continue in another section.");return;}
     Mark();if(hit!=null)row.Remove(hit);else{
      int len=kit?1:Math.Min(drawLen,16-pos%16);
      row.RemoveAll(k=>k.key==n&&k.at>=pos&&k.at<pos+len);row.Add(new Hit(pos,n,len,drawVelocity));PreviewKey(n);}
     PianoRoll();
    },hit!=null?mint:i%4==0?"#394253":sub,dark,17,5);
   }
  }
  if(!kit){
   Btn(d,"Lower",24,581,100,45,()=>{baseKey=Math.Max(0,baseKey-6);PianoRoll();});
   Btn(d,"Higher",133,581,100,45,()=>{baseKey=Math.Min(116,baseKey+6);PianoRoll();});
   T(d,"Note length",265,593,135,32,16,dim);
   int[] lens={1,2,4,8,16};string[] labels={"¼ beat","½ beat","1 beat","2 beats","4 beats"};
   for(int j=0;j<5;j++){int k=j;Btn(d,labels[j],385+j*117,581,109,45,()=>{drawLen=lens[k];PianoRoll();},drawLen==lens[j]?lilac:sub,drawLen==lens[j]?dark:ink);}
  }else Btn(d,"Copy my Beat lab bar here",25,581,290,45,()=>{Mark();row.RemoveAll(n=>n.at/16==barNo);for(int k=0;k<3;k++)for(int t=0;t<16;t++)if(grid[k,t])row.Add(new Hit(barNo*16+t,Song.Kit[2-k],1));PianoRoll();});
  Btn(d,"Undo",24,655,125,46,()=>{History(false);PianoRoll();});
  Btn(d,"Clear bar",158,655,156,46,()=>{Mark();row.RemoveAll(n=>n.at/16==barNo);PianoRoll();},sub,red);
  Btn(d,"Copy to next bar",323,655,201,46,()=>{int target=(barNo+1)%4;if(row.Count(n=>n.at/16!=target)+row.Count(n=>n.at/16==barNo)>512){MessageBox.Show("This track is full. Continue in another section.");return;}Mark();row.RemoveAll(n=>n.at/16==target);foreach(var n in row.Where(n=>n.at/16==barNo).ToList()){var clone=n.Copy();clone.at=target*16+n.at%16;clone.len=Math.Min(n.len,16-n.at%16);row.Add(clone);}barNo=target;PianoRoll();});
  Btn(d,"Re-roll",532,655,113,46,()=>Reroll(active,barNo,barNo),sub,lilac);
  Btn(d,"Hear this track",654,655,170,46,()=>{Draw();Listen(false,active);});
  Btn(d,"Hear section",835,655,171,46,()=>{Draw();Listen(false);},mint,dark);
 }
 void PreviewKey(int n){Sound(new[]{active!=3?n:n==36?-3:n==38?-4:-5},.34);}

 List<double> freq=new List<double>();
 List<Hit> played=new List<Hit>();
 Dictionary<int,int> starts=new Dictionary<int,int>();
 MemoryStream recorded;
 double countStart;
 int captureT;
 int captureMode=0;
 void RecordPanel(){captureMode=0;CaptureOptions();}
 void CaptureOptions(){
  Hush();cue=null;longArm=captureMode==6;var d=Dialog(longArm?"Record full song vocal":"Capture a four-bar idea",682);
  T(d,"Choose a mode, then tap your input below. Count four flashes before you begin. Use headphones and hum one note at a time.",30,75,595,87,17,dim);
  string[] modes={"Tune + band","Tune only","Audio A","Audio B","Audio C","Audio D"};
  if(longArm)T(d,"One continuous mic take   /   "+song.Order.Length*4+" bars   /   "+song.tempo+" bpm",30,164,590,44,18,mint,true);
  else for(int i=0;i<6;i++){int m=i;Btn(d,modes[i],30+(i<2?i*128:256+(i-2)*85),161,i<2?122:81,43,()=>{captureMode=m;CaptureOptions();},m==captureMode?mint:sub,m==captureMode?dark:ink,14);}
  var stack=new StackPanel();At(d,new ScrollViewer{Content=stack,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly},30,220,598,166);
  if(captureMode>=2)Btn(d,backingOn?"Play backing in headphones   /   On":"Play backing in headphones   /   Off",30,393,591,44,()=>{backingOn=!backingOn;CaptureOptions();},sub,backingOn?mint:ink);
  for(int i=0;i<2;i++){
   bool midi=i==1;if(midi&&captureMode>1)continue;int num=0;foreach(string name in Audio.Devices(midi)){
    int id=num++;var line=new Canvas{Height=61};stack.Children.Add(line);
    Btn(line,(midi?"MIDI   /   ":"Mic   /   ")+name,0,0,556,54,()=>Arm(midi,id),sub,mint,16);
   }
  }
  T(d,longArm?"Sing through the timeline. Use headphones for backing. No live mic monitoring. Stop early to keep a shorter recording.":captureMode>=2?"Keep the actual sound of your voice or instrument in the mix, even without a clear pitch. Up to four bars.":captureMode==0?"Turn your hum into notes and automatically replace the backing using the current mix and key settings.":"Turn the take into editable melody notes. Backing stays as it is.",30,459,590,85,17);
  T(d,"A successful take replaces "+(longArm?"the full song vocal":(captureMode>=2?modes[captureMode]:"the melody and original take")+" in "+Song.Sections[section])+". Undo restores it. Mic audio stays in your local project.",30,554,588,86,16,peach);
 }
 void StartCapture(bool midi,int id){
  try{
   captureSections=captureMode==6?song.Order.Length:1;recordShift=0;
   a.Start(midi,id);capturing=true;countStart=Now+240000.0/song.tempo;captureT=0;
   freq.Clear();played.Clear();starts.Clear();recorded=new MemoryStream((int)Math.Ceiling(48000.0*captureSections/song.tempo)*1920);
   bool longTake=captureMode==6;var d=Dialog("Record   /   "+(longTake?"Song vocal":Song.Sections[section]),longTake?662:408);
   d.Children.RemoveAt(2);
   clock=T(d,"4",20,85,614,104,51,mint,true,true);
   recordStats=T(d,"Get ready…",20,212,614,40,19,ink,true,true);
   lastCue=-1;
   if(longTake){
    Box(d,30,255,594,242,bg,14);
    nextCue=T(d,"First   /   "+Song.Sections[song.Order[0]],48,271,556,31,16,mint,true);
    lyricCue=T(d,song.parts[song.Order[0]].words,48,314,552,168,20,ink);
    T(d,"Add words in Pro view before recording. The cue follows each section.",31,515,592,55,15,dim);
   }
   Btn(d,"Cancel",30,longTake?582:317,189,55,CancelCapture);
   Btn(d,"Stop & use take",232,longTake?582:317,391,55,FinishCapture,"#533139",red,18);
  }catch(Exception e){capturing=false;Disconnect();ClosePanel();notice.Text=e.Message+"   •   Check Windows microphone access or close Live and retry.";}
 }
 void CaptureFrame(double hz){
  if(Now<countStart||freq.Count>=Math.Ceiling(48000.0*captureSections/song.tempo))return;
  freq.Add(hz);byte[] bytes=frameBytes;Buffer.BlockCopy(a.Frame,0,bytes,0,bytes.Length);recorded.Write(bytes,0,bytes.Length);
  if(captureMode>=2){int peak=0;foreach(short v in a.Frame)peak=Math.Max(peak,Math.Abs((int)v));recordStats.Text="Mic level   "+(100*peak/32768)+"%"+(peak>=32300?"    /    Move back a little":"");return;}
  if(hz>0)recordStats.Text=Pitch.Name((int)Math.Round(Pitch.Number(hz)))+"     /     "+hz.ToString("F1")+" Hz";
 }
 void CaptureMidi(int e){
  if(Now<countStart||played.Count>=512)return;
  int n=(e>>8)&127;int pos=Song.Clamp((int)Math.Round((Now-countStart)*song.tempo/15000),0,63);
  if((e&240)==144&&((e>>16)&127)>0){
   starts[n]=pos;Sound(new[]{n},.29);recordStats.Text=Pitch.Name(n);
  }else if(starts.ContainsKey(n)){played.Add(new Hit(starts[n],n,pos-starts[n]));starts.Remove(n);}
 }
 void CancelCapture(){cue=null;Hush();capturing=false;Disconnect();ClosePanel();if(recorded!=null)recorded.Dispose();recorded=null;}
 void FinishCapture(){
  if(!capturing)return;
  var raw=recorded.ToArray();
  foreach(var pair in starts)played.Add(new Hit(pair.Value,pair.Key,Math.Max(1,captureT-pair.Value)));
  bool mic=a.Mic;var notes=mic&&captureMode<2?Hum.Decode(CleanReadings(freq,raw),song.tempo):played.OrderBy(t=>t.at).ToList();
  CancelCapture();
  if(captureMode>=2&&mic){
   if(raw.Length<9600){notice.Text="Take too short. Wait for Bar 1 and record again.";return;}
   if(captureMode==6){Mark();song.SetVocal(raw,recordShift);Draw();SongVocal();return;}
   Mark();Part.clips[captureMode-2]=new Clip{name="Mic take",pcm=raw,fine=recordShift};Draw();deskLane=captureMode+2;Desk(2);return;
  }
  if(mic&&raw.Length>=9600&&notes.Count==0)notes=Rescan(raw,song.tempo,0);
  if(notes.Count==0){
   if(raw.Length>=9600){
    var d=Dialog("Keep this recording?",280);
    T(d,"No steady pitches were found. Keep the audio as your original take, replacing the previous take only. Your notes stay unchanged.",30,78,590,90,17,dim);
    Btn(d,"Discard new take",30,190,260,48,ClosePanel);Btn(d,"Keep recording",307,190,311,48,()=>{Mark();Remember(raw);Draw();notice.Text="Kept as Original take. Open Takes to use it in your mix.";},mint,dark);
   }else notice.Text="No notes. Wait for Bar 1, then try a longer tone.";
   return;
  }
  ApplyMelody(notes,raw,captureMode==0);
 }
 void ComposerTick(){
  if(capturing){
   double beats=(Now-countStart)*song.tempo/60000;
   if(beats<0){clock.Text=Math.Ceiling(-beats).ToString("0");return;}
   StartCue();captureT=(int)(beats*4);clock.Foreground=B(red);
   clock.Text="●   Bar "+Math.Min(captureSections*4,1+(int)beats/4)+"    /    "+(1+(int)beats%4);
   if(captureMode==6){
    int ix=Math.Min(song.Order.Length-1,captureT/64);
    if(ix!=lastCue){
     lastCue=ix;int q=song.Order[ix];
     nextCue.Text=Song.Sections[q]+"    /    "+(ix+1)+" of "+song.Order.Length+(ix+1<song.Order.Length?"     Next   "+Song.Sections[song.Order[ix+1]]:"     Last section");
     lyricCue.Text=song.parts[q].words.Length==0?"Follow the count and listen to your backing.":song.parts[q].words;
    }
   }
   if(captureT>=64*captureSections)FinishCapture();return;
  }
  if(playDuration<=0)return;
  if(!a.HasTrack){Hush();return;}
  if(a.Paused)return;
  double ratio=Math.Min(.999999,a.Position/48.0/playDuration);
  if(playingOrder==null)return;
  double progress=ratio*playingOrder.Length;int idx=(int)progress;
  transport.Text=Song.Sections[playingOrder[idx]]+"    /    Bar "+(1+(int)(progress*4))+"   •   "+(a.Position/48000)+" s";
  if(deskInfo!=null)deskInfo.Text=transport.Text;
  cursorLine.Visibility=Visibility.Visible;Canvas.SetLeft(cursorLine,(pro?451:270)+(pro?588:832)*(progress-idx));
 }
 void TakePlayback(){
  if(Part.take.Length==0){notice.Text="No mic recording in this section. Record a hum first.";return;}
  int offset=playingOrder!=null&&playingOrder.Length==1&&playingOrder[0]==section&&a.HasTrack?a.Position:0;
  Hush();StartPlayer(Render.Wave(Part.take,48000,1),Part.take.Length/96.0,null,offset<Part.take.Length/2?offset:0);
 }
 void StartPlayer(byte[] wav,double length,int[] order,int offset=0){
  try{
   a.PlayFile(wav,loopMode,offset);if(pauseButton!=null)pauseButton.Content="Pause";
   playingOrder=order;playDuration=length;transport.Text=order==null?"Playing your original take":"Playing…";
  }catch(Exception ex){Hush();notice.Text=ex.Message;}
 }
 int[] Order(bool full){return full?song.Order:new[]{section};}
 bool HasMusic(int[] order,int solo=-1,bool full=false){return song.master>0&&(full&&solo<0&&song.HasVocal()&&!song.vocalMute&&song.vocalGain>0||order.Any(q=>Enumerable.Range(0,12).Any(i=>(solo<0?song.Enabled(i):solo==i)&&song.Level(i)>0&&song.Content(q,i))));}
 async void Listen(bool full,int solo=-1){
  int offset=!full&&a.HasTrack&&playDuration>0&&(playingOrder==null||playingOrder.Length==1&&playingOrder[0]==section)?a.Position:0;
  Hush();var seq=Order(full);
  if(!HasMusic(seq,solo,full)){if(deskInfo!=null)deskInfo.Text="No audible tracks in this selection.";notice.Text="Nothing audible here. Add notes, turn a track on or arrange the song.";return;}
  if(full&&!song.HasVocal()&&seq.Any(i=>!Enumerable.Range(0,12).Any(lane=>song.Content(i,lane)))){notice.Text="An empty section plays as silence. Check Arrange.";}
  long job=generation;Song snapshot=song.Copy();transport.Text="Preparing audio…";
  string cacheKey=section+"/"+solo;
  try{
   byte[] wav;
   if(full||!previews.TryGetValue(cacheKey,out wav)){
    wav=await Task.Run(()=>full?Render.SongMix(snapshot,seq):Render.AudioMix(snapshot,seq,solo));if(job!=generation)return;
    if(!full){if(previews.Count>5)previews.Clear();previews[cacheKey]=wav;}
   }
   StartPlayer(wav,(wav.Length-44)/192.0,seq,offset<(wav.Length-44)/4?offset:0);
  }
  catch(Exception ex){notice.Text=ex.Message;}
 }
 void Files(){
  var d=Dialog("Your project",527);
  T(d,"A .svara project stores notes, lyrics, mixer settings and any raw mic takes. Export WAV to share a mix or MIDI to edit in Live.",30,76,591,91,17,dim);
  Btn(d,"Open project",30,179,283,52,()=>{ClosePanel();if(!CanLeaveSong())return;
   var dialog=new OpenFileDialog{Filter="Svara project|*.svara"};
   if(dialog.ShowDialog(this)!=true)return;
   try{Song fresh;using(var stream=File.OpenRead(dialog.FileName))fresh=Song.Read(stream);ReplaceSong(fresh,dialog.FileName);}
   catch{notice.Text="Could not read this project. Your open song is unchanged.";}
  });
  Btn(d,"Save a copy",325,179,297,52,()=>{ClosePanel();SaveSong(true);});
  Btn(d,"New blank project",30,245,592,52,()=>{ClosePanel();if(CanLeaveSong())ReplaceSong(new Song(),"");});
  Btn(d,"Recovery copies",30,379,285,52,Recovery,sub,mint);
  Btn(d,"Import MIDI",325,379,297,52,ImportMidi,sub,lilac);
  T(d,"While editing, Svara keeps up to three local recovery copies, including recorded voice. Save your project separately.",31,445,590,65,15,dim);
  Btn(d,"How do I start?",30,311,592,52,()=>{Set("course",4);Navigate(7);},sub,lilac);
 }
 void ReplaceSong(Song value,string path){InvalidatePreview();Hush();lastVibe=null;copyMode=false;copyTrack=copySource=-1;directive="";song=value;songPath=path;dirty=false;section=song.Order[0];undo.Clear();redo.Clear();Draw();}
 bool CanLeaveSong(){
  if(!dirty)return true;
  var answer=MessageBox.Show(this,"Save this project before leaving it? Choosing No closes without saving. Local recovery copies may remain.","Svara",MessageBoxButton.YesNoCancel);
  return answer==MessageBoxResult.No||answer==MessageBoxResult.Yes&&SaveSong();
 }
 bool SaveSong(bool copy=false){
  string path=songPath;
  if(copy||path==""){
   var d=new SaveFileDialog{Filter="Svara project|*.svara",FileName="My idea.svara",DefaultExt=".svara"};if(d.ShowDialog(this)!=true)return false;path=d.FileName;
  }
  try{
   string scratch=path+"."+Guid.NewGuid().ToString("N")+".tmp";
   using(var f=File.Create(scratch))song.Write(f);
   if(File.Exists(path))File.Replace(scratch,path,null);else File.Move(scratch,path);
   songPath=path;dirty=false;
   if(page==6)Draw();notice.Text="Saved   •   "+System.IO.Path.GetFileName(path);return true;
  }catch(Exception ex){notice.Text="Could not save. "+ex.Message;return false;}
 }
 void Exports(){
  Hush();var d=Dialog("Export your idea",548);
  T(d,"WAV uses the current mix. MIDI includes every note track, even muted ones. Drag the MIDI file into Live to choose new instruments.",31,77,589,90,17,dim);
  for(int i=0;i<4;i++){bool full=i>=2,midi=i%2!=0;Btn(d,(full?"Song":"Section")+(midi?"   /   MIDI":"   /   WAV"),30+303*(i%2),179+i/2*65,287,54,()=>Bounce(full,midi),sub,mint);}
  Btn(d,"Original recording   /   WAV",30,316,590,49,()=>Bounce(false,false,true));
  Btn(d,"Song   /   24-bit WAV",30,379,590,49,()=>Bounce(true,false,false,true),sub,mint);
  T(d,"Songs follow Timeline order. Empty sections export as rests. Add the original take via Audio clips to include it.",31,449,589,76,16,dim);
 }
 async void Bounce(bool full,bool midi,bool raw=false,bool hi=false){
  if(renderingExport||savingStems)return;ClosePanel();int[] seq=Order(full);Song snap=song.Copy();byte[] source=Part.take;
  if(raw?source.Length==0:midi?!seq.Any(i=>song.parts[i].lanes.Any(row=>row.Count>0)):!HasMusic(seq,-1,full)){notice.Text="Nothing to export here yet.";return;}
  string ext=midi?".mid":".wav";
  var d=new SaveFileDialog{Filter=midi?"Standard MIDI|*.mid":"Wave audio|*.wav",FileName="Svara-"+(raw?"Voice":full?"Song":Song.Sections[section])+"-"+song.tempo+"bpm"+(hi?"-24bit":"")+ext};
  if(d.ShowDialog(this)!=true)return;
  renderingExport=true;notice.Text="Exporting…";string path=d.FileName;
  try{
   byte[] bytes=await Task.Run(()=>raw?Render.Wave(source,48000,1):midi?Render.Midi(snap,seq):hi?Render.HiRes(snap,seq):full?Render.SongMix(snap,seq):Render.AudioMix(snap,seq));
   string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";File.WriteAllBytes(temp,bytes);if(File.Exists(path))File.Replace(temp,path,null);else File.Move(temp,path);notice.Text="Exported   •   "+System.IO.Path.GetFileName(path);
  }catch(Exception e){notice.Text=e.Message;}finally{renderingExport=false;}
 }
}
