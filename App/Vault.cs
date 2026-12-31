using System;
using System.Linq;
using System.Collections.Generic;
using System.Text.RegularExpressions;

static class Vault {
 public static readonly string[] Cards={"Intimate","Anthemic","Groovy"};
 public static readonly string[] Layers={"Solo","Third","Octave","Double"};
 public static readonly string[] Glue={"Smooth","Optical","Fast FET","Bus VCA"};
 public static readonly string[] Rooms={"Studio","Plate","Hall","Spring"};
 public static readonly string[] Drives={"Soft","Tape","Tube"};
 public static void Clean(float[] x,int noise,int air){
  double env=0,low=0,treble=0,gain=1;
  for(int j=0;j<x.Length;j++){
   double v=x[j],a=Math.Abs(v);env+=(a-env)*(a>env?.045:.0006);
   double target=noise==0?1:Math.Min(1,.14+env/(.0001+noise*.00024));
   gain+=(target-gain)*(target>gain?.016:.00055);
   low+=.51*(v-low);double hiss=v-low;
   treble+=(Math.Abs(hiss)-treble)*.02;
   double atten=air*.008*Math.Max(0,Math.Min(1,treble/(env+.002)*4-.42));
   x[j]=(float)((v-atten*hiss)*gain);
  }
 }
 public static void Apply(Song s,int q,int card){
  var f=s.parts[q].feel;f.vibe=Cards[card];
  f.space=new[]{-35,38,6}[card];f.energy=new[]{-22,34,14}[card];f.harmony=new[]{0,1,3}[card];
  int density=s.density;s.density=card==0?0:2;
  try{s.Compose(q,s.parts[q].lanes[0].Count==0);}finally{s.density=density;}
 }
 public static string Plan(Song s,int q,string words){
  var p=s.parts[q];var f=p.feel;string lower=words.Trim().ToLowerInvariant();
  Func<string,bool> has=pattern=>Regex.IsMatch(lower,@"\b(?:"+pattern+@")\b");
  bool style=has("sound like|sounds like|like|in the style of|artist|era");
  var changes=new List<string>();var old=f.Copy();
  var bpm=Regex.Match(lower,@"\b(\d{2,3})\s*bpm\b");
  if(bpm.Success){int n=Song.Clamp(int.Parse(bpm.Groups[1].Value),50,160);changes.Add("Whole song tempo "+s.tempo+" to "+n);s.tempo=n;}
  bool strings=has("add strings|layer strings|string layer"),pads=has("add a pad|add pad|layer pad|pad layer"),arp=has("arpeggio|arpeggiate|add an arp");
  if(has("wider mix|wide stereo")){s.width=135;s.mono=false;changes.Add("Stereo width to 135 across the song");}
  if(has("mono mix|check mono")){s.mono=true;changes.Add("Whole mix and export to mono");}
  if(has("stereo mix")){s.mono=false;changes.Add("Whole mix and export to stereo");}
  if(has("glue the mix|bus compression|glue mix")){s.glue=36;changes.Add("Master bus compression to 36");}
  if(has("make room for my voice|duck backing|duck the band")){
   s.keySource=s.HasVocal()?12:4;foreach(int lane in new[]{0,1,2,8,9,10,11})s.duck[lane]=45;
   changes.Add((s.keySource==12?"Song vocal":"Audio A")+" ducks melody, chords, bass and extra instruments across the song at 45");
  }
  if(has("piano|flute|guitar|pad|bell|synth|organ|mallet|keys|brass|strings|bright|warm|dark|minor|major")){
   var tmp=s.Copy();tmp.prompt=Regex.Replace(lower,"add strings|layer strings|string layer|add a pad|add pad|layer pad|pad layer","");tmp.Interpret();
   if(tmp.patch[0]!=s.patch[0])changes.Add("All leads to "+Song.Sounds[tmp.patch[0]]);
   if(tmp.patch[1]!=s.patch[1])changes.Add("All chord sounds to "+Song.Sounds[tmp.patch[1]]);
   if(tmp.light!=s.light)changes.Add("Global brightness "+s.light+" to "+tmp.light);
   s.patch=tmp.patch;s.light=tmp.light;
   if(has("major|minor")){s.mode=tmp.mode;s.tonic=tmp.tonic;changes.Add("Key for new backing to "+s.KeyName);}
  }
  if(has("extend|create variations|extend my song")&&p.lanes[0].Any()){
   s.Extend(q);changes.Add("Rewrite other Verse, Chorus and Bridge notes from this section");
  }
  int card=has("intimate")?0:has("anthemic|huge lift|big lift|anthem")?1:has("groovy|funky|groove")?2:-1;
  if(has("full band|full mix"))s.drums=s.bass=s.keys=true;
  if(card>=0){
   bool blank=p.lanes[0].Count==0;Apply(s,q,card);
   changes.Add(Cards[card]+(blank?" generates a melody and backing":" keeps Melody and rebuilds backing"));
  }
  if(has("no reverb|drier|dryer|dry|close|closer|less reverb|less echo"))f.space=-80;
  if(has("spacious|dreamy|more reverb|wider|bigger room|lush|more echo"))f.space=55;
  if(has("louder|stronger|lift|bigger|powerful|more energy"))f.energy=35;
  if(has("softer|quieter|gentler|less energy"))f.energy=-30;
  if(has("tighten|tighter|fix timing|quantize|on beat"))f.timing=95;
  if(has("natural|loose|looser|keep timing"))f.timing=0;
  if(has("fix pitch|tune it|in tune|correct pitch|tune my hum"))f.pitch=100;
  if(has("keep vibrato|expressive|keep slides"))f.pitch=0;
  if(has("higher octave|octave up|up an octave"))f.octave=1;
  if(has("lower octave|octave down|down an octave"))f.octave=-1;
  if(has("original octave"))f.octave=0;
  if(has("harmony|harmonies|third"))f.harmony=1;
  if(has("octave stack"))f.harmony=2;
  if(has("double|doubled|double it"))f.harmony=3;
  if(has("solo|no harmony|no double"))f.harmony=0;
  if(has("noise|clean up|cleaner|breath|breaths"))f.noise=60;
  if(has("de-ess|sibilance|hiss|harsh|clean up"))f.air=65;
  if(has("full band|full mix")){
   if(card<0)s.Compose(q,!p.lanes[0].Any());
   changes.Add("Enable all backing generators and rebuild this section");
  }
  if(has("no drums|without drums")){p.lanes[3].Clear();changes.Add("Remove drums in this section");}
  if(has("no bass|without bass")){p.lanes[2].Clear();changes.Add("Remove bass in this section");}
  if(strings||pads||arp){
   var source=p.lanes[1].Count>0?p.lanes[1]:p.lanes[0];
   if(source.Count>0){
    foreach(int track in new[]{9,11,8}){
     if(track==9&&!strings||track==11&&!pads||track==8&&!arp)continue;
     var row=p.Row(track);row.Clear();
     if(track!=8)foreach(var note in source){var hit=note.Copy();hit.vel=Math.Max(15,hit.vel-22);row.Add(hit);}
     else for(int step=0;step<64;step+=2){
      var chord=source.Where(n=>n.at<=step&&n.at+n.len>step).Select(n=>n.key).Distinct().OrderBy(k=>k).ToArray();
      if(chord.Length>0)row.Add(new Hit(step,chord[(step/2)%chord.Length],2,step%4==0?84:62));
     }
     changes.Add("Replace "+Song.Tracks[track]+" in this section with "+(track==8?"an arpeggio":"a softer layer"));
    }
   }
  }
  int[] a={old.space,old.energy,old.timing,old.pitch,old.octave,old.noise,old.air};
  int[] b={f.space,f.energy,f.timing,f.pitch,f.octave,f.noise,f.air};
  string[] names={"Space","Energy","Grid snap","Pitch lock","Octave","Noise control","De-ess"};
  for(int i=0;i<a.Length;i++)if(a[i]!=b[i])changes.Add(names[i]+" "+a[i]+" to "+b[i]);
  if(old.harmony!=f.harmony)changes.Add("Layer "+Layers[old.harmony]+" to "+Layers[f.harmony]);
  if(changes.Count==0)return "";
  if(style)changes.Add("Only described sound traits are used");
  return string.Join("   /   ",changes);
 }
}
