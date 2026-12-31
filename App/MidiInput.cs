using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Collections.Generic;
using Microsoft.Win32;

class MidiInput {
 public class Voice {
  public int track,channel;
  public string name="";
  public List<Hit> notes=new List<Hit>();
  public override string ToString(){return "Track "+(track+1)+"   "+name+"   /   Ch "+(channel+1)+"   /   "+notes.Count+" notes";}
 }
 public List<Voice> voices=new List<Voice>();
 public int bpm;
 int step,end,ppq;
 byte[] bytes;
 int Read(int size){
  if(step+size>end)throw new InvalidDataException("Incomplete MIDI data.");
  int v=0;while(size-->0)v=(v<<8)|bytes[step++];return v;
 }
 void Skip(int n){if(n<0||n>end-step)throw new InvalidDataException("Invalid MIDI event length.");step+=n;}
 int Variable(){
  int n=0;
  for(int i=0;i<4;i++){int v=Read(1);n=n*128+(v&127);if(v<128)return n;}
  throw new InvalidDataException("Invalid MIDI time or length.");
 }
 public MidiInput(byte[] source){
  bytes=source;end=bytes.Length;
  if(end>8388608||Read(4)!=0x4d546864)throw new InvalidDataException("Select a standard MIDI file under 8 MB.");
  int header=Read(4),format=Read(2),tracks=Read(2);ppq=Read(2);
  if(header<6||format>1||tracks<1||tracks>256||ppq<1||ppq>=32768)throw new InvalidDataException("Use MIDI format 0 or 1 with beat-based timing.");
  Skip(header-6);
  int events=0;
  for(int t=0;t<tracks;t++){
   if(Read(4)!=0x4d54726b)throw new InvalidDataException("Expected MIDI track.");
   int length=Read(4);if(length<0||length>end-step)throw new InvalidDataException("Invalid track size.");
   end=step+length;int status=0;long time=0;string label="";
   var held=new Dictionary<int,Tuple<int,int>>();
   var channels=new Dictionary<int,Voice>();
   while(step<end){
    if(++events>300000)throw new InvalidDataException("Too many MIDI events.");
    time+=Variable();if(time>ppq*160000L)throw new InvalidDataException("MIDI song too long.");
    int pos=(int)Math.Round(time*4.0/ppq),b=Read(1);
    if(b>=128)status=b;else{if(status<128||status>239)throw new InvalidDataException("No running status.");step--;}
    if(status==255){
     int tag=Read(1),size=Variable();
     if(size>end-step)throw new InvalidDataException("Invalid meta event.");
     if(tag==3)label=Encoding.UTF8.GetString(bytes,step,Math.Min(size,44)).Trim();
     if(tag==81&&size==3&&bpm==0){int speed=Read(3);if(speed>0)bpm=(int)Math.Round(60000000.0/speed);continue;}
     Skip(size);if(tag==47)break;continue;
    }
    if(status==240||status==247){Skip(Variable());continue;}
    if(status>=240)throw new InvalidDataException("Unknown MIDI message.");
    int channel=status&15,kind=status>>4,k=Read(1),velocity=kind==12||kind==13?0:Read(1);
    if(k>127||velocity>127)throw new InvalidDataException("Invalid data byte.");
    if(kind!=8&&kind!=9)continue;
    int id=channel*128+k;Tuple<int,int> on;
    if(held.TryGetValue(id,out on)){
     Voice voice;
     if(!channels.TryGetValue(channel,out voice)){
      voice=new Voice{track=t,channel=channel,name=label};channels[channel]=voice;voices.Add(voice);
     }
     voice.notes.Add(new Hit{key=k,at=on.Item1,len=Math.Max(1,pos-on.Item1),vel=on.Item2});held.Remove(id);
    }
    if(kind==9&&velocity>0)held[id]=Tuple.Create(pos,velocity);
   }
   step=end;end=bytes.Length;
  }
  if(voices.Count==0)throw new InvalidDataException("No complete MIDI notes found.");
 }
 public List<Hit> Slice(int index,int block,bool drums){
  int first=64*block;
  return voices[index].notes.Where(n=>n.at<first+64&&n.at+n.len>first&&(!drums||Song.Kit.Contains(n.key))).OrderBy(n=>n.at)
    .Select(n=>new Hit(Math.Max(0,n.at-first),n.key,n.len-Math.Max(0,first-n.at),n.vel)).ToList();
 }
}
partial class Studio {
 void ImportMidi(){
  var picker=new OpenFileDialog{Filter="Standard MIDI|*.mid;*.midi"};
  if(picker.ShowDialog(this)!=true)return;
  try{
   if(new FileInfo(picker.FileName).Length>8388608)throw new InvalidDataException("Choose a file under 8 MB.");
   var f=new MidiInput(File.ReadAllBytes(picker.FileName));MidiPanel(f,0,0,f.voices[0].channel==9?3:8);
  }catch(Exception ex){MessageBox.Show(this,ex.Message,"MIDI import");}
 }
 void MidiPanel(MidiInput file,int index,int block,int lane){
  var d=Dialog("Import MIDI   /   "+Song.Sections[section],594);var voice=file.voices[index];
  var row=file.Slice(index,block,lane==3);
  T(d,"Choose one track and a four-bar range. Svara fits the notes to a sixteenth-note grid at the project tempo. Drums use keys 36, 38 and 42.",31,78,590,81,16,dim);
  var source=At(d,new ComboBox{ItemsSource=file.voices,SelectedIndex=index,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},31,169,592,45);
  source.SelectionChanged+=delegate{if(source.SelectedIndex>=0)MidiPanel(file,source.SelectedIndex,0,file.voices[source.SelectedIndex].channel==9?3:lane==3?8:lane);};
  int max=voice.notes.Max(n=>n.at+n.len-1)/64;
  var blockList=At(d,new ComboBox{ItemsSource=Enumerable.Range(0,max+1).Select(i=>"Bars "+(i*4+1)+" - "+(i*4+4)).ToArray(),SelectedIndex=block,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},31,232,279,45);
  blockList.SelectionChanged+=delegate{if(blockList.SelectedIndex>=0)MidiPanel(file,index,blockList.SelectedIndex,lane);};
  var dest=At(d,new ComboBox{ItemsSource=Song.NoteIds.Select(i=>"Into "+Song.Tracks[i]).ToArray(),SelectedIndex=Array.IndexOf(Song.NoteIds,lane),FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},330,232,293,45);
  dest.SelectionChanged+=delegate{if(dest.SelectedIndex>=0)MidiPanel(file,index,block,Song.NoteIds[dest.SelectedIndex]);};
  T(d,"File   "+(file.bpm==0?"unspecified":file.bpm+" bpm")+"      /      Project   "+song.tempo+" bpm      /      "+row.Count+" usable notes",31,301,590,36,17,mint,true);
  T(d,string.Join("   ",row.Take(16).Select(n=>Pitch.Name(n.key))),31,350,587,65,17,ink);
  T(d,row.Count>512?"Too many notes. Choose a less dense source.":row.Count==0?"Choose another range or destination.":"Replace "+Part.Row(lane).Count+" current notes on "+Song.Tracks[lane]+". Other tracks stay unchanged. Undo restores this part.",31,426,591,67,16,peach);
  Btn(d,"Cancel",31,509,199,52,ClosePanel);
  if(row.Count>0&&row.Count<=512)Btn(d,"Import into "+Song.Tracks[lane],243,509,380,52,()=>{Mark();Part.lanes[Song.NoteIndex(lane)]=row;Draw();Desk(4);},mint,dark);
 }
}
