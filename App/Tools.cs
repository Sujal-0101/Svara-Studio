using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Linq;
using System.IO;
using Microsoft.Win32;
partial class Studio {
 const string LiveExe=@"C:\ProgramData\Ableton\Live 12 Suite\Program\Ableton Live 12 Suite.exe";
 Border beatCursor;
 bool[,] grid=new bool[3,16];
 void Production(){
  Btn(root,"All lessons   ⌄",809,26,153,49,Menu);
  Btn(root,"Launch Live  ↗",974,26,169,49,()=>{lastActive=Now;Launch(LiveExe);},mint,dark);
  string[] lesson=Lesson.Live[Index];int total=(lesson.Length-1)/2;
  string id="liveStep"+Index;int k=Math.Min(Get(id),total-1);
  T(root,"LESSON  "+(Index+1).ToString("00")+"    /    08",244,123,480,30,14,mint,true);
  T(root,lesson[0],243,151,880,58,33,ink,true);
  for(int i=0;i<total;i++){
   int j=i,y=221+i*78;Btn(root,"",244,y,294,69,()=>{Set(id,j);Draw();},k==i?"#274038":card);
   T(root,(i<k?"✓":(i+1).ToString("00")),260,y+21,42,30,16,i<=k?mint:dim,true);
   T(root,lesson[i*2+1],301,y+12,223,49,15,i==k?mint:ink,true);
  }
  Box(root,555,221,588,378,card,17,edge);
  T(root,"STEP  "+(k+1)+"   /   "+total,581,248,504,26,14,lilac,true);
  T(root,lesson[k*2+1],581,286,532,76,25,ink,true);
  T(root,lesson[k*2+2],581,360,532,209,20,ink);
  Btn(root,Topmost?"Unpin guide":"Keep on top",244,550,143,48,()=>{Topmost=!Topmost;Draw();},Topmost?lilac:sub,Topmost?dark:ink);
  Btn(root,"Start over",395,550,143,48,()=>{Set(id,0);Draw();});
  T(root,"Work in Live, then check off each step here. Use Win + Left or Right to place the apps side by side.",245,623,897,51,16,dim);
  Btn(root,"←  Back",244,691,132,47,()=>{Set(id,Math.Max(0,k-1));Draw();});
  Btn(root,k==total-1?"Finish lesson   ✓":"Done, next step   →",881,691,262,47,()=>{
   lastActive=Now;if(k<total-1){Set(id,k+1);Draw();}else{Completed();Set(id,0);Next();notice.Text="Lesson saved to your practice log.";}Save();
  },mint,dark,16);
 }
 void Beats(){
  Btn(root,"Save MIDI   ↗",958,26,185,49,Export,mint,dark);
  T(root,"RHYTHM     /     4 BEATS     /     16 STEPS",245,128,760,25,14,mint,true);
  T(root,"Build a bar",244,158,842,53,33,ink,true);
  T(root,"Tap a square to add a hit. Each group lasts one beat. Press play and change it while it loops.",245,220,870,61,17,dim);
  Box(root,244,287,899,279,card,16,edge);
  for(int j=0;j<16;j++){
   int x=365+j*47+(j/4)*6;
   T(root,j%4==0?(1+j/4).ToString():new[]{"","e","+","a"}[j%4],x,309,40,26,15,j%4==0?mint:dim,true,true);
   for(int i=0;i<3;i++){
    int r=i,col=j;string[] colors={mint,peach,lilac};int y=349+i*63;
    if(j==0)T(root,new[]{"Kick","Snare","Hi-hat"}[i],266,y+11,91,32,17,colors[i],true);
    Button cell=null;string off=j%4==0?"#39404E":"#292F3B",on=colors[r];
    cell=Btn(root,"",x,y,40,49,()=>{lastActive=Now;grid[r,col]=!grid[r,col];Set("row"+r,Get("row"+r)^(1<<col));cell.Background=B(grid[r,col]?on:off);if(!play&&grid[r,col])Sound(new[]{-3-r},.38);},grid[i,j]?on:off);
   }
  }
  beatCursor=Box(root,365,335,40,4,mint,2);beatCursor.Visibility=play?Visibility.Visible:Visibility.Hidden;
  T(root,"Drag your saved .mid file onto a Drum Rack track in Live. MIDI stores your rhythm. The kit supplies the sounds.",245,593,877,67,17,dim);
  Btn(root,play?"■  Stop":"▶  Play",244,683,148,47,()=>{play=!play;click=false;Draw();},mint,dark,16);
  Btn(root,"Clear bar",402,683,124,47,()=>{
   var d=Dialog("Clear this rhythm?",222);T(d,"This removes all 16 steps from the current bar.",31,78,582,50,17,dim);
   Btn(d,"Cancel",31,143,280,49,ClosePanel);Btn(d,"Clear",324,143,297,49,()=>{grid=new bool[3,16];for(int i=0;i<3;i++)Set("row"+i,0);play=false;Draw();},peach,dark);
  });
  Tempo(672,682);
 }
 void Export(){
  if(!grid.Cast<bool>().Any(b=>b)){notice.Text="Add a hit before saving your bar.";return;}
  SaveFileDialog d=new SaveFileDialog{FileName="Svara-"+bpm+"bpm.mid",Filter="MIDI file|*.mid"};
  if(d.ShowDialog(this)==true)try{File.WriteAllBytes(d.FileName,BeatFile.Midi(grid,bpm));notice.Text="MIDI saved. Drop it into a clip slot on a Drum Rack track.";}catch(Exception ex){notice.Text=ex.Message;}
 }
 void Journal(){
  T(root,"S U J A L     /     LAST 7 DAYS",245,127,775,29,14,mint,true);
  T(root,"A little every day",244,155,788,60,34,ink,true);
  Box(root,244,231,542,270,card,17,edge);T(root,"Active minutes",266,250,458,36,19,ink,true);
  DateTime[] days=Enumerable.Range(0,7).Select(i=>DateTime.Today.AddDays(i-6)).ToArray();
  int[] secs=days.Select(t=>Get("time"+t.ToString("yyyyMMdd"))).ToArray();int max=Math.Max(600,secs.Max());
  for(int j=0;j<7;j++){double h=119.0*secs[j]/max;int x=269+j*71;
   Box(root,x+5,449-Math.Max(3,h),43,Math.Max(3,h),secs[j]==0?edge:j==6?mint:"#579F90",4);
   T(root,(secs[j]/60.0).ToString("0.#"),x-5,420-h,65,25,14,dim,true,true);
   T(root,days[j].ToString("ddd"),x-5,459,65,29,14,ink,true,true);}
  Box(root,802,231,341,270,card,17,edge);T(root,"Today",826,250,280,40,19,ink,true);
  string[] names={"Correct steps","Retries","Full rounds & lessons"};string[] keys={"hits","miss","rounds"};
  for(int i=0;i<3;i++){T(root,names[i],826,308+i*54,215,32,16,dim);T(root,Get(keys[i]+Today()).ToString(),1040,302+i*54,80,40,23,mint,true,true);}
  int p=0,k=0,most=0;
  for(int i=0;i<3;i++)for(int j=0;j<Lesson.All[i].Length;j++){int tries=Get("retry"+i+"."+j);if(tries>most){most=tries;p=i;k=j;}}
  Box(root,244,522,899,140,"#29263D",17);
  T(root,most>0?"MOST RETRIES    /    ALL TIME":"A PLACE TO START",268,544,545,30,13,lilac,true);
  T(root,tabs[p]+"   /   "+Lesson.All[p][k].title,268,581,607,58,23,ink,true);
  Btn(root,"Practice   →",932,567,186,50,()=>{Set("lesson"+p,k);Navigate(p);},lilac,dark);
  T(root,"Activity counts for 30 seconds after a practice action. Progress is saved on this Surface. No audio is saved.",245,688,878,52,15,dim);
 }
}
