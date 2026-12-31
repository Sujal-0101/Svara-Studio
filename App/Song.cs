using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using System.Xml.Serialization;

public class Hit {
 public int at,key,len,vel,on,off;
 public byte[] curve=new byte[0];
 public Hit(){}
 public Hit(int t,int k,int d,int v=92){at=t;key=k;len=Math.Max(1,Math.Min(64-at,d));vel=v;}
 public Hit Copy(){return (Hit)MemberwiseClone();}
}
public class Scene {
 public List<Hit> Row(int lane){return lanes[Song.NoteIndex(lane)];}
 [XmlIgnore] public List<Hit>[] lanes=Enumerable.Range(0,8).Select(i=>new List<Hit>()).ToArray();
 public Hit[][] Notes{get{return lanes.Select(a=>a.ToArray()).ToArray();}set{lanes=value.Select(a=>a.ToList()).ToArray();}}
 public Feel feel=new Feel();
 public Clip[] clips={new Clip(),new Clip(),new Clip(),new Clip()};
 public Take[] older=new Take[0]; public int takeTempo;
 public byte[] take=new byte[0];
 public string words="";
 public Scene Copy(){
  Scene c=new Scene();c.feel=feel.Copy();c.clips=clips.Select(a=>a.Copy()).ToArray();c.older=(Take[])older.Clone();c.takeTempo=takeTempo;c.take=take;c.words=words;
  for(int i=0;i<8;i++)c.lanes[i]=lanes[i].Select(n=>n.Copy()).ToList();
  return c;
 }
}
public partial class Song {
 public static readonly string[] Sounds={"Felt keys","Nylon pluck","Glass bell","Air pad","Warm electric","Flute","Round bass","Drum kit","Reed organ","Velvet brass","Bow strings","FM tine","Sub pulse","Soft mallet","Hollow lead","Sunrise pad","Tape keys","Vocal air"};
 public static readonly string[] Sections={"Verse","Chorus","Bridge","Intro","Outro","Part A","Part B","Part C"};
 public static readonly string[] Tracks={"Melody","Chords","Bass","Drums","Audio A","Audio B","Audio C","Audio D","Keys","Strings","Lead","Pad"};
 public static readonly int[] Kit={42,38,36};
 public static readonly int[][] Forms={new[]{0,1},new[]{0,1,0,1,2,1},new[]{0,0,1,1,0,0,1,1,2,2,1,1}};
 public static readonly string[] FormNames={"8 bars","24 bars","48 bars"};
 public int form=1,tempo=74,space=28,light=44,density=1,mode=0,tonic=0,seed=new Random().Next(1000000);
 public bool drums=true,bass=true,keys=true;
 public int[] patch={1,3,6,7,4,10,14,15},volume={80,46,64,68,64,48,60,48},pan={0,-24,0,13,18,-25,0,28};
 public bool[] mute=new bool[8];
 public string prompt="Warm acoustic guitar, soft piano chords, gentle drums, 74 bpm";
 public Scene[] parts=Sections.Select(n=>new Scene()).ToArray();
 public Strip[] rack=Tracks.Select(n=>new Strip()).ToArray();
 public int[] custom=new int[0],audioLevel={78,78,70,70},audioPan={0,0,0,0};
 public bool[] audioMute=new bool[4];
 public int swing=0,master=85;public bool electronic;
 [XmlIgnore] public int[] Order{get{return custom.Length>0?custom:Forms[form];}}
 public bool Enabled(int lane){return !(!IsAudio(lane)?mute[NoteIndex(lane)]:audioMute[lane-4]);}
 public int Level(int lane){return !IsAudio(lane)?volume[NoteIndex(lane)]:audioLevel[lane-4];}
 public int Pan(int lane){return !IsAudio(lane)?pan[NoteIndex(lane)]:audioPan[lane-4];}
 public bool Content(int q,int lane){return !IsAudio(lane)?parts[q].Row(lane).Count>0:parts[q].clips[lane-4].pcm.Length>0;}
 public int Tick(int t,int unit){return t*unit+(t%2==0?0:unit*swing/100);}
 public static int NextPatch(int p){int next=(p+1)%Sounds.Length;return next==7?8:next;}

