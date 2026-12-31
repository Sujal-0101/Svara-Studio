using System;
using System.Linq;
using System.IO;
using System.Collections.Generic;

public partial class Song {
 public static readonly int[] NoteIds={0,1,2,3,8,9,10,11};
 public static bool IsAudio(int lane){return lane>=4&&lane<=7;}
 public static int NoteIndex(int lane){return lane>=8?lane-4:lane;}
 public int[] send=new int[12],duck=new int[12];
 public int width=100,glue=0,returnLevel=35,keySource=4;
 public bool mono;
 public void Toggle(int lane){if(IsAudio(lane))audioMute[lane-4]=Enabled(lane);else mute[NoteIndex(lane)]=Enabled(lane);}
 static T[] ExtendArray<T>(T[] old,T[] standard,int prior){
  if(old.Length==prior)return old.Concat(standard.Skip(prior)).ToArray();
  return old;
 }
 void Upgrade(){
  var d=new Song();
  patch=ExtendArray(patch,d.patch,4);volume=ExtendArray(volume,d.volume,4);
  pan=ExtendArray(pan,d.pan,4);mute=ExtendArray(mute,d.mute,4);
  audioMute=ExtendArray(audioMute,d.audioMute,2);audioLevel=ExtendArray(audioLevel,d.audioLevel,2);
  audioPan=ExtendArray(audioPan,d.audioPan,2);rack=ExtendArray(rack,d.rack,6);
  foreach(var p in parts){var defaults=new Scene();p.clips=ExtendArray(p.clips,defaults.clips,2);p.lanes=ExtendArray(p.lanes,defaults.lanes,4);}
  if(send.Length!=12||duck.Length!=12||send.Concat(duck).Any(x=>x<0||x>100)||keySource<0||keySource>12||width<0||width>160||glue<0||glue>100||returnLevel<0||returnLevel>100)throw new InvalidDataException();
 }
}
partial class Render {
 static float[] KeyEnvelope(Song s,int q,int unit,int frames){
  int id=s.keySource;
  if(id==12||!s.duck.Any(x=>x>0)||!s.Content(q,id)||!s.Enabled(id)||s.Level(id)==0)return null;
  var key=new float[frames];
  if(Song.IsAudio(id))s.parts[q].clips[id-4].Mix(key,unit);
  else foreach(var n in s.parts[q].Row(id)){
   var f=id==0?s.parts[q].feel:null;
   int first=Hum.Point(n,false,unit,s,f),end=Hum.Point(n,true,unit,s,f);
   for(int j=first;j<end;j++)key[j]=Math.Max(key[j],n.vel/127f*.16f);
  }
  double env=0;
  for(int j=0;j<frames;j++){
   double v=Math.Min(1,Math.Abs(key[j])*10);
   env+=(v-env)*(v>env?.008:.00016);key[j]=(float)env;
  }
  return key;
 }
 static void ReturnBus(float[] wet,float[] l,float[] r,int amount){
  if(wet==null||amount==0)return;
  double a=0,b=0;var lbuf=new double[3541];var rbuf=new double[4217];
  for(int i=0;i<l.Length;i++){
   int m=i%3541,n=i%4217;
   a+=.41*(lbuf[m]-a);b+=.36*(rbuf[n]-b);
   lbuf[m]=wet[i]+.45*b+.19*a;rbuf[n]=wet[i]+.47*a-.21*b;
   l[i]+=(float)(a*amount*.007);r[i]+=(float)(b*amount*.007);
  }
 }
 static void Write24(byte[] b,int p,double x){
  int sample=(int)Math.Round(x*8388607);
  b[p]=(byte)sample;b[p+1]=(byte)(sample>>8);b[p+2]=(byte)(sample>>16);
 }
 public static byte[] AudioMix(Song s,int[] order,int solo=-1){return BouncePcm(s,order,solo,false,false);}
 public static byte[] SongMix(Song s,int[] order){return BouncePcm(s,order,-1,false,true);}
 public static byte[] Stem(Song s,int[] order,int lane){return BouncePcm(s,order,lane,false,true);}
 public static byte[] HiRes(Song s,int[] order){return BouncePcm(s,order,-1,true,true);}
}
