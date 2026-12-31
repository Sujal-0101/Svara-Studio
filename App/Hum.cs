using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;

public class Feel {
 public int timing=30,pitch=65,octave=0,energy=0,noise=0,space=0,harmony=0,air=0;
 public int pulse;
 public string vibe="";
 public Feel Copy(){return (Feel)MemberwiseClone();}
 public void Validate(){
  if(new[]{timing,pitch,noise,air}.Any(x=>x<0||x>100)||octave< -2||octave>2||energy< -60||energy>60||space< -100||space>100||harmony<0||harmony>3||vibe.Length>50||pulse<0||pulse>160)throw new InvalidDataException();
 }
 public int Companion(int key,Song s){
  if(harmony==2)return key-12;
  if(harmony==3)return key;
  int[] steps=s.mode==0?new[]{0,2,4,5,7,9,11}:new[]{0,2,3,5,7,8,10};
  return key+(steps.Contains((key+4-s.tonic+12)%12)?4:3);
 }
}
static class Hum {
 // Decode a stable note path across a voiced phrase. Very brief pitch slips
 // and octave flips cost less as outliers than as new note boundaries.
 public static List<Hit> Decode(List<double> hz,int tempo,int mode=0){
  int n=hz.Count;var result=new List<Hit>();if(n==0)return result;
  var f=hz.Select(h=>h>=58&&h<=1200?Pitch.Number(h):0).ToArray();
  for(int i=1;i<n-1;i++)if(f[i]==0&&f[i-1]>0&&f[i+1]>0&&Math.Abs(f[i-1]-f[i+1])<1)f[i]=(f[i-1]+f[i+1])*.5;
  int left=0;
  while(left<n){
   if(f[left]==0){left++;continue;}
   int end=left+1;while(end<n&&f[end]>0)end++;
   if(end-left>=4)Phrase(f,left,end,tempo,result,mode);
   left=end;
  }
  return result;
 }
 static void Phrase(double[] f,int left,int end,int tempo,List<Hit> row,int mode){
  int count=end-left;int[] labels=new int[count];int[,] previous=new int[count,97];
  double[] last=new double[97],next=new double[97];
  int best=35;
  for(int t=0;t<count;t++){
   int winner=35;
   for(int k=35;k<=96;k++){
    double raw=f[left+t]-k,delta=Math.Abs(raw);
    double loss=Math.Min(2.4,raw*raw);
    if(Math.Abs(delta-12)<.6)loss=.92;
    int source=k;double cost=last[k];
    if(t>0){
     double jump=last[best]+(Math.Abs(best-k)>=11?5.3:mode==1?6.2:mode==2?1.65:2.85);
     if(jump<cost){cost=jump;source=best;}
    }
    previous[t,k]=source;next[k]=cost+loss;if(next[k]<next[winner])winner=k;
   }
   var tmp=last;last=next;next=tmp;best=winner;
  }
  for(int t=count-1;t>=0;t--){labels[t]=best;best=previous[t,best];}
  for(int i=0;i<count;){
   int stop=i+1;while(stop<count&&labels[stop]==labels[i])stop++;
   if(stop-i>=(mode==1?6:mode==2?3:4)){
    double start=Math.Max(0,(left+i-1)*tempo/750.0),finish=Math.Min(64,(left+stop-1)*tempo/750.0);
    if(start>=64)break;
    int tick=Song.Clamp((int)Math.Round(start),0,63),tail=Song.Clamp((int)Math.Round(finish),tick+1,64);
    var h=new Hit(tick,labels[i],tail-tick);
    h.on=(int)Math.Round((start-tick)*1000);h.off=(int)Math.Round((finish-tail)*1000);
    h.curve=new byte[stop-i];double smooth=0;
    for(int j=i;j<stop;j++){
     double cents=(f[left+j]-h.key)*100;
     if(Math.Abs(cents)>122)cents=smooth;
     smooth=.42*smooth+.58*cents;h.curve[j-i]=(byte)(127+(int)Math.Round(smooth));
    }
    if(row.Count>0){
     Hit prev=row.Last();
     if(prev.at==tick&&tick<63){h.at++;h.on-=1000;h.len=Math.Max(1,tail-h.at);h.off=(int)Math.Round((finish-h.at-h.len)*1000);}
     if(prev.at>=h.at){if(prev.curve.Length>=h.curve.Length){i=stop;continue;}row.RemoveAt(row.Count-1);}
     else if(prev.at+prev.len>h.at){prev.off+=1000*(prev.at+prev.len-h.at);prev.len=h.at-prev.at;}
    }
    row.Add(h);
   }
   i=stop;
  }
 }
 public static int Pulse(List<Hit> notes,int tempo){
  var times=notes.Select(h=>(h.at+.001*h.on)*15/tempo).Distinct().OrderBy(x=>x).ToArray();
  if(times.Length<4)return 0;
  double best=double.MaxValue;int choice=0;
  for(int bpm=55;bpm<=155;bpm++){
   double cost=.030*Math.Abs(Math.Log(bpm/(double)tempo));
   for(int i=1;i<times.Length;i++){
    double beats=(times[i]-times[i-1])*bpm/60;
    double steps=Math.Round(2*beats)/2;
    cost+=(steps<.5?.5:Math.Abs(beats-steps)+.045*Math.Abs(1-steps))/(times.Length-1);
   }
   if(cost<best){best=cost;choice=bpm;}
  }
  return best<.155?choice:0;
 }
 public static int Point(Hit h,bool end,int unit,Song s,Feel feel){
  int grid=h.at+(end?h.len:0);
  int move=feel==null?0:(int)Math.Round((end?h.off:h.on)*.001*unit*(100-feel.timing)*.01);
  if(feel!=null&&feel.vibe=="Groovy"&&grid%2==1)move+=unit/5;
  return Song.Clamp(s.Tick(grid,unit)+move,0,unit*64-(end?0:1));
 }
 public static double Bend(Hit h,double fraction,int tune){
  if(h.curve.Length==0||tune>=100)return 1;
  double idx=Math.Max(0,Math.Min(h.curve.Length-1,fraction*(h.curve.Length-1)));
  int a=(int)idx;double cents=h.curve[a]-127+(h.curve[Math.Min(h.curve.Length-1,a+1)]-h.curve[a])*(idx-a);
  return Math.Pow(2,cents*(100-tune)/120000.0);
 }
}
