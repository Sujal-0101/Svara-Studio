using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Text.RegularExpressions;
using System.Collections.Generic;

partial class Studio {
 bool pro;
 string directive="";
 Song lastVibe;
 int vibeSection;
 void VoiceStage(){
  var feel=Part.feel;bool has=Part.lanes[0].Any(),mic=Part.take.Length>0;
  Btn(root,"Pro view",451,28,119,45,()=>{Hush();pro=true;Draw();},sub,lilac);
  Btn(root,"Project",579,28,104,45,Files);
  Btn(root,"Undo",692,28,89,45,()=>History(false),sub,undo.Count>0?ink:dim);
  Btn(root,"Save",790,28,84,45,()=>SaveSong());
  Btn(root,"Live pack",883,28,121,45,BounceStems);
  Btn(root,"Export",1013,28,130,45,Exports,mint,dark);
  Box(root,244,110,899,276,"#19252B",20,"#30454A");
  T(root,"01    /    VOICE STAGE",267,129,214,26,13,mint,true);
  Btn(root,Song.Sections[section]+"   v",480,123,124,39,PickSection,"#2A3C42",ink);
  Btn(root,"Song vocal"+(song.HasVocal()?"  +":""),615,123,146,39,SongVocal,sub,peach,15);
  T(root,"Monitor   "+a.Volume+"%",777,132,155,25,14,mint,true);
  T(root,"Master export   "+song.master+"%",942,132,187,25,14,peach,true);
  if(!has&&!mic){
   T(root,"Hum the idea while it’s fresh.",268,172,560,46,29,ink,true);
   T(root,"Wait for Bar 1. Sing one note at a time.",269,225,500,38,17,dim);
   Wave(root,780,212,310,54,mint);
  }else{
   for(int i=0;i<=16;i++)Line(root,270+i*52,178,270+i*52,268,i%4==0?"#405860":"#25373E");
   if(mic)for(int j=0;j<416;j++){
    int count=Part.take.Length/2,peak=0;double frames=46080000.0/song.tempo;
    for(int i=(int)(j*frames/416);i<Math.Min(count,(int)((j+1)*frames/416));i+=13)
     peak=Math.Max(peak,Math.Abs((int)(short)(Part.take[2*i]|Part.take[2*i+1]<<8)));
    double h=peak*39.0/32768;if(peak>0)Line(root,270+j*2,223-h,270+j*2,223+h,"#466461",1.5);
   }
   if(has){
    int lo=Part.lanes[0].Min(n=>n.key),hi=Part.lanes[0].Max(n=>n.key);
    foreach(var n in Part.lanes[0]){
     double x=270+13*Hum.Point(n,false,1000,song,feel)/1000.0,y=253-60.0*(n.key-lo)/Math.Max(2,hi-lo);
     double w=Math.Max(4,13*Hum.Point(n,true,1000,song,feel)/1000.0+270-x-2);
     Box(root,x,y,w,6,mint,3).IsHitTestVisible=false;
    }
   }
   Btn(root,"",264,171,851,100,()=>EditLane(0),"#01000000");
  }
  cursorLine=Box(root,270,174,2,94,ink,1);cursorLine.Visibility=Visibility.Hidden;cursorLine.IsHitTestVisible=false;
  Btn(root,"Record",266,281,147,52,RecordPanel,"#FBA6A1",dark,18);
  Btn(root,"Original take",422,281,152,52,TakePlayback,"#2B3C43",mic?ink:dim);
  Btn(root,"Melody",583,281,122,52,()=>Listen(false,0),"#2B3C43",mint);
  Btn(root,"Section",714,281,125,52,()=>Listen(false),mint,dark);
  Btn(root,"Song",848,281,109,52,()=>Listen(true),"#2B3C43");
  Btn(root,"Stop   F9",966,281,154,52,Hush,"#2B3C43",ink);
  transport=T(root,has?Part.lanes[0].Count+" notes   /   Tap the notes to edit":"Ready to capture",269,347,350,28,15,mint,true);
  T(root,song.KeyName+"   /   "+song.tempo+" bpm",616,347,220,28,15,ink,true);
  Btn(root,feel.pulse>0?"Try "+feel.pulse+" bpm":"Tap tempo",854,340,135,38,()=>{if(feel.pulse>0)TryTempo();else TapSpeed();},"#25363E",lilac,14);
  Btn(root,"Audio clips",998,340,122,38,()=>Desk(2),"#25363E",peach,14);
  T(root,"02    /    CHOOSE A FEEL",245,406,221,25,13,lilac,true);
  T(root,"Keeps your tune and rewrites the backing",471,406,362,28,14,dim);
  Btn(root,"Learn my tune",827,396,162,39,StudyChoice,sub,peach,15);
  Btn(root,"Undo vibe",999,396,143,39,UndoVibe,sub,lastVibe!=null?mint:dim);
  string[] paints={"#372E2B","#302D45","#203C3B"}, accents={peach,lilac,mint};
  string[] caption={"Close and quiet","Big lift and a third","Swing and a double"};
  for(int i=0;i<3;i++){
   int k=i,x=244+i*303;string color=accents[i];
   Btn(root,"",x,443,293,89,()=>Direction(Vault.Cards[k]),paints[i]);
   T(root,Vault.Cards[i]+(feel.vibe==Vault.Cards[i]?"  +":""),x+17,455,185,32,21,color,true);
   T(root,caption[i],x+17,492,214,30,15,ink);
   for(int j=0;j<7;j++){int h=5+(j*11+7*i)%17;Line(root,x+230+6*j,485-h,x+230+6*j,485+h,color,3);}
  }
  T(root,"03    /    DIRECT THE SOUND",245,555,322,23,13,mint,true);
  T(root,"Try “make this verse drier and closer” or “give the hook a huge lift”",559,551,583,30,15,dim);
  var field=Field(root,directive,244,588,707,51);
  field.TextChanged+=delegate{directive=field.Text;};
  field.KeyDown+=delegate(object o,System.Windows.Input.KeyEventArgs e){if(e.Key==System.Windows.Input.Key.Enter){e.Handled=true;Direction(directive);}};
  Btn(root,"Review changes",961,588,182,51,()=>Direction(directive),mint,dark);
  Btn(root,"Repair",244,656,132,49,Repair,sub,peach);
  Btn(root,"Native Vault",386,656,160,49,MacroPanel,sub,lilac);
  Btn(root,"Arrange",556,656,133,49,()=>Desk(3));
  Btn(root,"Takes",699,656,119,49,TakeBank);
  Btn(root,"Mix",828,656,105,49,()=>Desk(0));
  Btn(root,"Session",943,656,112,49,()=>Desk(4),lilac,dark);
  Btn(root,"F1",1065,656,78,49,Manual);
  T(root,(songPath==""?"Untitled":System.IO.Path.GetFileNameWithoutExtension(songPath))+(dirty?"  *":"")+"     /     "+(song.Order.Length*4)+" bars     /     "+(feel.vibe==""?"Custom":feel.vibe)+"     /     "+Vault.Layers[feel.harmony],246,718,880,27,15,dim);
  pauseButton=new Button();
 }
 void PickSection(){
  var d=Dialog("Choose a section",389);
  for(int i=0;i<8;i++){int k=i;Btn(d,Song.Sections[i]+(song.parts[i].lanes[0].Any()?"   +":""),30+300*(i%2),84+61*(i/2),289,51,()=>{Hush();section=k;Draw();},section==i?mint:sub,section==i?dark:ink);}
  T(d,"To change the playback order, open Arrange.",32,341,590,28,15,dim);
 }
 void TryTempo(){
  int tempo=Part.feel.pulse;var d=Dialog("Try "+tempo+" bpm?",329);
  T(d,"This estimate uses the spacing between notes. It can be half or double your intended speed. Applying it changes the whole song. Audio clips keep their original speed.",31,80,594,119,17,dim);
  Btn(d,"Tap instead",31,231,220,53,()=>{Mark();Part.feel.pulse=0;Draw();});
  Btn(d,"Use "+tempo+" bpm",266,231,352,53,()=>{Mark();song.tempo=tempo;Part.feel.pulse=0;Draw();},mint,dark);
 }
 void Direction(string words){
  Hush();int q=section;
  if(!Regex.IsMatch(words,@"(?i)\bcurrent\b")){
   if(Regex.IsMatch(words,@"(?i)\b(hook|chorus)\b"))q=1;
   else for(int i=0;i<5;i++)if(Regex.IsMatch(words,@"(?i)\b"+Song.Sections[i]+@"\b"))q=i;
  }
  Song preview=song.Copy();bool derive=q!=section&&!preview.parts[q].lanes[0].Any()&&Part.lanes[0].Any()&&Regex.IsMatch(words,@"(?i)\b(anthemic|intimate|groovy|huge lift|big lift|anthem)\b");
  if(derive)preview.parts[q].lanes[0]=Part.lanes[0].Select(n=>n.Copy()).ToList();
  string diff=Vault.Plan(preview,q,words);
  if(derive)diff="Copy your "+Song.Sections[section]+" melody here. "+diff;
  var d=Dialog("Review   /   "+Song.Sections[q],475);
  if(diff==""){
   T(d,"I need a sound trait. Try a phrase below. Names alone never select a voice or a recording.",31,76,592,71,17,dim);
   string[] examples={"Intimate, warm guitar, 82 bpm","Give the hook a huge lift","Add strings and an arpeggio","Make room for my voice","Natural timing, keep vibrato"};
   for(int i=0;i<5;i++){string x=examples[i];Btn(d,x,30,155+58*i,594,48,()=>Direction(x),sub,mint);}
   return;
  }
  var lines=new TextBlock{Text=diff,TextWrapping=TextWrapping.Wrap,FontSize=17,FontWeight=FontWeights.SemiBold,Foreground=B(ink)};
  At(d,new ScrollViewer{Content=lines,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly},30,83,592,199);
  T(d,"Original audio stays untouched. Apply to hear this version. You can undo it from the stage.",31,293,590,72,16,dim);
  Btn(d,"Cancel",31,389,187,54,ClosePanel);
  Btn(d,"Apply and hear",231,389,389,54,()=>{ApplyPlan(preview,q);},mint,dark);
 }
 void ApplyPlan(Song preview,int q){Mark();lastVibe=undo.Peek();vibeSection=section;section=q;song=preview;Draw();if(!testing)Listen(false);}
 void UndoVibe(){
  if(lastVibe==null||undo.Count==0||undo.Peek()!=lastVibe){notice.Text="Use Undo for more recent edits first.";return;}
  section=vibeSection;History(false);lastVibe=null;
 }
 void Repair(){
  Hush();var d=Dialog("Repair   /   "+Song.Sections[section],661);var f=Part.feel;
  T(d,"Left keeps your phrasing. Right moves closer to a grid or a steady pitch. Original take stays untouched.",31,74,592,68,17,dim);
  Dial(d,31,155,275,"Timing",f.timing,0,100,v=>f.timing=v);
  Dial(d,349,155,275,"Pitch lock",f.pitch,0,100,v=>f.pitch=v);
  Dial(d,31,234,275,"Octave",f.octave,-2,2,v=>f.octave=v);
  Dial(d,349,234,275,"Energy",f.energy,-60,60,v=>f.energy=v);
  Dial(d,31,313,275,"Room noise",f.noise,0,100,v=>f.noise=v);
  Dial(d,349,313,275,"De-ess",f.air,0,100,v=>f.air=v);
  Btn(d,"Retry hum",31,518,180,42,()=>RetryHum(0),sub,mint);
  T(d,"Read the original again with different settings.",224,526,402,40,15,dim);
  Dial(d,31,392,275,"Space",f.space,-100,100,v=>f.space=v);
  Btn(d,"Layer   /   "+Vault.Layers[f.harmony],349,393,275,49,()=>{Mark();f.harmony=(f.harmony+1)%4;Repair();},sub,lilac);
  T(d,"Timing, pitch, octave and layers change the instrument melody. Room noise and de-ess affect Audio A and B. Replay to compare.",31,459,590,59,15,dim);
  Btn(d,"Original",31,573,134,51,TakePlayback);
  Btn(d,"Section",175,573,135,51,()=>Listen(false),mint,dark);
  Btn(d,"Stop",320,573,120,51,Hush);
  Btn(d,"Done",450,573,173,51,Draw);
 }
}
