using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Threading.Tasks;
using System.Globalization;
partial class Studio {
 int copySource=-1,copyTrack=-1;
 bool copyMode;
 void SessionGrid(Canvas d){
  T(d,"TRACKS   /   "+song.tempo+" BPM",30,104,205,29,14,dim,true);
  for(int i=0;i<8;i++){
   int q=i,x=200+i*111;
   Btn(d,Song.Sections[q],x,96,105,39,()=>{Hush();section=q;Desk(4);if(!testing)Listen(false);},section==q?mint:sub,section==q?dark:ink,15);
  }
  for(int row=0;row<12;row++){
   int lane=row,y=142+row*37;
   Btn(d,Song.Tracks[lane],30,y,115,33,()=>{deskLane=lane;Desk(1);},sub,colors3[lane],14);
   Btn(d,song.Enabled(lane)?"On":"Off",148,y,48,33,()=>{Mark();song.Toggle(lane);Desk(4);},sub,song.Enabled(lane)?mint:red,13);
   for(int col=0;col<8;col++){
    int q=col,x=200+q*111;var scene=song.parts[q];bool has=song.Content(q,lane);
    bool selected=copyMode&&q==copySource&&lane==copyTrack;
    string fill=selected?lilac:has?(song.Enabled(lane)?"#243E44":"#302D38"):q==section?"#232D37":"#181D25";
    Btn(d,"",x,y,105,33,()=>GridAction(q,lane),fill,ink,14,5);
    if(!has){T(d,"+",x,y+5,105,25,14,q==section?mint:dim,false,true);continue;}
    string color=selected?dark:song.Enabled(lane)?colors3[lane]:dim;
    if(Song.IsAudio(lane)){
     var c=scene.clips[lane-4];int count=c.pcm.Length/2;
     for(int j=0;j<30;j++){
      int peak=0;for(int k=count*j/30;k<count*(j+1)/30;k+=Math.Max(1,count/1500))peak=Math.Max(peak,Math.Abs(c.Sample(k)));
      double h=Math.Max(.8,peak/2700.0);
      var line=new System.Windows.Shapes.Line{X1=x+8+3*j,X2=x+8+3*j,Y1=y+16-h,Y2=y+16+h,Stroke=B(color),StrokeThickness=1.6,IsHitTestVisible=false};d.Children.Add(line);
     }
    }else{
     var notes=scene.Row(lane);int lo=notes.Min(a=>a.key),span=Math.Max(3,notes.Max(a=>a.key)-lo);
     foreach(var n in notes.Take(80))Box(d,x+6+1.43*n.at,y+23-16.0*(n.key-lo)/span,Math.Max(2,1.43*n.len-1),2.5,color,1).IsHitTestVisible=false;
    }
   }
  }
  Btn(d,copyMode?"Cancel copy":"Copy part",30,598,135,45,()=>{copyMode=!copyMode;copySource=-1;copyTrack=-1;Desk(4);},copyMode?lilac:sub,copyMode?dark:lilac,15);
  Btn(d,"Append "+Song.Sections[section],175,598,182,45,()=>{if(song.Order.Length>=20){deskInfo.Text="Timeline full. Remove a block first.";return;}Mark();song.custom=song.Order.Concat(new[]{section}).ToArray();slot=song.custom.Length-1;Desk(3);},sub,mint,15);
  Btn(d,"Loop "+(loopMode?"on":"off"),367,598,116,45,()=>{loopMode=!loopMode;a.Loop=loopMode;Desk(4);},sub,loopMode?mint:ink,15);
  T(d,copyMode?(copySource<0?"Tap a filled part to copy.":"Choose a destination of the same type. Drums stay on Drums."):"Tap a section name to listen. Tap a cell to edit. Track names open devices.",504,598,580,59,16,dim);
 }
 static bool Compatible(int lane,int dest){return (lane==3)==(dest==3)&&Song.IsAudio(lane)==Song.IsAudio(dest);}
 void GridAction(int q,int lane){
  Hush();
  if(!copyMode){
   section=q;deskLane=lane;Draw();
   if(Song.IsAudio(lane))Desk(2);else EditLane(lane);return;
  }
  if(copySource<0){
   if(!song.Content(q,lane)){deskInfo.Text="Pick a filled cell first.";return;}
   copyTrack=lane;copySource=q;Desk(4);return;
  }
  if(!Compatible(copyTrack,lane)){deskInfo.Text="Choose a matching track type.";return;}
  if(copySource==q&&copyTrack==lane){copySource=-1;copyTrack=-1;Desk(4);return;}
  if(song.Content(q,lane)&&!testing&&MessageBox.Show(this,"Replace "+Song.Tracks[lane]+" in "+Song.Sections[q]+" with the copied part? Undo restores the previous part.","Copy part",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
  Mark();var target=song.parts[q];var source=song.parts[copySource];
  if(Song.IsAudio(lane))target.clips[lane-4]=source.clips[copyTrack-4].Copy();
  else target.lanes[Song.NoteIndex(lane)]=source.Row(copyTrack).Select(n=>n.Copy()).ToList();
  section=q;copyMode=false;copySource=copyTrack=-1;Desk(4);deskInfo.Text="Independent copy. Destination effects kept.";
 }
 void MasterPanel(Canvas d){
  T(d,"MASTER   /   ALL SECTIONS",31,104,392,28,14,mint,true);
  Btn(d,song.mono?"Mono mix":"Stereo mix",825,97,128,42,()=>{Mark();song.mono=!song.mono;Desk(5);},sub,song.mono?peach:mint,15);
  Btn(d,"24-bit WAV",964,97,126,42,()=>Bounce(true,false,false,true),mint,dark,15);
  T(d,"Mono also affects exported audio.",459,107,353,31,15,dim);
  Dial(d,31,154,228,"Master level",song.master,0,120,n=>song.master=n);
  Dial(d,308,154,225,"Bus compression",song.glue,0,100,n=>song.glue=n);
  Dial(d,584,154,220,"Stereo width",song.width,0,160,n=>song.width=n);
  Dial(d,858,154,229,"Room return",song.returnLevel,0,100,n=>song.returnLevel=n);
  Line(d,30,227,1090,227,edge);
  T(d,"ROUTING",31,248,177,26,14,lilac,true);
  T(d,"Track",31,290,80,26,16,dim,true);
  var tracks=At(d,new ComboBox{ItemsSource=Song.Tracks,SelectedIndex=deskLane,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},122,280,200,44);
  tracks.SelectionChanged+=delegate{if(tracks.SelectedIndex>=0){deskLane=tracks.SelectedIndex;Desk(5);}};
  T(d,"Trigger",31,352,90,27,16,dim,true);
  var key=At(d,new ComboBox{ItemsSource=Song.Tracks.Concat(new[]{"Song vocal"}).ToArray(),SelectedIndex=song.keySource,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},122,343,200,44);
  key.SelectionChanged+=delegate{if(key.SelectedIndex>=0){Mark();song.keySource=key.SelectedIndex;Desk(5);}};
  int lane=deskLane;
  Dial(d,355,276,239,"Send to room",song.send[lane],0,100,n=>song.send[lane]=n);
  if(lane!=song.keySource)Dial(d,355,340,239,"Duck this track",song.duck[lane],0,100,n=>song.duck[lane]=n);
  else T(d,"Pick a different trigger to duck this track.",354,345,257,68,15,peach);
  T(d,"Send blends in a shared stereo room. Duck lowers this track while the trigger plays. Try Chords at 45. The Song vocal trigger works during full-song renders.",642,273,439,134,17,ink);
  Box(d,30,424,1059,212,bg,15);
  T(d,"MIX CHECK   /   BEFORE MONITOR VOLUME",50,442,557,24,14,mint,true);
  var stats=T(d,"Check the rendered mix for peaks, average level and stereo balance. Run again after changes.",50,481,682,98,18,ink);
  var fill=Box(d,51,595,1,8,mint,4);Box(d,51,595,650,8,"#1FFFFFFF",4);
  Btn(d,"Check section",788,461,267,54,()=>CheckMix(false,stats,fill),sub,mint);
  Btn(d,"Check song",788,532,267,54,()=>CheckMix(true,stats,fill),sub,lilac);
 }
 static double[] MeasureMix(byte[] wav){
  double peak=0,ll=0,rr=0,lr=0;
  for(int i=44;i+3<wav.Length;i+=4){
   double l=(short)(wav[i]|wav[i+1]<<8)/32768.0,r=(short)(wav[i+2]|wav[i+3]<<8)/32768.0;
   ll+=l*l;rr+=r*r;lr+=l*r;peak=Math.Max(peak,Math.Max(Math.Abs(l),Math.Abs(r)));
  }
  return new[]{peak,Math.Sqrt((ll+rr)/Math.Max(1,(wav.Length-44)/2)),ll*rr>0?lr/Math.Sqrt(ll*rr):0};
 }
 async void CheckMix(bool full,TextBlock stats,Border fill){
  Hush();var snapshot=song.Copy();var seq=Order(full);long job=generation;
  stats.Text="Rendering "+(full?"the timeline":"this section")+" for measurement...";
  try{
   var m=await Task.Run(()=>MeasureMix(full?Render.SongMix(snapshot,seq):Render.AudioMix(snapshot,seq)));
   if(job!=generation){stats.Text="Settings changed. Run the check again.";return;}
   fill.Width=Math.Max(1,650*m[0]);
   stats.Text=m[0]==0?"Silent selection. Check the arrangement, mute switches and master level.":string.Format("Peak  {0:F1} dBFS      RMS  {1:F1} dBFS      Correlation  {2:F2}\n{3}",20*Math.Log10(m[0]),20*Math.Log10(m[1]),m[2],m[2]<0?"Check in mono for cancellation.":m[2]>.995?"Left and right are very similar.":"Compare in mono before exporting.");
  }catch(Exception e){stats.Text=e.Message;}
 }
}
