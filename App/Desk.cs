using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

partial class Studio {
 int deskLane,slot;
 string[] colors3={mint,lilac,peach,"#98BFFD","#E3A5D0","#E3D98F","#8CDAE0","#FEBC8E","#A5D994","#DFB2E4","#8ABFFC","#FACA99"};
 void Desk(int tab){
  if(tab!=4){copyMode=false;copyTrack=copySource=-1;}
  ClosePanel();overlay=At(root,new Canvas{Background=B("#F2080A0D")},0,0,1180,780);
  var d=At(overlay,new Canvas(),31,22,1118,736);Box(d,0,0,1118,736,card,21,edge);
  string[] names={"Mixer","Devices","Audio clips","Timeline","Session","Master"};
  for(int j=0;j<6;j++){int k=j;Btn(d,names[j],26+j*113,22,106,45,()=>Desk(k),k==tab?mint:sub,k==tab?dark:ink,15);}
  Btn(d,"Undo",708,22,105,45,()=>{History(false);Desk(tab);});
  Btn(d,"Redo",822,22,105,45,()=>{History(true);Desk(tab);});
  Btn(d,"Done",937,22,154,45,Draw,lilac,dark);
  Line(d,27,84,1090,84,edge);
  T(d,Song.Sections[section]+"    /    "+song.KeyName+"    /    "+song.tempo+" bpm",31,661,415,31,17,ink,true);
  deskInfo=T(d,"",31,695,436,29,15,mint,true);
  Btn(d,"Hear section",475,667,164,46,()=>Listen(false),sub,mint);
  Btn(d,"Hear song",649,667,150,46,()=>Listen(true),sub,mint);
  Btn(d,"Stop",809,667,104,46,Hush,sub,red);
  Btn(d,"Record",924,667,166,46,RecordPanel,"#472D37",red);
  if(tab==0)Board(d);else if(tab==1)Devices(d);else if(tab==2)Clips(d);else if(tab==3)Timeline(d);else if(tab==4)SessionGrid(d);else MasterPanel(d);
 }
 Slider Dial(Canvas d,int x,int y,int w,string label,int value,int min,int max,Action<int> write){
  T(d,label,x,y,w-46,24,14,dim,true);
  var val=T(d,value.ToString(),x+w-47,y,47,24,14,mint,true);val.TextAlignment=TextAlignment.Right;
  var s=At(d,new Slider{Minimum=min,Maximum=max,Value=value,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true},x,y+26,w,29);
  bool marked=false;
  s.ValueChanged+=delegate{if(!marked){Mark();marked=true;}else {InvalidatePreview();Hush();}write((int)s.Value);val.Text=((int)s.Value).ToString();};
  s.LostMouseCapture+=delegate{marked=false;};return s;
 }
 int mixPage;
 void Board(Canvas d){
  Btn(d,"Tracks 1 - 6",30,95,143,41,()=>{mixPage=0;Desk(0);},mixPage==0?mint:sub,mixPage==0?dark:ink);
  Btn(d,"Tracks 7 - 12",183,95,153,41,()=>{mixPage=1;Desk(0);},mixPage==1?mint:sub,mixPage==1?dark:ink);
  T(d,"Mix across the song. Solo plays this section. Replay after each edit.",360,105,729,35,16,dim);
  for(int i=0;i<6;i++){
   int k=i+6*mixPage,y=151+i*69;int ix=Song.NoteIndex(k);bool on=song.Enabled(k);
   T(d,Song.Tracks[k],31,y+10,109,32,17,colors3[k],true);
   Btn(d,!Song.IsAudio(k)?Song.Sounds[song.patch[ix]]:"Open clip",143,y,152,46,()=>{deskLane=k;Desk(!Song.IsAudio(k)?1:2);});
   Dial(d,326,y,190,"Level",song.Level(k),0,100,n=>{if(!Song.IsAudio(k))song.volume[ix]=n;else song.audioLevel[k-4]=n;});
   Dial(d,547,y,182,"Pan",song.Pan(k),-100,100,n=>{if(!Song.IsAudio(k))song.pan[ix]=n;else song.audioPan[k-4]=n;});
   Btn(d,on?"On":"Off",764,y,83,46,()=>{Mark();song.Toggle(k);Desk(0);},sub,on?mint:red);
   Btn(d,"Solo",857,y,96,46,()=>Listen(false,k),sub,song.Content(section,k)?ink:dim);
   Btn(d,"FX",963,y,128,46,()=>{deskLane=k;Desk(1);},sub,lilac);
  }
  Line(d,31,570,1089,570,edge);
  Dial(d,31,588,290,"Master level",song.master,0,120,n=>song.master=n);
  Dial(d,390,588,310,"Swing on note tracks",song.swing,0,50,n=>song.swing=n);
  Dial(d,776,588,309,"Stereo echo",song.space,0,100,n=>song.space=n);
 }
 void Devices(Canvas d){
  for(int i=0;i<12;i++){int k=i;Btn(d,Song.Tracks[i],30+i*89,103,83,42,()=>{deskLane=k;Desk(1);},i==deskLane?colors3[i]:sub,i==deskLane?dark:ink,14);}
  int lane=deskLane;Strip strip=song.rack[lane];
  if(lane<3||lane>=8){
   int[] choices=Enumerable.Range(0,Song.Sounds.Length).Where(n=>n!=7).ToArray();
   var list=At(d,new ComboBox{ItemsSource=choices.Select(n=>Song.Sounds[n]).ToArray(),SelectedIndex=Array.IndexOf(choices,song.patch[Song.NoteIndex(lane)]),FontSize=17,VerticalContentAlignment=VerticalAlignment.Center},29,165,242,43);
   list.SelectionChanged+=delegate{if(list.SelectedIndex<0)return;Mark();song.patch[Song.NoteIndex(lane)]=choices[list.SelectedIndex];};
  }else if(lane==3)Btn(d,song.electronic?"Electronic kit":"Studio kit",29,165,242,43,()=>{Mark();song.electronic=!song.electronic;Desk(1);},sub,mint);
  else T(d,"Recorded audio",32,176,223,37,18,ink,true);
  Btn(d,strip.bypass?"FX bypassed":"FX active",295,165,190,43,()=>{Mark();strip.bypass=!strip.bypass;Desk(1);},sub,strip.bypass?peach:mint);
  Btn(d,"Hear solo",500,165,157,43,()=>Listen(false,lane));
  Btn(d,Vault.Glue[strip.glue],670,165,135,43,()=>{Mark();strip.glue=(strip.glue+1)%4;Desk(1);},sub,peach);
  Btn(d,Vault.Rooms[strip.room],813,165,134,43,()=>{Mark();strip.room=(strip.room+1)%4;Desk(1);},sub,mint);
  Btn(d,Vault.Drives[strip.drive],955,165,135,43,()=>{Mark();strip.drive=(strip.drive+1)%3;Desk(1);},sub,lilac);
  for(int j=0;j<8;j++){int k=j;Btn(d,Strip.Recipes[j],30+j*134,229,125,41,()=>{Mark();strip.fx=(int[])Strip.Values[k].Clone();strip.bypass=false;Desk(1);},sub,lilac,14);}
  for(int i=0;i<12;i++){
   int k=i;bool eq=k>=1&&k<=3;
   Dial(d,32+270*(k%4),297+74*(k/4),240,Strip.Names[k]+(eq?" (dB)":""),strip.fx[k],eq?-12:0,eq?12:100,n=>strip.fx[k]=n);
  }
  Line(d,31,514,1089,514,edge);
  T(d,"Volume automation   /   Set a percentage at each bar line. The level glides between them in every section.",32,530,1050,36,16,ink,true);
  for(int i=0;i<5;i++){int k=i;Dial(d,32+k*214,578,188,k==4?"End":"Bar "+(k+1),strip.curve[k],0,125,n=>strip.curve[k]=n);}
 }
 void Clips(Canvas d){
  if(!Song.IsAudio(deskLane))deskLane=4;
  int id=deskLane-4;var clip=Part.clips[id];bool loaded=clip.pcm.Length>0;
  for(int i=0;i<4;i++){int k=i;Btn(d,Song.Tracks[4+k].Substring(6),30+i*66,104,59,43,()=>{deskLane=4+k;Desk(2);},id==i?colors3[4+i]:sub,id==i?dark:ink);}
  Btn(d,"Import WAV",305,104,161,43,()=>ImportClip(id));
  Btn(d,"Use original take",477,104,189,43,()=>{if(Part.take.Length==0){MessageBox.Show("Record a melody with your mic first.");return;}Mark();Part.clips[id]=new Clip{name="Original take",pcm=Part.take};Desk(2);},sub,Part.take.Length>0?mint:dim);
  Btn(d,"Record mic",677,104,151,43,()=>{Hush();captureMode=id+2;CaptureOptions();},sub,red);
  Btn(d,"Solo",840,104,108,43,()=>Listen(false,id+4));
  Btn(d,"Clear",960,104,128,43,()=>{Mark();Part.clips[id]=new Clip();Desk(2);},sub,red);
  T(d,loaded?Song.Tracks[deskLane]+"   /   "+clip.name+"   /   "+(clip.pcm.Length/96000.0).ToString("F2")+" s":"Add a recording to "+Song.Sections[section]+" or import up to four bars of a WAV file.",33,170,1050,31,17,ink,true);
  var plot=At(d,new Canvas(),32,213,1054,156);Box(plot,0,0,1054,156,bg,12);
  for(int i=0;i<520;i++){
   int peak=0;int count=clip.pcm.Length/2;
   for(int j=i*count/520;j<(i+1)*count/520;j+=3)peak=Math.Max(peak,Math.Abs(clip.Sample(j)));
   double barH=Math.Max(.6,peak*71.0/32768);
   Line(plot,7+i*2,78-barH,7+i*2,78+barH,colors3[deskLane],1.6);
  }
  var before=Box(plot,0,0,clip.start*10.54,156,"#C5101218",0);
  var after=Box(plot,clip.end*10.54,0,(100-clip.end)*10.54,156,"#C5101218",0);
  var trimL=Dial(d,31,395,305,"Trim start (%)",clip.start,0,clip.end-1,n=>{clip.start=n;before.Width=n*10.54;});
  var trimR=Dial(d,385,395,310,"Trim end (%)",clip.end,clip.start+1,100,n=>{clip.end=n;after.Width=(100-n)*10.54;Canvas.SetLeft(after,n*10.54);});
  trimL.ValueChanged+=delegate{trimR.Minimum=clip.start+1;};trimR.ValueChanged+=delegate{trimL.Maximum=clip.end-1;};
  Dial(d,755,395,326,"Position (sixteenths)",clip.offset,-63,63,n=>clip.offset=n);
  Dial(d,31,469,305,"Fade in (ms)",clip.fadeIn,0,2000,n=>clip.fadeIn=n);
  Dial(d,385,469,310,"Fade out (ms)",clip.fadeOut,0,2000,n=>clip.fadeOut=n);
  Btn(d,"Reverse",754,472,153,44,()=>{Mark();clip.reverse=!clip.reverse;Desk(2);},clip.reverse?mint:sub,clip.reverse?dark:ink);
  Btn(d,"Normalize",920,472,161,44,()=>{Mark();clip.normalize=!clip.normalize;Desk(2);},clip.normalize?mint:sub,clip.normalize?dark:ink);
  Btn(d,"Extract melody",31,565,210,55,()=>Transcribe(id),mint,dark);
  Dial(d,266,565,305,"Fine timing (ms)",clip.fine,-250,250,n=>clip.fine=n);
  T(d,"Extract one pitch at a time. Negative timing moves audio earlier. Audio stops at four bars.",608,551,481,96,16,dim);
 }
 void ImportClip(int id){
  var file=new OpenFileDialog{Filter="Wave audio|*.wav"};if(file.ShowDialog(this)!=true)return;
  try{
   Clip c;using(var f=File.OpenRead(file.FileName))c=global::Clip.Load(f,System.IO.Path.GetFileName(file.FileName),64*(int)Math.Round(720000.0/song.tempo));
   Mark();Part.clips[id]=c;Desk(2);
  }catch(Exception e){MessageBox.Show(this,e.Message,"WAV import");}
 }
 void Timeline(Canvas d){
  int[] order=song.Order;slot=Song.Clamp(slot,0,order.Length-1);
  T(d,"Tap a name to edit it. Use + to append four bars.",30,107,595,40,18,ink,true);
  Btn(d,"Song builder",672,96,193,47,ArrangePanel,sub,mint);
  Btn(d,"Re-roll bars",877,96,207,47,BarPanel,sub,lilac);
  for(int i=0;i<8;i++){
   int k=i,x=30+i%4*269,y=163+i/4*58;
   int count=Enumerable.Range(0,12).Count(l=>song.Content(k,l));
   Btn(d,Song.Sections[k]+"    "+count+"/12",x,y,196,48,()=>{Hush();section=k;Draw();},section==k?mint:sub,section==k?dark:ink);
   Btn(d,"+",x+201,y,51,48,()=>{if(order.Length>=20){deskInfo.Text="80 bars reached. Remove a block first.";return;}Mark();song.custom=order.Concat(new[]{k}).ToArray();slot=order.Length;Desk(3);},sub,mint,19);
  }
  T(d,"Song order    /    "+order.Length*4+" bars    /    Repeats share notes and audio. Select a block to change it.",31,300,840,37,16,dim);
  Btn(d,"Make independent",868,289,216,44,Independent,sub,lilac);
  for(int i=0;i<20;i++){
   int k=i,x=31+k%5*213,y=350+k/5*52;
   if(k>=order.Length){Box(d,x,y,201,44,bg,9);continue;}
   Btn(d,(k*4+1).ToString("00")+"   "+Song.Sections[order[k]],x,y,201,44,()=>{slot=k;Desk(3);},slot==k?lilac:sub,slot==k?dark:ink);
  }
  Btn(d,"Earlier",31,581,149,46,()=>MoveBlock(-1));
  Btn(d,"Later",191,581,149,46,()=>MoveBlock(1));
  Btn(d,"Duplicate",351,581,157,46,()=>{if(order.Length>=20){deskInfo.Text="80 bars reached. Remove a block first.";return;}Mark();var v=order.ToList();v.Insert(slot,order[slot]);song.custom=v.ToArray();slot++;Desk(3);});
  Btn(d,"Use "+Song.Sections[section],519,581,182,46,()=>{Mark();song.custom=(int[])order.Clone();song.custom[slot]=section;Desk(3);});
  Btn(d,"Remove",712,581,145,46,()=>{if(order.Length==1)return;Mark();song.custom=order.Where((q,i)=>i!=slot).ToArray();Desk(3);},sub,red);
  Btn(d,"Edit selected",868,581,216,46,()=>{Hush();section=order[slot];Draw();},mint,dark);
 }
 void MoveBlock(int amount){
  int dest=slot+amount;if(dest<0||dest>=song.Order.Length)return;
  Mark();int[] v=(int[])song.Order.Clone();int old=v[slot];v[slot]=v[dest];v[dest]=old;song.custom=v;slot=dest;Desk(3);
 }
}
