using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
partial class Studio {
 void ChooseBars(Take[] pool,int[] picks){
  Hush();var d=Dialog("Build a vocal   /   "+Song.Sections[section],603);
  T(d,"Pick a take for each bar. Only matching tempos appear. Empty bars are unavailable. Auto fills any unselected bars.",31,79,593,73,16,dim);
  int bar=16*(int)Math.Round(720000.0/song.tempo);
  for(int i=0;i<4;i++)T(d,"Bar "+(i+1),158+117*i,160,110,30,16,ink,true,true);
  for(int j=0;j<pool.Length;j++){
   int take=j,y=194+j*55;
   Btn(d,"Hear "+(take+1),31,y,117,46,()=>{Hush();StartPlayer(Render.Wave(pool[take].pcm,48000,1),pool[take].pcm.Length/96.0,null);});
   for(int i=0;i<4;i++){
    int b=i;bool present=pool[take].pcm.Length/2>b*bar,selected=picks[b]==take;
    Btn(d,!present?"-":selected?"Use "+(take+1):"Take "+(take+1),158+i*117,y,110,46,()=>{
     if(!present)return;picks[b]=selected?-1:take;ChooseBars(pool,picks);
    },selected?mint:sub,selected?dark:present?ink:dim,15);
   }
  }
  T(d,"Preview includes the chosen bars and short fades. Save replaces Audio B. Your original takes stay in the project.",31,422,590,72,16,peach);
  Btn(d,"Preview",30,514,137,53,()=>{Hush();var c=Comp(pool,song.tempo,picks);StartPlayer(Render.Wave(c.pcm,48000,1),c.pcm.Length/96.0,null);},sub,mint);
  Btn(d,"Stop",176,514,103,53,Hush);
  Btn(d,"Back",288,514,104,53,()=>{Hush();TakeBank();});
  Btn(d,"Save to Audio B",402,514,220,53,()=>{Mark();Part.clips[1]=Comp(pool,song.tempo,picks);Draw();deskLane=5;Desk(2);},mint,dark);
 }
}
