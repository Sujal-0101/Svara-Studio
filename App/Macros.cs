using System;
using System.Linq;
using System.Windows.Controls;
partial class Studio {
 int fromBar,toBar=3;
 void Reroll(int lane,int from,int to){
  var preview=song.Copy();preview.seed++;
  preview.Compose(section,lane==0||lane>=8);
  if(lane>=8){var extra=preview.parts[section].Row(lane);extra.Clear();extra.AddRange(preview.parts[section].lanes[0].Select(n=>n.Copy()));}
  int[] tracks=lane<0?new[]{1,2,3}:new[]{lane};
  var random=new Random(preview.seed);
  foreach(int i in tracks){
   var row=preview.parts[section].Row(i);
   foreach(Hit n in row)n.vel=Song.Clamp(n.vel+random.Next(-12,13),24,122);
   if(i==3)for(int b=from;b<=to;b++){
    if(!song.drums)continue;
    int tick=b*16+new[]{3,6,10,14}[random.Next(4)];
    row.Add(new Hit(tick,random.Next(2)==0?38:36,1,60));
   }
   var old=Part.Row(i).Where(h=>h.at/16<from||h.at/16>to);
   var fresh=row.Where(h=>h.at/16>=from&&h.at/16<=to);
   var merged=old.Concat(fresh).OrderBy(n=>n.at).ToList();
   if(merged.Count>512){System.Windows.MessageBox.Show("Too many notes. Select a smaller range.");return;}
   preview.parts[section].lanes[Song.NoteIndex(i)]=merged;
  }
  Mark();foreach(int i in tracks)Part.lanes[Song.NoteIndex(i)]=preview.parts[section].Row(i);song.seed=preview.seed;
  if(lane>=0)PianoRoll();else{Draw();notice.Text="Backing changed in bars "+(from+1)+" to "+(to+1)+". Melody and audio kept.";}
 }
 void BarPanel(){
  var d=Dialog("Re-roll backing   /   "+Song.Sections[section],396);
  T(d,"Choose a range. Replace chord, bass and drum notes starting there. Your melody, other bars and voice recordings stay intact.",30,76,592,85,17,dim);
  for(int i=0;i<4;i++){
   int k=i;
   Btn(d,"From "+(i+1),30+i*150,167,139,45,()=>{fromBar=k;toBar=Math.Max(k,toBar);BarPanel();},i==fromBar?mint:sub,i==fromBar?dark:ink);
   Btn(d,"To "+(i+1),30+i*150,225,139,45,()=>{toBar=k;fromBar=Math.Min(k,fromBar);BarPanel();},i==toBar?mint:sub,i==toBar?dark:ink);
  }
  Btn(d,"Re-roll selected backing",30,308,590,53,()=>Reroll(-1,fromBar,toBar),lilac,dark);
 }
 void MacroPanel(){
  Hush();var d=Dialog("Svara Native Vault",648);
  T(d,"Choose a track, then a starting sound. Four controls shape its effects across the song. Open Advanced for individual settings.",31,73,590,80,17,dim);
  for(int i=0;i<12;i++){int k=i;Btn(d,Song.Tracks[i],30+i%6*100,154+i/6*49,94,43,()=>{deskLane=k;MacroPanel();},deskLane==i?colors3[i]:sub,deskLane==i?dark:ink);}
  var strip=song.rack[deskLane];
  for(int i=0;i<8;i++){
   int k=i;Btn(d,Strip.Recipes[i],30+i%4*150,269+i/4*46,141,40,()=>{Mark();strip.fx=(int[])Strip.Values[k].Clone();strip.glue=strip.room=strip.drive=0;strip.bypass=false;MacroPanel();},sub,lilac,14);
  }
  int[] index={4,6,8,11};string[] labels={"Glue","Warmth","Motion","Room"};
  for(int i=0;i<4;i++){
   int k=index[i];
   Dial(d,30+i%2*316,383+i/2*74,275,labels[i],strip.fx[k],0,100,v=>{strip.bypass=false;strip.fx[k]=v;});
  }
  Btn(d,"Solo",30,548,123,52,()=>Listen(false,deskLane));
  Btn(d,"Section",163,548,130,52,()=>Listen(false),mint,dark);
  Btn(d,"Stop",303,548,115,52,Hush);
  Btn(d,"Advanced",428,548,193,52,()=>Desk(1),sub,lilac);
 }
}
