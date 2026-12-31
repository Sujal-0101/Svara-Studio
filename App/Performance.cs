using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Win32;

public partial class Song {
 public byte[] vocal=new byte[0];
 public int vocalGain=80,vocalMs=0,vocalPan=0,vocalNoise=0,vocalEss=0,vocalPreset=0,vocalBpm=0;
 public bool vocalMute;
 public int[] vocalMap=new int[0];
 public bool HasVocal(){return vocal.Length>0;}
 public int SongFrames(){return 64*(int)Math.Round(720000.0/tempo)*Order.Length;}
 public void SetVocal(byte[] pcm,int ms){
  vocal=pcm;vocalMs=Clamp(ms,-500,500);vocalMute=false;
  vocalBpm=tempo;vocalMap=(int[])Order.Clone();
 }
 public void ValidateVocal(){
  if(vocal==null||vocal.Length%2!=0||vocal.Length>37000000||vocalMs< -500||vocalMs>500||
   vocalGain<0||vocalGain>120||vocalPan< -100||vocalPan>100||vocalPreset<0||vocalPreset>=Strip.Recipes.Length||
   vocalNoise<0||vocalEss<0||vocalNoise>100||vocalEss>100||vocalBpm<0||vocalBpm>160||vocalMap.Length>20||vocalMap.Any(i=>i<0||i>7))
   throw new InvalidDataException("Invalid song vocal.");
 }
}
partial class Render {
 static float[] PrepareVocal(Song s,int frames,int unit){
  var v=new float[frames];int offset=s.vocalMs*48,first=Math.Max(0,-offset),end=Math.Min(frames-offset,s.vocal.Length/2);
  for(int j=first;j<end;j++){
   double fade=Math.Min(1,Math.Min(j-first,end-j-1)/240.0);
   v[j+offset]=(float)(fade*(short)(s.vocal[j*2]|s.vocal[j*2+1]<<8)/32768.0);
  }
  if(s.vocalNoise+s.vocalEss>0)Vault.Clean(v,s.vocalNoise,s.vocalEss);
  if(s.vocalPreset!=0){var fx=new Strip{fx=(int[])Strip.Values[s.vocalPreset].Clone()};fx.Apply(v,unit);}
  return v;
 }
}
partial class Studio {
 bool longArm;
 int captureSections=1,recordShift;
 byte[] frameBytes=new byte[1920];
 void SongVocal(){
  Hush();longArm=false;
  bool loaded=song.HasVocal(),shifted=loaded&&(song.tempo!=song.vocalBpm||!song.Order.SequenceEqual(song.vocalMap));
  var d=Dialog("Song vocal    /    "+song.Order.Length*4+" bars",716);
  T(d,shifted?"The tempo or arrangement changed. This take stays at the original speed and position. Check its timing.":"Sing across the whole timeline. Each repeat keeps its own performance. This track plays with Song and stays out of Section.",30,75,597,76,16,shifted?peach:dim);
  Box(d,30,153,594,90,bg,12);
  if(loaded){
   int n=song.vocal.Length/2;double total=song.SongFrames();
   for(int j=0;j<282;j++){
    int peak=0,from=Math.Max(0,(int)(j*total/282)-song.vocalMs*48),end=Math.Min(n,(int)((j+1)*total/282)-song.vocalMs*48);
    for(int k=from;k<end;k+=Math.Max(1,(end-from)/100))peak=Math.Max(peak,Math.Abs((int)(short)(song.vocal[2*k]|song.vocal[2*k+1]<<8)));
    if(peak>0){double h=peak/890.0;Line(d,45+2*j,198-h,45+2*j,198+h,mint,1.6);}
   }
  }else T(d,"Finish the arrangement first, then add your voice.",52,183,556,42,17,mint,true,true);
  Btn(d,"Record full take",30,259,195,48,()=>{longArm=true;captureMode=6;CaptureOptions();},"#533139",red);
  Btn(d,"Import WAV",235,259,148,48,ImportVocal);
  Btn(d,song.vocalMute?"Muted":"On",393,259,93,48,()=>{Mark();song.vocalMute=!song.vocalMute;SongVocal();},sub,song.vocalMute?red:mint);
  Btn(d,"Remove",496,259,128,48,()=>{if(!loaded)return;Mark();song.SetVocal(new byte[0],0);SongVocal();},sub,red);
  Dial(d,31,330,269,"Level",song.vocalGain,0,120,v=>song.vocalGain=v);
  Dial(d,354,330,269,"Timing (ms)",song.vocalMs,-500,500,v=>song.vocalMs=v);
  Dial(d,31,404,269,"Room noise",song.vocalNoise,0,100,v=>song.vocalNoise=v);
  Dial(d,354,404,269,"De-ess",song.vocalEss,0,100,v=>song.vocalEss=v);
  Dial(d,31,479,269,"Pan",song.vocalPan,-100,100,v=>song.vocalPan=v);
  Btn(d,"FX   /   "+Strip.Recipes[song.vocalPreset],355,481,268,48,()=>{Mark();song.vocalPreset=(song.vocalPreset+1)%Strip.Recipes.Length;SongVocal();},sub,lilac);
  T(d,(loaded?(song.vocal.Length/96000.0).ToString("F1")+" s at "+song.vocalBpm+" bpm. ":"")+"Negative timing moves the vocal earlier. Replay to hear edits. A new recording or import replaces this track. Undo restores it.",30,549,594,79,16,dim);
  Btn(d,"Original",30,640,137,49,()=>{if(!loaded)return;Hush();StartPlayer(Render.Wave(song.vocal,48000,1),song.vocal.Length/96.0,null);},sub,loaded?mint:dim);
  Btn(d,"Song",177,640,158,49,()=>Listen(true),mint,dark);
  Btn(d,"Stop",345,640,119,49,Hush);
  Btn(d,"Done",474,640,150,49,()=>{Hush();Draw();});
 }
 void ImportVocal(){
  var picker=new OpenFileDialog{Filter="Wave audio|*.wav"};
  if(picker.ShowDialog(this)!=true)return;
  try{
   Clip take;using(var input=File.OpenRead(picker.FileName))take=global::Clip.Load(input,"Vocal",song.SongFrames());
   Mark();song.SetVocal(take.pcm,0);SongVocal();
  }catch(Exception e){MessageBox.Show(this,e.Message,"Could not import vocal");}
 }
}
