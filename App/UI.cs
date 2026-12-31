using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using System.Collections.Generic;
using System.Windows.Markup;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Diagnostics;
using Microsoft.Win32;

partial class Studio : Window {
 const string bg="#101218",side="#161920",card="#1C2029",edge="#303641",ink="#F4F5F7",dim="#A5AEBF",mint="#83E2C3",peach="#FFB98D",lilac="#B8A8FF",dark="#101B1D",sub="#252A35",red="#FF938D";
 Canvas root; DispatcherTimer pulse;
 static Dictionary<string,Brush> palette=new Dictionary<string,Brush>();
 static Brush B(string c){if(!palette.ContainsKey(c)){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(c);b.Freeze();palette[c]=b;}return palette[c];}
 static T At<T>(Canvas c,T elem,double x,double y,double w,double h) where T:FrameworkElement{
  Canvas.SetLeft(elem,x);Canvas.SetTop(elem,y);elem.Width=w;elem.Height=h;c.Children.Add(elem);return elem;}
 static Border Box(Canvas c,double x,double y,double w,double h,string color=card,double r=16,string border=null){
  return At(c,new Border{Background=B(color),CornerRadius=new CornerRadius(r),BorderBrush=border==null?null:B(border),BorderThickness=new Thickness(border==null?0:1)},x,y,w,h);}
 static TextBlock T(Canvas c,string str,double x,double y,double w,double h,double sz=15,string color=ink,bool bold=false,bool center=false){
  return At(c,new TextBlock{Text=str,FontSize=sz,Foreground=B(color),FontWeight=bold?FontWeights.SemiBold:FontWeights.Normal,TextWrapping=TextWrapping.Wrap,TextTrimming=TextTrimming.CharacterEllipsis,TextAlignment=center?TextAlignment.Center:TextAlignment.Left,IsHitTestVisible=false},x,y,w,h);}
 static void Line(Canvas c,double x,double y,double xx,double yy,string col,double width=1){
  c.Children.Add(new Line{X1=x,Y1=y,X2=xx,Y2=yy,Stroke=B(col),StrokeThickness=width,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,IsHitTestVisible=false});}
 static ControlTemplate template=(ControlTemplate)XamlReader.Parse(@"<ControlTemplate xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' TargetType='Button'><Border Name='b' Background='{TemplateBinding Background}' CornerRadius='{TemplateBinding Tag}' BorderBrush='{TemplateBinding BorderBrush}' BorderThickness='1'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border><ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='true'><Setter TargetName='b' Property='BorderBrush' Value='#99D9E1EE'/></Trigger><Trigger Property='IsPressed' Value='true'><Setter TargetName='b' Property='Opacity' Value='0.69'/></Trigger></ControlTemplate.Triggers></ControlTemplate>");
 static Button Btn(Canvas c,string s,double x,double y,double w,double h,Action f,string fill=sub,string color=ink,double size=15,double rad=10){
  var b=At(c,new Button{Content=s,Template=template,Tag=new CornerRadius(rad),Cursor=Cursors.Hand,Background=B(fill),Foreground=B(color),BorderBrush=Brushes.Transparent,FontWeight=FontWeights.SemiBold,FontSize=size},x,y,w,h);
  b.Click+=delegate{f();};return b;}
 static void Glyph(Canvas c,string g,double x,double y,string col=dim){
  var t=T(c,g,x,y,26,27,19,col,false,true);t.FontFamily=new FontFamily("Segoe MDL2 Assets");}
 static void Wave(Canvas c,int x,int y,int w,int h,string col){
  for(int i=0;i<w/5;i++){double u=(double)i*5/w;double a=h*Math.Pow(Math.Sin(Math.PI*u),1.6)*(.18+.82*Math.Pow(Math.Sin(11*u+.3),2))*(.42+.58*Math.Abs(Math.Sin(137*u)));
   Line(c,x+i*5,y-a,x+i*5,y+a,col,2.4);}}
 static void Logo(Canvas c,int x,int y){
  int[] lens={6,13,9,17,7};for(int i=0;i<5;i++)Line(c,x+i*6,y-lens[i],x+i*6,y+lens[i],mint,3.7);}
 string[] tabs={"Piano","Guitar","Voice","Ableton Live","Beat lab","Practice log","Song studio","Start here"};
 string[] icons={"\uE95B","\uE8D6","\uE720","\uE9D9","\uE80A","\uE9D2"};
 string[] titles={"Piano studio","Guitar studio","Voice studio","Ableton Live 12 Suite","Beat lab","Practice log","Song studio","Learn from zero"};
 TextBlock daily,notice,topStatus;
 Border bar;
 void Draw(){
  root.Children.Clear();overlay=null;pin=null;meter=null;feedback=null;tempoLabel=null;daily=null;detect=null;keyMap.Clear();dots.Clear();beatCursor=null;
  Box(root,0,0,208,780,side,0);Logo(root,31,47);T(root,"Svara",74,25,126,48,29,ink,true);
  T(root,"3.2",155,39,47,23,13,mint,true);T(root,"C R E A T E",28,94,150,26,11,dim,true);
  int yi=0;
  foreach(int i in new[]{6,4,7,0,1,2,3,5}){
   int idx=i,y=120+yi*51+(yi>=2?42:0)+(yi>=7?10:0);yi++;
   if(i==7)T(root,"L E A R N",28,235,154,25,11,dim,true);
   Btn(root,"",14,y,180,47,()=>Navigate(idx),page==i?"#233934":side);
   string col=page==i?mint:dim;Glyph(root,i==6?"\uE7F6":i==7?"\uE82D":icons[i],27,y+14,col);T(root,tabs[i],67,y+12,124,28,16,col,true);
  }
  Box(root,17,596,174,93,card,14);T(root,"Today's practice",32,609,150,23,14,dim,true);
  daily=T(root,"",32,633,150,26,17,ink,true);Box(root,32,669,143,5,edge,2);bar=Box(root,32,669,0,5,mint,2);Daily();
  audioButton=Btn(root,"",17,702,174,56,AudioSettings,sub,mint,15);SoundLabel();
  T(root,titles[page],244,29,488,48,29,ink,true);
  if(page<3){
   topStatus=T(root,Source(),711,43,232,29,14,a.Mic||a.Midi?mint:dim,true);topStatus.TextAlignment=TextAlignment.Right;topStatus.TextWrapping=TextWrapping.NoWrap;
   Btn(root,a.Mic||a.Midi?"Stop input":"Connect input",965,26,178,49,()=>{if(a.Mic||a.Midi){Disconnect();Draw();}else Inputs();},a.Mic||a.Midi?"#4D3034":mint,a.Mic||a.Midi?red:dark,16);
  }
  Line(root,245,94,1142,94,edge);
  notice=T(root,"",245,749,895,28,14,peach,true);
  if(page<3)Practice();else if(page==3)Production();else if(page==4)Beats();else if(page==5)Journal();else if(page==6)Composer();else School();
 }
 void Daily(){if(daily==null)return;int sec=Get("time"+Today());daily.Text=sec/60+":"+ (sec%60).ToString("00")+"  /  10 min";bar.Width=Math.Min(143,143*sec/600.0);}
 string Source(){return (a.Mic?"Mic   •   ":a.Midi?"MIDI   •   ":"")+device;}
 Canvas overlay;
 Canvas Dialog(string label,int height=612){
  ClosePanel();overlay=At(root,new Canvas{Background=B("#B8080B10")},0,0,1180,780);
  var d=At(overlay,new Canvas(),263,(780-height)/2,654,height);Box(d,0,0,654,height,card,22,edge);
  T(d,label,30,22,550,43,24,ink,true);Btn(d,"×",580,18,48,42,ClosePanel,sub,ink,22);return d;}
 void ClosePanel(){if(overlay!=null)root.Children.Remove(overlay);overlay=null;}
 void Inputs(){
  var d=Dialog("Connect an instrument",646);
  T(d,"Plug in your keyboard or mic first. The list refreshes each time you open this panel.",30,73,590,56,16,dim);
  var list=new StackPanel();var scroll=At(d,new ScrollViewer{Content=list,VerticalScrollBarVisibility=ScrollBarVisibility.Auto,PanningMode=PanningMode.VerticalOnly},28,133,596,221);
  for(int i=0;i<2;i++){
   bool midi=i==0;var arr=Audio.Devices(midi).ToList();
   list.Children.Add(new TextBlock{Text=(midi?"MIDI KEYBOARDS":"MICROPHONES")+(arr.Count==0?"    /    None detected":""),Foreground=B(dim),FontSize=13,Margin=new Thickness(3,8,0,7)});
   for(int j=0;j<arr.Count;j++){
    int id=j;string s=arr[j];Canvas row=new Canvas{Height=55};list.Children.Add(row);
    Btn(row,"",0,0,564,49,()=>Connect(midi,id,s),sub);T(row,s,18,12,456,25,16,ink,true);T(row,"Start   →",467,13,95,25,15,mint,true);
   }
  }
  Line(d,30,366,622,366,edge);
  T(d,"MiniLab 3",30,386,126,26,16,lilac,true);T(d,"Choose MiniLab 3 MIDI. If Live owns the port, close Live first. MIDI can read several held keys.",156,386,467,58,15);
  T(d,"Microphone",30,454,126,26,16,peach,true);T(d,"Use headphones. Play one clear note at a time, with a gap between notes. Audio stays in memory on this Surface.",156,454,464,63,15);
  T(d,"Mic sensitivity",30,529,156,32,15,dim,true);
  for(int j=0;j<3;j++){int ix=j;Btn(d,new[]{"Low","Normal","High"}[j],186+j*114,521,104,41,()=>{Set("sense",ix+1);Inputs();},Sense()==j?mint:sub,Sense()==j?dark:ink);}
  Btn(d,"Windows mic privacy",30,583,221,40,()=>Launch("ms-settings:privacy-microphone"),sub,ink,14);
  T(d,"Touch keys work without connecting a device.",266,591,367,45,14,dim);
 }
 void Menu(){
  int count=page==3?Lesson.Live.Length:Lesson.All[page].Length;
  var d=Dialog(page==3?"Live lessons":tabs[page]+" exercises",116+count*54);
  for(int i=0;i<count;i++){
   int k=i,y=81+i*54;bool cur=i==Index;
   string title=page==3?Lesson.Live[i][0]:Lesson.All[page][i].title;
   Btn(d,"",24,y,606,48,()=>{Set("lesson"+page,k);Reset();Draw();},cur?"#284039":sub);
   T(d,(i+1).ToString("00"),42,y+13,47,27,15,cur?mint:dim,true);T(d,title,91,y+11,370,29,17,ink,true);
   T(d,Get("done"+page+"."+i)>0?"✓   Done":cur?"Current":"Open   →",504,y+13,110,29,14,cur?mint:dim,true);
  }
 }
 TextBlock detect,details,feedback,tempoLabel;
 Border meter,pin;
 Line[] history;
 void Trace(double cents){
  if(history==null)return;
  for(int i=0;i<history.Length-1;i++){
   history[i].Y1=history[i+1].Y1;history[i].Y2=history[i+1].Y2;history[i].Stroke=history[i+1].Stroke;
  }
  var tail=history[history.Length-1];bool gap=double.IsNaN(cents);double y=gap?270:270-.64*cents;
  tail.Y1=y-3;tail.Y2=y+3;tail.Stroke=B(gap?edge:Math.Abs(cents)<=10?mint:peach);
 }
 List<Border> dots=new List<Border>();
 Dictionary<int,Button> keyMap=new Dictionary<int,Button>();
 void Practice(){
  var L=Current;
  T(root,(own!=null?"SONG PRACTICE":"EXERCISE  "+(Index+1).ToString("00"))+"     /     "+L.goal,245,112,650,26,14,mint,true);
  T(root,L.title,244,138,630,49,31,ink,true);
  if(own!=null)Btn(root,"Back to song",979,125,164,48,()=>Navigate(6));else Btn(root,"Exercises   ⌄",979,125,164,48,Menu);
  Box(root,244,201,899,154,card,19,edge);Line(root,668,222,668,334,edge);
  history=null;
  if(a.Mic){
   history=new Line[49];Line(root,447,270,643,270,"#35564F",1);
   for(int i=0;i<history.Length;i++){Line(root,447+i*4,268,447+i*4,272,edge,2.3);history[i]=(Line)root.Children[root.Children.Count-1];}
   T(root,"PITCH   /   LAST SECOND",447,211,193,21,11,dim,true,true);
  }else Wave(root,438,279,207,51,"#35564F");
  T(root,Free?"OPEN SESSION":ChordMode?"PLAY TOGETHER":L.Chords?"PLAY IN ORDER":page==2?"SING":"PLAY NEXT",267,220,231,23,12,dim,true);
  T(root,Free?"Free play":page==2?Pitch.Name(Target[0]):L.labels[step],264,236,277,74,Free?39:48,mint,true);
  T(root,Guide(),268,309,387,35,15,ink,true);
  T(root,a.Mic?"MIC  •  ON":"INPUT",694,220,75,23,12,a.Mic?mint:dim,true);
  detect=T(root,heard,692,239,404,52,30,ink,true);
  details=T(root,info,695,289,422,28,14,dim);
  Box(root,695,327,411,4,edge,2);Box(root,860,327,81,4,"#46796A",2);
  Line(root,900,321,900,337,mint,1.4);pin=Box(root,896,324,9,10,peach,4);pin.Visibility=Visibility.Hidden;
  meter=Box(root,779,226,0,4,mint,2);
  if(!Free){
   double w=899.0/L.seq.Length;
   for(int i=0;i<L.seq.Length;i++){int q=i;var b=Btn(root,page==2?Pitch.Name(L.seq[i][0]+shift):L.labels[i],244+i*w,371,w-7,43,()=>{step=q;segment=q;partialNotes.Clear();pass=miss=0;finished=false;message="";chordDue=0;Draw();},i<step&&i>=segment?"#254238":i==step?mint:sub,i<step&&i>=segment?mint:i==step?dark:dim,16);b.ToolTip="Start here and practise to the end";}
  }else T(root,"Explore without a target. For chords, connect MIDI. The pitch meter follows one note at a time.",246,380,887,38,16,dim);
  if(page==1)Fretboard();else Keyboard();
  Box(root,244,594,899,69,"#20242E",14);
  T(root,"LIAM",263,618,65,29,14,lilac,true);
  feedback=T(root,message==""?L.tip:message,330,605,794,53,16,ink);
  Btn(root,"↺  Reset",244,682,108,47,()=>{Reset();Draw();});
  Btn(root,"▷  Hear",362,682,104,47,Reference);
  if(own!=null)Btn(root,(phrase+1)*8<studyNotes.Length?"Next round":"Back to song",476,682,161,47,NextStudy);else if(page==2){
   Btn(root,"- 8ve",476,682,77,47,()=>Shift(-12));
   Btn(root,"+ 8ve",560,682,77,47,()=>Shift(12));
  }else Btn(root,Free?"First exercise":"Next exercise  →",476,682,161,47,Next);
  Tempo(672,682);
  if(finished)Summary();
 }
 void Tempo(int x,int y){
  Btn(root,"−",x,y,44,47,()=>Bpm(-2),sub,ink,20);
  tempoLabel=T(root,bpm+" bpm",x+43,y+11,95,28,16,ink,true,true);
  Btn(root,"+",x+138,y,44,47,()=>Bpm(2),sub,ink,20);
  Btn(root,click?"Stop click":"Metronome",x+194,y,148,47,()=>{click=!click;Draw();},click?mint:sub,click?dark:ink);
  for(int j=0;j<4;j++)dots.Add(Box(root,x+363+j*28,y+18,12,12,edge,6));
 }
 void Keyboard(){
  int start=page==2?(Target[0]<48?36:Target[0]>72?60:48):48;
  if(page==2&&own!=null)start=Target[0]<48?36:48;else if(page==2)start=shift==-12?36:shift==12?60:48;
  double w=899.0/15;int index=0;
  for(int layer=0;layer<2;layer++){
   index=0;
   for(int n=start;n<=start+24;n++){
    bool black=Pitch.Names[n%12].Length>1;int key=n;
    if(black==(layer==1)){
     double x=244+index*w-(black?19:0),kw=black?38:w-3,h=black?88:147;
     var btn=Btn(root,"",x,431,kw,h,()=>Tap(key),black?bg:"#E6E9F0",dark,14,6);keyMap.Add(n,btn);
     if(!black || Target.Contains(n))T(root,Pitch.Name(n),x,431+h-31,kw,25,black?12:14,black&&!Target.Contains(n)?ink:dark,true,true);
    }
    if(!black)index++;
   }
  }PaintKeys();
 }
 void PaintKeys(){
  foreach(var pair in keyMap){
   int n=pair.Key;bool black=Pitch.Names[n%12].Length>1;
   pair.Value.Background=B(held.Contains(n)||partialNotes.Contains(n)||micKey==n?peach:!Free&&Target.Contains(n)?mint:black?bg:"#E6E9F0");
  }
 }
 static int[] tuning={64,59,55,50,45,40};
 void Fretboard(){
  Box(root,244,425,899,162,card,14);int s=Free?0:Current.strings[step];
  for(int f=0;f<8;f++){
   T(root,f==0?"OPEN":f.ToString(),306+f*103,428,102,19,11,dim,true,true);
   if(f>0)Line(root,306+f*103,449,306+f*103,578,f==1?dim:edge,f==1?3:1.5);
  }
  for(int i=0;i<6;i++){
   int y=457+i*22;T(root,(i+1)+"   "+Pitch.Name(tuning[i]),256,y-10,60,21,13,s==i+1?mint:dim,true);
   Line(root,318,y,1124,y,"#626D81",1+i*.37);
   for(int f=0;f<8;f++){int key=tuning[i]+f;bool target=s==i+1&&key==Target[0];
    Btn(root,target?Pitch.Name(key):"",309+f*103,y-10,96,21,()=>Tap(key),target?mint:"#01000000",dark,13,9).ToolTip="String "+(i+1)+", fret "+f+"  •  "+Pitch.Name(key);
   }
  }
 }
 void Summary(){
  var d=Dialog("Exercise complete",350);
  T(d,Current.title,30,83,595,52,27,mint,true);
  T(d,(segment>0?"From step "+(segment+1)+"   •   ":"")+pass+" correct   /   "+miss+" retries   /   "+(a.Midi?"MIDI":a.Mic?"Mic + touch":"Touch keys"),31,142,591,38,17);
  T(d,miss>0?"Repeat the tricky part slowly. Tap a note in the exercise row to start from there.":"Try again at a steady pulse. Count four clicks before you begin, then play one note per beat.",31,189,586,70,17,dim);
  Btn(d,"Repeat",31,273,277,49,()=>{Reset();Draw();});if(own!=null)Btn(d,(phrase+1)*8<studyNotes.Length?"Next round":"Back to song",320,273,301,49,NextStudy,mint,dark);else Btn(d,"Next exercise   →",320,273,301,49,Next,mint,dark);
 }
}