 public Song Copy(){
  Song s=(Song)MemberwiseClone();s.parts=parts.Select(p=>p.Copy()).ToArray();
  s.send=(int[])send.Clone();s.duck=(int[])duck.Clone();s.rack=rack.Select(r=>r.Copy()).ToArray();s.custom=(int[])custom.Clone();s.audioLevel=(int[])audioLevel.Clone();s.audioPan=(int[])audioPan.Clone();s.audioMute=(bool[])audioMute.Clone();
  s.patch=(int[])patch.Clone();s.volume=(int[])volume.Clone();s.mute=(bool[])mute.Clone();s.pan=(int[])pan.Clone();return s;
 }
 public string KeyName{get{return Pitch.Names[tonic]+(mode==1?" minor":" major");}}
 public static int Clamp(int x,int min,int max){return Math.Min(max,Math.Max(min,x));}
 // Explicit vocabulary with independent controls for tempo, timbre, density and space.
 public int Interpret(){
  string desc=prompt.ToLowerInvariant();int found=0;
  Func<string,bool> has=p=>{bool m=Regex.IsMatch(desc,@"\b(?:"+p+@")\b");if(m)found++;return m;};
  if(has("slow|relaxed|ballad|calm"))tempo=70;
  if(has("pop|upbeat|bouncy"))tempo=104;
  if(has("fast|energetic|dance"))tempo=126;
  Match tm=Regex.Match(desc,@"\b(\d{2,3})\s*bpm\b");if(tm.Success){tempo=Clamp(int.Parse(tm.Groups[1].Value),50,160);found++;}
  if(has("minor|sad|lonely|nostalgic|melancholy|dark|heartbreak|emotional"))mode=1;
  if(has("major|hopeful|happy|joyful|cheerful"))mode=0;
  var key=Regex.Match(desc,@"\b([a-g])([#♯b]?)\s+(major|minor)\b");
  if(key.Success){tonic=(Array.IndexOf(Pitch.Names,key.Groups[1].Value.ToUpperInvariant())+(key.Groups[2].Value==""?0:key.Groups[2].Value=="b"?-1:1)+12)%12;mode=key.Groups[3].Value=="minor"?1:0;}
  if(has("warm|soft|dark|mellow|lo-fi|lofi|muted|intimate"))light=25;
  if(has("bright|clear|sparkly|shiny|crisp"))light=85;
  if(has("dreamy|floating|echo|space|spacious|reverb|ambient|cinematic|ethereal"))space=78;
  if(has("dry|close|intimate|no reverb"))space=0;
  if(has("sparse|light|gentle|minimal|quiet|soft drums"))density=0;
  if(has("steady|groove|normal"))density=1;
  if(has("busy|punchy|driving|big|energetic|heavy"))density=2;
  string[] patchWords={"felt keys|piano|felt|keys","nylon pluck|guitar|nylon|acoustic|fingerstyle|plucked|pluck","glass bell|bell|bells|glass|chime|music box","air pad|pad|synth|cloud|atmospheric","warm electric|rhodes|electric piano|electric keys","flute|whistle|bansuri","round bass","","reed organ|organ","velvet brass|brass","bow strings|strings","fm tine|fm","sub pulse","soft mallet|mallet","hollow lead|hollow","sunrise pad|sunrise","tape keys","vocal air"};
  int earliest=int.MaxValue,firstBacking=int.MaxValue;
  for(int i=0;i<patchWords.Length;i++){
   if(i==7)continue;
   foreach(Match m in Regex.Matches(desc,@"\b("+patchWords[i]+@")\b")){
    found++;
    bool backing=Regex.IsMatch(desc.Substring(m.Index+m.Length),@"^\s+(chords|backing|harmony)\b");
    if(backing){if(m.Index<firstBacking){patch[1]=i;firstBacking=m.Index;}}
    else if(m.Index<earliest){patch[0]=i;earliest=m.Index;}
   }
  }
  if(has("full band|full mix"))drums=bass=keys=true;
  if(has("drums|beat|percussion|rhythm"))drums=!has("(?:no|without|remove) (?:the )?(drums|beat|percussion|rhythm)");
  if(has("bass"))bass=!has("(?:no|without|remove) (?:the )?bass");
  if(has("chords|harmony|backing"))keys=!has("(?:no|without|remove) (?:the )?(chords|harmony|backing)");
  if(has("solo|melody only"))drums=bass=keys=false;

  return found;
 }
 int Degree(int d){int[] scale=mode==0?new[]{0,2,4,5,7,9,11}:new[]{0,2,3,5,7,8,10};return tonic+scale[(d+70)%7]+12*(int)Math.Floor(d/7.0);}
 int Base{get{return tonic<7?60:48;}}
 public void FitKey(List<Hit> notes){
  if(notes.Count==0||Regex.IsMatch(prompt,@"(?i)\b[a-g][#♯b]?\s+(major|minor)\b"))return;
  int chosen=tonic,best=-100000;int chosenMode=mode;bool explicitMode=Regex.IsMatch(prompt,@"(?i)\b(minor|major|sad|happy|hopeful|dark|lonely)\b");
  int initialMode=mode;for(int m=0;m<2;m++){if(explicitMode&&initialMode!=m)continue;mode=m;
  for(int j=0;j<12;j++){
   tonic=j;var pcs=Enumerable.Range(0,7).Select(d=>Degree(d)%12).ToArray();
   int score=notes.Sum(n=>n.len*(pcs.Contains(n.key%12)?4:-5)+(n.key%12==j?2:0))+(notes.Last().key%12==j?4:0);
   score+=notes.Sum(n=>(n.key%12==j?3:n.key%12==Degree(2)%12?2:n.key%12==Degree(4)%12?1:0)*n.len);
   if(score>best){best=score;chosen=j;chosenMode=m;}
  }}tonic=chosen;mode=chosenMode;
 }
 public void Compose(int section,bool replace){
  var part=parts[section];var tune=part.lanes[0];var rng=new Random(seed*37+section*233);
  if(replace){
   tune.Clear();int d=section==1?4:0;int[] rhythm=new int[6];
   for(int j=0;j<6;j++)rhythm[j]=rng.Next(1,5)<3?2:4;
   int initial=d;int[] contour=new int[8];for(int i=0;i<contour.Length;i++)contour[i]=rng.Next(-2,3);
   for(int b=0;b<4;b++){
    if(b==2)d=initial;
    for(int step=0,k=0;step<16;k++){
     int len=Math.Min(16-step,rhythm[k%6]);if(density==0&&step%4==0)len=4;
     if(b==3&&step>=12){d=0;len=16-step;}
     if(step==0||rng.NextDouble()>.18)tune.Add(new Hit(16*b+step,Base+Degree(d),len,step%4==0?95:77));
     int jump=(b==0||b==2)?contour[k%8]:rng.Next(-2,3);
     if(jump==0)jump=d>=3?-1:1;
     d=Clamp(d+jump,-2,section==1?8:5);step+=len;
    }
   }
  }
  for(int i=1;i<4;i++)part.lanes[i].Clear();
  int prev=-1;
  for(int bar=0;bar<4;bar++){
   int t=bar*16,best=-9999,choice=0;
   for(int d=0;d<7;d++){
    int[] pcs=new[]{Degree(d)%12,Degree(d+2)%12,Degree(d+4)%12};
    int score=(d==prev?-4:0)+(d==0?3:0)+(d==0&&bar==3?7:0)+rng.Next(0,4);
    if((mode==0&&d==6)||(mode==1&&d==1))score-=13;
    foreach(Hit n in tune.Where(n=>n.at<t+16&&n.at+n.len>t)){
     int dur=Math.Min(t+16,n.at+n.len)-Math.Max(t,n.at);
     score+=(pcs.Contains(n.key%12)?2:-1)*dur;
    }
    if(score>best){best=score;choice=d;}
   }
   prev=choice;int root=36+Degree(choice)%12;
   if(keys)for(int k=0;k<3;k++){
    int pitch=48+Degree(choice+2*k)%12;if(pitch<51)pitch+=12;
    if(density==2)for(int j=0;j<2;j++)part.lanes[1].Add(new Hit(t+j*8,pitch,7,74));
    else part.lanes[1].Add(new Hit(t,pitch,15,75));
   }
   if(bass){part.lanes[2].Add(new Hit(t,root,density==0?14:7,91));
    if(density>0)part.lanes[2].Add(new Hit(t+8,root,6,78));}
   if(drums)for(int j=0;j<16;j++){
    if(j==0||j==8||(density==2&&j==11))part.lanes[3].Add(new Hit(t+j,36,1,105));
    if(j==4||j==12)part.lanes[3].Add(new Hit(t+j,38,1,density==0?54:89));
    if(j%(density==0?4:2)==0)part.lanes[3].Add(new Hit(t+j,42,1,j%4==0?57:40));
   }
  }
 }
 public void Extend(int origin){
  // Derive variations only from the current user's motif. Retain the source take.
  for(int i=0;i<3;i++)if(i!=origin){
   var melody=parts[i].lanes[0];melody.Clear();
   foreach(Hit n in parts[origin].lanes[0]){
    if(i==2&&n.at%4!=0)continue;
    int lift=i==1&&n.at>=32?12:i==2?-12:0;
    melody.Add(new Hit(n.at,Clamp(n.key+lift,24,96),n.len,Clamp(n.vel+(i==1?8:-8),15,120)));
   }
   int old=density;density=i==1?2:i==2?0:1;Compose(i,melody.Count==0);density=old;
  }
 }
 public static List<Hit> Extract(List<double> frames,int tempo){return Hum.Decode(frames,tempo);}
 public void Write(Stream file){if(parts.Any(p=>p.lanes.Any(r=>r.Count>512)))throw new InvalidDataException("Keep each track within 512 notes per section.");new XmlSerializer(typeof(Song)).Serialize(file,this);}
 public static Song Read(Stream file){
  using(var r=XmlReader.Create(file,new XmlReaderSettings{DtdProcessing=DtdProcessing.Prohibit,XmlResolver=null,MaxCharactersInDocument=225000000})){
   Song s=(Song)new XmlSerializer(typeof(Song)).Deserialize(r);
   if(s.parts.Length==3)s.parts=s.parts.Concat(Enumerable.Range(0,5).Select(i=>new Scene())).ToArray();
   s.Upgrade();s.ValidateVocal();
   if(s.parts.Length!=8||s.form<0||s.form>=Forms.Length||s.tempo<50||s.tempo>160||s.patch.Length!=8||s.patch.Any(n=>n<0||n>=Sounds.Length)||s.volume.Length!=8||s.pan.Length!=8||s.mute.Length!=8||s.tonic<0||s.tonic>11||s.mode<0||s.mode>1||s.light<0||s.light>100||s.space<0||s.space>100||s.density<0||s.density>2||s.prompt.Length>500||s.volume.Any(n=>n<0||n>100)||s.pan.Any(n=>n< -100||n>100))throw new InvalidDataException();
   if(s.rack.Length!=12||s.custom.Length>20||s.custom.Any(q=>q<0||q>=8)||s.audioLevel.Length!=4||s.audioPan.Length!=4||s.audioMute.Length!=4||s.audioLevel.Any(x=>x<0||x>100)||s.audioPan.Any(x=>x< -100||x>100)||s.swing<0||s.swing>50||s.master<0||s.master>120)throw new InvalidDataException();
   foreach(var fx in s.rack)fx.Validate();
   foreach(Scene part in s.parts){
    if(part.older.Length>3||part.older.Any(t=>t.pcm.Length>2100000||t.pcm.Length%2!=0||t.bpm<50||t.bpm>160))throw new InvalidDataException();part.feel.Validate();if(part.clips.Length!=4)throw new InvalidDataException();
    foreach(var clip in part.clips)clip.Validate();
    if(part.lanes.Length!=8||part.take.Length>2100000||part.take.Length%2!=0||part.words.Length>16000)throw new InvalidDataException();
    foreach(var row in part.lanes)if(row.Count>512||row.Any(n=>n.curve==null||n.curve.Length>1200||Math.Abs((long)n.on)>4000||Math.Abs((long)n.off)>4000||n.key<0||n.key>127||n.at<0||n.at>63||n.len<1||n.len>64-n.at||n.vel<1||n.vel>127))throw new InvalidDataException();
   }
   return s;
  }
 }
}

