using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Threading.Tasks;
using Microsoft.Win32;
partial class Studio {
 Button audioButton;
 TextBlock deviceState,peakText;
 Border peakBar;
 Canvas soundPanel;
 int[] depths={5,7,9};
 int depthSetting;
 double displayTime;
 string problem="";
 void LoadAudio(){
  a.Volume=data.ContainsKey("listeningLevel")?Math.Min(Get("listeningLevel"),100):46;
  depthSetting=data.ContainsKey("adaptiveMode")?Song.Clamp(Get("adaptiveMode"),0,2):1;
  a.Depth=depths[depthSetting];a.OutputIndex=-1;
 }
 void SoundLabel(){if(audioButton!=null)audioButton.Content="Audio   /   "+(a.Volume==0?"Muted":a.Volume+"%");}
 void UpdateSound(){
  if(testing)return;
  if(a.Problem!=null){
   if(problem!=a.Problem){problem=a.Problem;click=play=false;Hush();notice.Text=problem+"   •   Open Audio and select Reconnect.";}
  }else a.Rhythm(click,play,bpm,Get("row0"),Get("row1"),Get("row2"));
  if(Now-displayTime<45)return;displayTime=Now;
  int t=a.ClockIndex;
  if(play&&beatCursor!=null)Canvas.SetLeft(beatCursor,365+t*47+t/4*6);
  if(click)for(int i=0;i<dots.Count;i++)dots[i].Background=B(i==t/4?mint:edge);
  if(soundPanel!=null&&soundPanel==overlay&&peakBar!=null){
   peakBar.Width=5.84*a.Peak;peakText.Text="Output peak   "+a.Peak+"%";
   deviceState.Text=a.Problem??("48 kHz   /   "+(a.EffectiveDepth>0?a.EffectiveDepth:a.Depth)*10+" ms queued   /   "+a.Starved+" gaps   /   "+(a.Scheduled?"Pro Audio":"Windows"));
  }
 }
 void QuietNow(){
  cue=null;play=click=false;Hush();if(!capturing&&overlay==null){Draw();notice.Text="Playback stopped. F9 stops every sound in Svara.";}
 }
 void Reconnect(){
  Hush();play=click=false;a.ResetOutput();problem="";a.Depth=depths[depthSetting];Set("adaptiveMode",depthSetting);
  Draw();AudioSettings();
 }
 void AudioSettings(){
  var d=Dialog("Audio & playback",670);soundPanel=overlay;
  T(d,"Monitor volume",30,76,248,32,17,ink,true);
  var value=T(d,a.Volume+"%",495,76,118,32,17,mint,true);value.TextAlignment=TextAlignment.Right;
  var slider=At(d,new Slider{Minimum=0,Maximum=100,Value=a.Volume,TickFrequency=1,IsSnapToTickEnabled=true,IsMoveToPointEnabled=true},30,119,587,38);
  slider.ValueChanged+=delegate{a.Volume=(int)slider.Value;Set("listeningLevel",a.Volume);value.Text=a.Volume+"%";SoundLabel();};
  T(d,"Audio output",30,164,426,28,16,dim,true);
  string[] devices=Audio.Outputs();int which=Song.Clamp(a.OutputIndex+1,0,devices.Length-1);
  var ports=At(d,new ComboBox{ItemsSource=devices,SelectedIndex=which,FontSize=16,VerticalContentAlignment=VerticalAlignment.Center},31,200,432,45);
  ports.SelectionChanged+=delegate{if(ports.SelectedIndex>=0){a.OutputIndex=ports.SelectedIndex-1;Reconnect();}};
  Btn(d,"Reconnect",475,200,145,45,Reconnect);
  T(d,"Buffer size",31,272,400,30,16,dim,true);
  string[] options={"Fast 50+ ms","Auto 70+ ms","Stable 90 ms"};
  for(int i=0;i<3;i++){int k=i;Btn(d,options[k],31+i*199,307,190,47,()=>{depthSetting=k;Reconnect();},k==depthSetting?mint:sub,k==depthSetting?dark:ink,15);}
  T(d,"Auto starts at 70 ms. Fast starts at 50 ms. A shorter queue can cause gaps. Use Stable if playback breaks up.",31,370,588,67,16,dim);
  peakText=T(d,"Output peak",31,441,460,26,15,ink,true);
  Box(d,31,478,586,7,edge,3);peakBar=Box(d,31,478,0,7,mint,3);
  deviceState=T(d,"48 kHz stereo",31,503,598,50,15,dim);
  Btn(d,"Test a soft note",31,563,193,47,()=>{suppress=Now+1250;Sound(new[]{60},.24);},mint,dark);
  Btn(d,"Stop all   /   F9",234,563,190,47,QuietNow,sub,red);
  Btn(d,"Done",433,563,187,47,()=>{Save();Draw();});
  T(d,"Windows volume and exported files stay unchanged.",31,628,587,26,14,dim);
 }
 void TogglePlayback(){
  if(!a.HasTrack){Listen(false);return;}
  a.PauseTrack();pauseButton.Content=a.Paused?"Resume":"Pause";transport.Text=a.Paused?"Paused":"Playing";
 }
 readonly List<double> taps=new List<double>();
 void TapSpeed(){
  double t=Now;if(taps.Count>0&&t-taps.Last()>1750)taps.Clear();
  if(taps.Count>0&&t-taps.Last()<220)return;
  taps.Add(t);if(taps.Count>6)taps.RemoveAt(0);
  if(taps.Count<2){notice.Text="Keep tapping to the pulse. Four or more taps give a steadier estimate.";return;}
  var diffs=taps.Skip(1).Select((v,i)=>v-taps[i]).OrderBy(v=>v).ToArray();
  double median=(diffs[diffs.Length/2]+diffs[(diffs.Length-1)/2])*.5;
  Mark();song.tempo=Song.Clamp((int)Math.Round(60000/median),50,160);Draw();
  notice.Text="Tapped "+song.tempo+" bpm. Remove any bpm from your description to keep this tempo when you build.";
 }
 void SongActions(){
  pauseButton=Btn(root,a.Paused?"Resume":a.HasTrack?"Pause":"Play",244,700,112,42,TogglePlayback);
  loopButton=Btn(root,loopMode?"Loop on":"Loop off",364,700,128,42,()=>{
   loopMode=!loopMode;a.Loop=loopMode;loopButton.Content=loopMode?"Loop on":"Loop off";loopButton.Background=B(loopMode?"#254238":sub);
  },loopMode?"#254238":sub,mint);
  Btn(root,"Tap tempo",500,700,144,42,TapSpeed);
  Btn(root,"Transpose",652,700,142,42,TransposePanel);
  Btn(root,"Export stems",802,700,157,42,BounceStems);
  Btn(root,"Quick guide",967,700,176,42,QuickGuide,sub,lilac);
 }
 void QuickGuide(){
  var d=Dialog("From a hum to a song",533);
  string[] steps={"Tap Record and pick a mic. Wait for the count, then hum a short phrase. Or start with a written description.","Tune + band adds backing automatically. Tap the green notes to edit. Use Loop to listen repeatedly and Space to pause.","Open Native Vault for instruments and effects, or Arrange for the timeline. In Audio clips, choose Use original take to mix in your voice.","In Pro view, try Arrange song. Save keeps the project. Export stems gives you separate tracks for Live."};
  for(int i=0;i<4;i++){
   T(d,"0"+(i+1),30,85+90*i,48,34,18,mint,true);
   T(d,steps[i],84,84+90*i,536,82,17);
  }
  Btn(d,"Go back",30,453,160,51,ClosePanel);Btn(d,"Open illustrated guide    /    F1",202,453,419,51,Manual,mint,dark);
 }
 void TransposePanel(){
  Hush();var d=Dialog("Find your singing key",395);
  T(d,"Current key   /   "+song.KeyName,32,83,565,40,23,mint,true);
  T(d,"Shift the melody, chords and bass in every section together. Drum hits and raw recordings stay unchanged. Undo restores your previous key.",32,144,584,93,17,dim);
  int[] amount={-12,-1,1,12};string[] labels={"− Octave","− Semitone","+ Semitone","+ Octave"};
  for(int k=0;k<4;k++){int j=k;Btn(d,labels[j],31+149*k,247,141,46,()=>{if(Transpose(amount[j])){Draw();TransposePanel();}else{ClosePanel();notice.Text="A note would go out of range. The song is unchanged.";}});}
  Btn(d,"Done",31,323,588,46,ClosePanel,mint,dark);
 }
 bool Transpose(int offset){
  var notes=song.parts.SelectMany(p=>p.lanes.Where((row,i)=>i!=3)).SelectMany(row=>row).ToList();
  if(notes.Any(n=>n.key+offset<12||n.key+offset>115))return false;
  Mark();foreach(Hit n in notes)n.key+=offset;
  song.tonic=(song.tonic+offset+12)%12;return true;
 }
 bool savingStems;
 async void BounceStems(){
  if(savingStems||renderingExport)return;var order=Order(true);var snapshot=song.Copy();
  if(!snapshot.HasVocal()&&!order.Any(i=>Enumerable.Range(0,12).Any(l=>snapshot.Content(i,l)))){notice.Text="Record or build a section first.";return;}
  var save=new SaveFileDialog{Filter="ZIP archive|*.zip",FileName="Svara-Live-12-"+song.tempo+"bpm.zip"};
  if((snapshot.HasVocal()||order.Any(i=>snapshot.parts[i].take.Length>0||snapshot.parts[i].clips.Any(c=>c.pcm.Length>0)))&&MessageBox.Show(this,"This ZIP can include muted audio and unprocessed original takes. Check its contents before sharing. Continue?","Live 12 pack",MessageBoxButton.OKCancel)!=MessageBoxResult.OK)return;
  if(save.ShowDialog(this)!=true)return;
  string target=save.FileName,tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
  savingStems=true;notice.Text="Rendering full-length tracks for Live…";
  try{
   await Task.Run(()=>{using(var file=File.Create(tmp))WriteTracks(file,snapshot,order);
    if(File.Exists(target))File.Replace(tmp,target,null);else File.Move(tmp,target);});
   notice.Text="Saved aligned WAV tracks plus MIDI. Muted tracks are included.";
  }catch(Exception e){notice.Text="Export failed. "+e.Message;}finally{savingStems=false;}
 }
 static void WriteTracks(Stream stream,Song s,int[] order){
  using(var zip=new ZipArchive(stream,ZipArchiveMode.Create,true)){
   int lanes=Enumerable.Range(4,8).Where(i=>order.Any(q=>s.Content(q,i))).Select(i=>Math.Max(6,i+1)).DefaultIfEmpty(4).Max();
   for(int i=0;i<=lanes;i++){
    var data=i==lanes?Render.Midi(s,order):Render.Stem(s,order,i);
    var entry=zip.CreateEntry(i==lanes?"Notes.mid":(i+1).ToString("00")+"-"+Song.Tracks[i]+".wav",CompressionLevel.Fastest);
    using(var f=entry.Open())f.Write(data,0,data.Length);
   }
   Handoff(zip,s,order,lanes);
  }
 }
}
