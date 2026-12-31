using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Xml.Serialization;

public class Clip {
 public byte[] pcm=new byte[0];
 public string name="";
 public int fine=0;
 public int start=0,end=100,offset=0,fadeIn=5,fadeOut=30;
 public bool reverse,normalize;
 public Clip Copy(){return (Clip)MemberwiseClone();}
 public void Validate(){
  if(fine< -250||fine>250||pcm.Length>2100000||pcm.Length%2!=0||name.Length>300||start<0||end>100||start>=end||offset< -63||offset>63||fadeIn<0||fadeOut<0||fadeIn>2000||fadeOut>2000)throw new InvalidDataException("Invalid clip.");
 }
 public int Sample(int i){return (short)(pcm[i*2]|pcm[i*2+1]<<8);}
 public void Mix(float[] src,int unit){
  int from=(int)(pcm.Length/2*start/100.0),to=(int)(pcm.Length/2*end/100.0),shift=offset*unit+fine*48;
  int first=Math.Max(0,-shift),last=Math.Min(unit*64-shift,to-from);
  double gain=1.0/32768;
  if(normalize){
   int peak=0;for(int i=from;i<to;i++)peak=Math.Max(peak,Math.Abs(Sample(i)));
   if(peak>0)gain=Math.Min(12*gain,.89/peak);
  }
  for(int j=first;j<last;j++){
   double fade=Math.Min(1,Math.Min((j-first)/Math.Max(144.0,fadeIn*48.0),(last-1-j)/Math.Max(144.0,fadeOut*48.0)));
   src[j+shift]=(float)(gain*fade*Sample(reverse?to-1-j:from+j));
  }
 }
 // Bounds-checked import. Only the requested time window is read into memory.
 public static Clip Load(Stream file,string name,int maxFrames,int skip=0){
  using(var b=new BinaryReader(file,Encoding.ASCII,true)){
   if(b.ReadUInt32()!=0x46464952)throw new InvalidDataException("Choose an uncompressed WAV file.");
   b.ReadUInt32();if(b.ReadUInt32()!=0x45564157)throw new InvalidDataException("Expected WAVE.");
   int format=0,ch=0,hz=0,align=0,bits=0;long start=-1,size=0;
   while(file.Position+8<=file.Length){
    uint tag=b.ReadUInt32();long len=b.ReadUInt32(),next=file.Position+len;
    if(next>file.Length)throw new InvalidDataException("Incomplete WAV file.");
    if(tag==0x20746d66&&len>=16){
     format=b.ReadUInt16();ch=b.ReadUInt16();hz=b.ReadInt32();b.ReadUInt32();align=b.ReadUInt16();bits=b.ReadUInt16();
     if(format==65534&&len>=40){file.Position+=8;format=b.ReadUInt16();}
    }else if(tag==0x61746164){start=file.Position;size=len;}
    file.Position=next+len%2;
   }
   if(start<0||ch<1||ch>2||hz<8000||hz>192000||align!=ch*bits/8||!(format==1&&(bits==16||bits==24||bits==32)||format==3&&bits==32))
    throw new InvalidDataException("Use mono or stereo WAV, 16/24/32-bit PCM or 32-bit float.");
   long first=(long)skip*hz/48000;
   int count=(int)Math.Min(size/align-first,Math.Ceiling((long)maxFrames*hz/48000.0)+1);
   if(count<2)throw new InvalidDataException("No audio at this position.");
   file.Position=start+first*align;
   float[] a=new float[count];
   for(int j=0;j<count;j++){
    double sum=0;
    for(int c=0;c<ch;c++){
     double v=format==3?(double)b.ReadSingle():bits==16?b.ReadInt16()/32768.0:bits==24?(b.ReadByte()+(b.ReadInt16()<<8))/8388608.0:b.ReadInt32()/2147483648.0;
     if(double.IsNaN(v)||double.IsInfinity(v))throw new InvalidDataException("Bad sample.");
     sum+=v;
    }
    a[j]=(float)Math.Max(-1,Math.Min(1,sum/ch));
   }
   int frames=Math.Min(maxFrames,(int)(count*48000.0/hz));
   byte[] pcm=new byte[frames*2];
   for(int j=0;j<frames;j++){
    double pos=(long)j*hz/48000.0;int n=(int)pos;
    double v=a[n]+(a[Math.Min(count-1,n+1)]-a[n])*(pos-n);
    int sample=(int)Math.Round(v*32767);
    pcm[j*2]=(byte)sample;pcm[j*2+1]=(byte)(sample>>8);
   }return new Clip{pcm=pcm,name=name};
  }
 }
}
public class Strip {
 public int[] fx=new int[12];
 public int[] curve={100,100,100,100,100};
 public bool bypass;
 public int glue,room,drive;
 public static string[] Names={"Low cut","Low EQ","Mid EQ","High EQ","Compressor","Gate","Drive","Tone cut","Chorus","Tremolo","Beat delay","Room"};
 public static string[] Recipes={"Clean","Clear voice","Soft tape","Wide dream","Punch","Radio","Night keys","Shimmer"};
 public static int[][] Values={
 new int[12],new[]{20,-2,2,3,43,12,0,0,0,0,9,16},new[]{7,2,0,-2,25,0,18,22,6,0,0,8},
 new[]{13,-2,0,2,18,0,0,0,42,10,24,52},new[]{4,3,-1,2,58,0,26,0,0,0,0,4},
 new[]{72,-7,5,-5,65,12,37,64,0,0,0,6},new[]{8,1,1,-3,25,0,4,27,21,22,15,29},new[]{23,-4,0,5,15,0,0,0,28,0,32,42}};
 public Strip Copy(){var s=(Strip)MemberwiseClone();s.fx=(int[])fx.Clone();s.curve=(int[])curve.Clone();return s;}
 public void Validate(){
  if(glue<0||glue>3||room<0||room>3||drive<0||drive>2||fx.Length!=12||curve.Length!=5||curve.Any(v=>v<0||v>125))throw new InvalidDataException();
  for(int i=0;i<12;i++)if(i>=1&&i<=3?Math.Abs((long)fx[i])>12:fx[i]<0||fx[i]>100)throw new InvalidDataException();
 }
 public void Apply(float[] x,int unit){
  int[] p=fx;int size=x.Length;
  if(!bypass&&p.Any(v=>v!=0)){
   double hp=1-Math.Exp(-2*Math.PI*(25+3.6*p[0])/48000),lp=1-Math.Exp(-2*Math.PI*18000*Math.Pow(.018,p[7]/100.0)/48000);
   double gl=Math.Pow(10,p[1]/20.0),gm=Math.Pow(10,p[2]/20.0),gh=Math.Pow(10,p[3]/20.0);
   double up=new[]{.009,.002,.06,.006}[glue],down=new[]{.00026,.00009,.00055,.00022}[glue],mix=new[]{.75,.55,.85,.67}[glue];
   double pole=0,lo=0,hi=0,cut=0,env=0,gate=1,threshold=.65*Math.Pow(.09,p[4]*.01),drive=p[6]*.056;
   for(int i=0;i<size;i++){
    double v=x[i];
    if(p[0]>0){pole+=hp*(v-pole);v-=pole;}
    lo+=.024*(v-lo);hi+=.342*(v-hi);
    v=gl*lo+gm*(hi-lo)+gh*(v-hi);
    double amp=Math.Abs(v);env+=(amp-env)*(amp>env?up:down);
    if(p[5]>0){gate+=((env>p[5]*.00062?1:0)-gate)*.002;v*=gate;}
    if(p[4]>0&&env>threshold)v*=1-mix+mix*threshold/env;
    if(p[6]>0)v=this.drive==1?Math.Tanh((1+drive)*v)/(1+.42*drive):this.drive==2?(Math.Tanh(v*(1+.8*drive)+.18)-.178080868)/(1+.32*drive):v*(1+.6*drive)/(1+drive*Math.Abs(v));
    if(p[7]>0){cut+=lp*(v-cut);v=cut;}
    if(p[8]>0&&i>1100){
     double pos=i-800-220*Math.Sin(i*.000106);int k=(int)pos;
     v+=p[8]*.0055*((x[k]+(x[k+1]-x[k])*(pos-k))-v);
    }
    if(p[9]>0)v*=1-p[9]*.005*(1-Math.Cos(i*Math.PI/unit));
    if(p[10]>0&&i>=unit*3)v+=p[10]*.0061*x[i-unit*3];
    x[i]=(float)v;
   }
   if(p[11]>0){
    int[] delays=new[]{new[]{1423,1789,2081,2707},new[]{757,1031,1277,1381},new[]{2203,2797,3301,4027},new[]{359,593,1171,2017}}[room];float fb=new[]{.65f,.76f,.80f,.68f}[room];float[][] buffers=delays.Select(n=>new float[n]).ToArray();
    for(int i=0;i<size;i++){
     double sum=0;for(int k=0;k<4;k++){
      int pos=i%delays[k];float v=buffers[k][pos];sum+=v;
      buffers[k][pos]=x[i]+fb*v;
     }x[i]+=(float)(sum*p[11]*.00165);
    }
   }
  }
  if(curve.Any(v=>v!=100)){
   int bar=unit*16;
   for(int j=4*bar;j<size;j++)x[j]*=curve[4]*.01f;
   for(int j=0;j<4;j++){
    double start=curve[j]*.01,step=(curve[j+1]-curve[j])*.01/bar;
    for(int i=0;i<bar;i++)x[j*bar+i]*=(float)(start+i*step);
   }
  }
 }
}