partial class Render {
 const int rate=48000;
 static readonly double[] sine=Enumerable.Range(0,65536).Select(i=>Math.Sin(2*Math.PI*i/65536)).ToArray();
 static double Sin(double phase){return sine[((int)((long)phase&65535))];}
 public static byte[] Wave(byte[] data,int hz,int channels){
  using(var ms=new MemoryStream())using(var w=new BinaryWriter(ms)){
   w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+data.Length);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
   w.Write(16);w.Write((short)1);w.Write((short)channels);w.Write(hz);w.Write(hz*channels*2);w.Write((short)(channels*2));w.Write((short)16);
   w.Write(Encoding.ASCII.GetBytes("data"));w.Write(data.Length);w.Write(data);return ms.ToArray();}
 }
 static byte[] BouncePcm(Song s,int[] order,int solo,bool hi,bool full){
  int unit=(int)Math.Round(15.0*rate/s.tempo),frames=unit*64*order.Length;
  int size=unit*64;
  int stride=hi?6:4;double detector=0;byte[] pcm=new byte[44+frames*stride];
  Buffer.BlockCopy(Wave(new byte[0],rate,2),0,pcm,0,44);
  Buffer.BlockCopy(BitConverter.GetBytes(pcm.Length-8),0,pcm,4,4);
  Buffer.BlockCopy(BitConverter.GetBytes(pcm.Length-44),0,pcm,40,4);
  if(hi){pcm[34]=24;pcm[32]=6;Buffer.BlockCopy(BitConverter.GetBytes(48000*6),0,pcm,28,4);}
  var cache=new Dictionary<int,float[][]>();
  bool include=solo==12||solo<0&&!s.vocalMute&&full;
  float[] vocal=include&&s.HasVocal()?PrepareVocal(s,frames,unit):null;
  double vl=s.vocalGain*.009*Math.Sqrt((100-s.vocalPan)*.005),vr=s.vocalGain*.009*Math.Sqrt((100+s.vocalPan)*.005);
  bool follow=s.keySource==12&&full&&s.HasVocal()&&!s.vocalMute&&s.vocalGain>0&&s.duck.Any(n=>n>0);
  float[] trigger=follow?vocal??PrepareVocal(s,frames,unit):null;
  if(follow){
   trigger=(float[])trigger.Clone();double env=0;
   for(int j=0;j<frames;j++){double v=Math.Min(1,Math.Abs(trigger[j])*10);env+=(v-env)*(v>env?.008:.00016);trigger[j]=(float)env;}
  }
  float[][] previous=null;
  for(int z=0;z<order.Length;z++){
   int q=order[z];float[][] block;
   if(follow){
    var slice=new float[unit*80];Array.Copy(trigger,z*size,slice,0,Math.Min(slice.Length,frames-z*size));
    block=Block(s,q,unit,solo,slice);
   }else if(!cache.TryGetValue(q,out block)){block=Block(s,q,unit,solo);cache[q]=block;}
   double master=s.master/85.0;
   for(int j=0;j<size;j++){
    bool overlap=previous!=null&&j<previous[0].Length-size;
    double l=block[0][j]+(overlap?previous[0][size+j]:0),r=block[1][j]+(overlap?previous[1][size+j]:0);
    int index=z*size+j,pos=44+stride*index;
    if(vocal!=null){l+=vocal[index]*vl;r+=vocal[index]*vr;}
    if(s.width!=100||s.mono){
     double mid=.5*(l+r),side=s.mono?0:.005*(l-r)*s.width;
     l=mid+side;r=mid-side;
    }
    if(s.glue>0){
     double v=Math.Max(Math.Abs(l),Math.Abs(r));detector+=(v-detector)*(v>detector?.002:.00018);
     double g=1/(1+Math.Max(0,detector-.25)*s.glue*.022);
     l*=g;r*=g;
    }
    double fade=26200*Math.Min(1,Math.Min(index/144.0,(frames-1-index)/720.0));
    if(hi){Write24(pcm,pos,fade/32768*Math.Tanh(l*master));Write24(pcm,pos+3,fade/32768*Math.Tanh(r*master));continue;}
    short a=(short)(fade*Math.Tanh(l*master)),b=(short)(fade*Math.Tanh(r*master));
    pcm[pos]=(byte)a;pcm[pos+1]=(byte)(a>>8);pcm[pos+2]=(byte)b;pcm[pos+3]=(byte)(b>>8);
   }
   previous=block;
  }
  return pcm;
 }
 static float[][] Block(Song s,int q,int unit,int solo,float[] vocalKey=null){
  Feel feel=s.parts[q].feel;int frames=unit*80;float[] left=new float[frames],right=new float[frames];
  float[] key=vocalKey??KeyEnvelope(s,q,unit,frames),wet=s.send.Any(n=>n>0)?new float[frames]:null;
  for(int lane=0;lane<12;lane++){
   if((solo<0?!s.Enabled(lane):solo!=lane)||!s.Content(q,lane)||s.Level(lane)==0)continue;
   float[] x=new float[frames];Random rng=new Random(17+lane);
   if(Song.IsAudio(lane))s.parts[q].clips[lane-4].Mix(x,unit);
   else{
   int patch=s.patch[Song.NoteIndex(lane)];
   foreach(Hit n in s.parts[q].Row(lane)){
    var expressive=lane==0?feel:null;
    int start=Hum.Point(n,false,unit,s,expressive),length=Math.Max(96,Hum.Point(n,true,unit,s,expressive)-start);
    
    int tone=Song.Clamp(n.key+(lane==0?12*feel.octave:0),0,127);
    double phase=0,incNow=0,step=0;bool bend=lane==0&&n.curve.Length>0&&feel.pitch<100;
    double inc=Pitch.Hz(tone)*65536/rate,bright=.1+.008*s.light;
    int release=2*(patch==3?8400:patch==5?2700:patch==6?1250:4000);
    int attack=2*(patch==3?2800:patch==5?880:patch==7?45:145);
    if(patch==9||patch==10||patch==15||patch==17){attack=4400;release=14200;}
    int count=Math.Min(frames-start,patch==7?16000:length+release);
    double fall=patch==0?2.2:patch==1?4.2:patch==2?3.3:patch==3?.32:patch==4?1.7:patch==5?.46:1.3;
    if(patch>=8)fall=patch==13?6:patch==11||patch==16?2.4:.28;
    double decay=Math.Exp(-fall/rate),env=n.vel/110.0;
    for(int j=0;j<count;j++){
     double p=inc*j,t=(double)j/rate,y;
     if(bend){
      if(j%128==0){if(j==0)incNow=inc*Hum.Bend(n,0,feel.pitch);step=(inc*Hum.Bend(n,(j+128.0)/length,feel.pitch)-incNow)/128;}
      p=phase;phase+=incNow;incNow+=step;
     }
     switch(patch){
      case 0:y=.82*Sin(p)+bright*(.44*Sin(2.001*p)+.21*Sin(3.006*p)+.12*Sin(4.01*p));break;
      case 1:y=Sin(p)+bright*(.58*Sin(2*p)+.3*Sin(3*p)+.16*Sin(5*p))*(1.0/(1+9*t));break;
      case 2:y=.73*Sin(p)+bright*(.56*Sin(2.76*p)+.22*Sin(5.402*p));break;
      case 3:y=.44*Sin(p)+.35*Sin(p*1.003)+.31*Sin(p*.996)+bright*.24*Sin(p*2);break;
      case 4:y=.94*Sin(p+bright*7200*Sin(p*2)/(1+4*t));break;
      case 5:y=.88*Sin(p+1700*Sin(t*327680))+.14*bright*Sin(p*2);break;
      case 6:y=Sin(p)+bright*.34*Sin(p*2);break;
      case 8:y=.64*Sin(p)+.31*Sin(2*p)+bright*(.36*Sin(3*p)+.22*Sin(4*p))+.16*Sin(.5*p);break;
      case 9:y=.78*Sin(p+bright*13500*Sin(p)/(1+t))+.17*Sin(p*1.005);break;
      case 10:y=.34*(Sin(p)+Sin(1.005*p)+Sin(.994*p))+bright*(.23*Sin(2*p)+.18*Sin(3.01*p)+.12*Sin(4.005*p));break;
      case 11:y=.87*Sin(p+17000*bright*Sin(3.01*p)/(1+10*t))+.15*Sin(2*p);break;
      case 12:y=.69*Sin(p)+.36*Sin(.5*p)+.24*bright*Sin(3*p);break;
      case 13:y=.86*Sin(p)+.43*bright*Sin(4.12*p)/(1+17*t);break;
      case 14:y=.83*Sin(p)+bright*(.32*Sin(3*p)+.18*Sin(5*p)+.09*Sin(7*p));break;
      case 15:y=.42*Sin(p)+.33*Sin(.997*p)+.24*Sin(2.006*p)+.2*bright*Sin(3*p+1800*Sin(65536*t));break;
      case 16:y=.72*Sin(p+1600*Sin(65536*t*3))+.32*Sin(p*1.004)+bright*.21*Sin(2*p);break;
      case 17:y=.69*Sin(p+1050*Sin(65536*t*5))+.23*Sin(p*2.002)+bright*.22*Sin(p*3.98);break;
      default:double noise=rng.NextDouble()*2-1;
       if(s.electronic){y=n.key==36?1.18*Sin(46*t*65536+78000*(1-Math.Exp(-70*t)))*Math.Exp(-11*t):n.key==38?(.48*noise+.65*Sin(207*t*65536))*Math.Exp(-18*t):(.6*noise+.4*Sin(5611*t*65536))*Math.Exp(-56*t);break;}
       y=n.key==36?1.25*Sin(54*t*65536+90000*(1-Math.Exp(-44*t)))*Math.Exp(-16*t):n.key==38?(.8*noise+.3*Sin(181*t*65536))*Math.Exp(-24*t):noise*Math.Exp(-79*t);break;
     }
     double v=y*env*Math.Min(1,(double)j/attack)*Math.Min(1,(count-j)/(double)release);
     env*=decay;x[start+j]+=(float)v;
    }
    if(lane==0&&feel.harmony>0){
     double stepH=Pitch.Hz(Song.Clamp(feel.Companion(tone,s),0,127))*65536/rate;
     int offset=feel.harmony==3?1056:0;
     for(int j=0;j<count&&start+j+offset<frames;j++){
      double p=stepH*j+(feel.harmony==3?4800*Sin(j*5.8):0);
      x[start+j+offset]+=(float)((.32*Sin(p)+.08*Sin(2*p))*n.vel/110.0*Math.Min(1,j/1250.0)*Math.Min(1,(count-j)/4000.0));
     }
    }
   }}
   if(Song.IsAudio(lane)&&(feel.noise>0||feel.air>0))Vault.Clean(x,feel.noise,feel.air);
   var strip=s.rack[lane];
   if(feel.space!=0){strip=strip.Copy();foreach(int k in new[]{10,11})strip.fx[k]=Song.Clamp(strip.fx[k]+feel.space/2,0,100);}
   strip.Apply(x,unit);
   double pan=s.Pan(lane)*.01,gain=s.Level(lane)*(!Song.IsAudio(lane)?.0042:.009)*(1+feel.energy*(lane==0?.004:.009)),l=gain*Math.Sqrt((1-pan)*.5),r=gain*Math.Sqrt((1+pan)*.5);
   for(int j=0;j<frames;j++){double v=x[j];if(key!=null&&s.keySource!=lane)v*=1-key[j]*s.duck[lane]*.009;if(wet!=null)wet[j]+=(float)(v*gain*s.send[lane]*.01);left[j]+=(float)(v*l);right[j]+=(float)(v*r);}
  }
  ReturnBus(wet,left,right,s.returnLevel);
  int delay=unit*3;int echo=Song.Clamp(s.space+feel.space,0,100);
  for(int j=0;j<frames;j++){
   if(j>=delay){left[j]+=right[j-delay]*echo*.0043f;right[j]+=left[j-delay]*echo*.0039f;}
   if(frames-1-j<960){float fade=(frames-1-j)/960f;left[j]*=fade;right[j]*=fade;}
  }
  return new[]{left,right};
 }
 static void Big(Stream f,int value,int size){for(int i=size-1;i>=0;i--)f.WriteByte((byte)(value>>(8*i)));}
 static void Var(Stream f,int n){if(n>=16384)f.WriteByte((byte)(128|(n>>14)));if(n>=128)f.WriteByte((byte)(128|(n>>7)));f.WriteByte((byte)(n&127));}
 static void Put(Stream f,params byte[] b){f.Write(b,0,b.Length);}
 public static byte[] Midi(Song s,int[] order){
  using(var m=new MemoryStream()){
   Put(m,Encoding.ASCII.GetBytes("MThd"));Big(m,6,4);Big(m,1,2);var lanes=Song.NoteIds.Where(i=>i<4||order.Any(q=>s.Content(q,i))).ToArray();Big(m,1+lanes.Length,2);Big(m,480,2);
   foreach(int lane in new[]{-1}.Concat(lanes))using(var tr=new MemoryStream()){
    int tick=0;
    if(lane==-1){Put(tr,0,255,81,3);Big(tr,60000000/s.tempo,3);Put(tr,0,255,88,4,4,2,24,8);
     for(int j=0;j<order.Length;j++){int pos=j*64*120;Var(tr,pos-tick);tick=pos;byte[] tag=Encoding.ASCII.GetBytes(Song.Sections[order[j]]);Put(tr,255,6,(byte)tag.Length);Put(tr,tag);}
    }
    else{
     byte channel=(byte)(lane==3?9:Song.NoteIndex(lane));byte[] title=Encoding.ASCII.GetBytes(Song.Tracks[lane]);
     Put(tr,0,255,3,(byte)title.Length);Put(tr,title);
     if(lane!=3)Put(tr,0,(byte)(192+channel),new byte[]{0,24,10,89,4,73,33,0,19,61,48,5,38,12,80,91,2,54}[s.patch[Song.NoteIndex(lane)]]);
     Put(tr,0,(byte)(176+channel),7,(byte)(s.Level(lane)*127/100),0,(byte)(176+channel),10,(byte)((s.Pan(lane)+100)*127/200));
     List<Tuple<int,int,int>> ev=new List<Tuple<int,int,int>>();
     for(int j=0;j<order.Length;j++)foreach(Hit n in s.parts[order[j]].Row(lane)){
      var feel=lane==0?s.parts[order[j]].feel:null;
      int t=j*64*120+Hum.Point(n,false,120,s,feel),end=Math.Max(t+1,j*64*120+Hum.Point(n,true,120,s,feel));
      int note=Song.Clamp(n.key+(feel==null?0:12*feel.octave),0,127);
      ev.Add(Tuple.Create(t,note,n.vel));ev.Add(Tuple.Create(end,note,0));}
     foreach(var e in ev.OrderBy(a=>a.Item1).ThenBy(a=>a.Item3)){
      Var(tr,e.Item1-tick);tick=e.Item1;Put(tr,(byte)(144+channel),(byte)e.Item2,(byte)e.Item3);
     }
    }
    Var(tr,order.Length*64*120-tick);Put(tr,255,47,0);Put(m,Encoding.ASCII.GetBytes("MTrk"));Big(m,(int)tr.Length,4);Put(m,tr.ToArray());
   }return m.ToArray();
  }
 }
}
