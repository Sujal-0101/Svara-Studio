using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Windows;
using System.IO.Compression;
using System.Text;
public class Take {
 public byte[] pcm=new byte[0];
 public int bpm;
}
partial class Studio {
 void Remember(byte[] data){
  if(data==null||data.Length==0)return;
  if(Part.take.Length>0)Part.older=new[]{new Take{pcm=Part.take,bpm=Part.takeTempo==0?song.tempo:Part.takeTempo}}.Concat(Part.older).Take(3).ToArray();
  Part.take=data;Part.takeTempo=song.tempo;
 }
 Take[] Candidates(){
  return new[]{new Take{pcm=Part.take,bpm=Part.takeTempo==0?song.tempo:Part.takeTempo}}.Concat(Part.older).Where(t=>t.pcm.Length>0).ToArray();
 }
 void TakeBank(){
  var d=Dialog("Vocal takes   /   "+Song.Sections[section],627);
  var list=Candidates();
  T(d,"The last four microphone melody takes stay with this section. Listen first. Copy a take to Audio A to mix it with the song.",30,76,590,76,17,dim);
  if(list.Length==0)T(d,"Choose Record, then Tune + band or Tune only to begin.",33,214,585,91,19,mint,true);
  for(int i=0;i<list.Length;i++){
   var take=list[i];int y=158+i*62;
   T(d,(i==0?"Latest":"Previous "+i)+"  /  "+(take.pcm.Length/96000.0).ToString("F1")+" s  /  "+take.bpm+" bpm",30,y+12,270,36,16,ink,true);
   Btn(d,"Listen",307,y,109,49,()=>{Hush();StartPlayer(Render.Wave(take.pcm,48000,1),take.pcm.Length/96.0,null);});
   Btn(d,"Use on Audio A",426,y,196,49,()=>{Mark();Part.clips[0]=new Clip{pcm=take.pcm,name="Vocal take"};Draw();deskLane=4;Desk(2);},sub,mint);
  }
  T(d,"Auto comp picks a take per bar by audible signal and clipping. Only matching tempos qualify. It replaces Audio B.",31,405,591,63,15,peach);
  Btn(d,"Stop",31,485,132,50,Hush);
  Btn(d,"Auto comp to Audio B",175,485,300,50,()=>{var pool=list.Where(t=>t.bpm==song.tempo).ToArray();if(pool.Length<2){MessageBox.Show("Record two melody takes at this tempo first.");return;}Mark();Part.clips[1]=Comp(pool,song.tempo);Draw();deskLane=5;Desk(2);},mint,dark);
  Btn(d,"Choose bars manually",31,548,591,49,()=>{
   var pool=list.Where(t=>t.bpm==song.tempo).ToArray();
   if(pool.Length==0){MessageBox.Show("Record a melody at this tempo first.");return;}
   ChooseBars(pool,new[]{-1,-1,-1,-1});
  },sub,lilac);
  Btn(d,"Done",487,485,136,50,()=>{Hush();Draw();});
 }
 static Clip Comp(Take[] takes,int tempo,int[] picks=null){
  int bar=16*(int)Math.Round(720000.0/tempo);
  var target=new byte[bar*8];var labels=new List<int>();
  for(int b=0;b<4;b++){
   int first=b*bar;double best=-1e9;int pick=0;
   for(int j=0;j<takes.Length;j++){
    byte[] v=takes[j].pcm;double score=0;
    for(int i=first;i<Math.Min(v.Length/2,first+bar);i+=8){
     int amp=Math.Abs((int)BitConverter.ToInt16(v,i*2));score+=amp>32000?-6:Math.Min(1,amp/1800.0);
    }
    if(score>best){best=score;pick=j;}
   }
   if(picks!=null&&picks[b]>=0)pick=picks[b];
   var source=takes[pick].pcm;labels.Add(pick+1);
   for(int i=0;i<bar&&first+i<source.Length/2;i++){
    int pos=(first+i)*2;
    short x=(short)(BitConverter.ToInt16(source,pos)*Math.Min(1,Math.Min(i,bar-1-i)/192.0));
    target[pos]=(byte)x;target[pos+1]=(byte)(x>>8);
   }
  }
  return new Clip{name=(picks==null?"Auto comp":"Manual comp")+"  /  takes "+string.Join(" ",labels),pcm=target};
 }
 static void Entry(ZipArchive zip,string name,byte[] bytes){
  using(var o=zip.CreateEntry(name,CompressionLevel.Fastest).Open())o.Write(bytes,0,bytes.Length);
 }
 static void Handoff(ZipArchive zip,Song s,int[] order,int lanes){
  var map=new StringBuilder("Bar,StartSample,Section\r\n");
  for(int i=0;i<order.Length;i++)map.AppendLine((1+i*4)+","+(i*64*(int)Math.Round(720000.0/s.tempo))+","+Song.Sections[order[i]]);
  Entry(zip,"Sections.csv",Encoding.UTF8.GetBytes(map.ToString()));
  foreach(int k in order.Distinct())if(s.parts[k].take.Length>0)Entry(zip,"Reference/"+Song.Sections[k]+"-Original.wav",Render.Wave(s.parts[k].take,48000,1));
  if(s.HasVocal())Entry(zip,"13-Song vocal.wav",Render.AudioMix(s,order,12));
  Entry(zip,"Reference/Master.wav",Render.SongMix(s,order));
  Entry(zip,"Read me.txt",Encoding.UTF8.GetBytes("Svara Studio 3.2 | Live 12 handoff\r\nSet tempo to "+s.tempo+" BPM in 4/4. Arrange "+(lanes+(s.HasVocal()?1:0))+" numbered WAV files on separate audio tracks starting together at 1.1.1. Each is 48 kHz, stereo PCM16. Check Warp if timing changes. All stems include channel effects and master level "+s.master+", including muted lanes. These are processed tracks. Mono, width and compression also affect the master. Solo limiting can differ from the summed master. Mute these in Live if needed: "+string.Join(", ",Enumerable.Range(0,lanes).Where(i=>!s.Enabled(i)).Select(i=>Song.Tracks[i]))+(s.HasVocal()&&s.vocalMute?" / Song vocal":"")+".\r\nReference/Master.wav follows the audible mix. Do not layer this with stems. Original WAVs are local microphone takes aligned to their named section starts, without effects. Keep Reference private when sharing. See Sections.csv for bar positions. Notes.mid includes section markers and clean, editable notes. Add your own instruments. Bends, synthetic layers and audio processing are printed in WAV only. This ZIP contains no Live Set or installed devices."));
 }
}
