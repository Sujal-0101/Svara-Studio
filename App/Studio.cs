using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using System.Diagnostics;
using System.Windows.Media.Imaging;

partial class Studio {
 Audio a=new Audio();
 string device="Touch keys",heard="Ready",info="Tap a key or connect an instrument",message="";
 int page,step,pass,miss,segment,shift,bpm,stable,frames,quiet,previous=-1,run;
 bool click,finished,testing,play,mockMidi;
 int micKey=-1;
 readonly HashSet<int> held=new HashSet<int>(),partialNotes=new HashSet<int>();
 readonly Stopwatch watch=Stopwatch.StartNew();
 double Now {get{return watch.Elapsed.TotalMilliseconds;}}
 double suppress,lastActive=-90000,second,acceptAfter,chordDue;
 int Index{get{return Get("lesson"+page);}}
 Lesson Current{get{return own??Lesson.All[page][Index];}}
 bool Free{get{return Current.title=="Free play";}}
 bool ChordMode{get{return Current.Chords && (a.Midi||mockMidi);}}
 int[] Target{get{return Current.seq[step].Select(k=>k+(page==2?shift:0)).ToArray();}}
 string folder=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Svara");
 Dictionary<string,int> data=new Dictionary<string,int>();
 string FileName{get{return System.IO.Path.Combine(folder,"practice.txt");}}
 int Get(string key){int i;return data.TryGetValue(key,out i)?i:0;}
 void Set(string key,int value){data[key]=value;}
 string Today(){return DateTime.Now.ToString("yyyyMMdd");}
 int Sense(){return Get("sense")==0?1:Get("sense")-1;}
 void Save(){
  if(testing)return;
  try{Directory.CreateDirectory(folder);File.WriteAllLines(FileName+".tmp",data.Select(p=>p.Key+"="+p.Value));
   if(File.Exists(FileName))File.Replace(FileName+".tmp",FileName,null);else File.Move(FileName+".tmp",FileName);
  }catch{if(notice!=null)notice.Text="Could not save local progress. Check access to your AppData folder.";}
 }
 void LoadData(){
  if(!testing && File.Exists(FileName))try{foreach(string row in File.ReadAllLines(FileName)){string[] p=row.Split('=');int v;if(p.Length==2&&int.TryParse(p[1],out v)&&v>=0)Set(p[0],v);}}catch{}
  for(int i=0;i<4;i++)if(Get("lesson"+i)>=(i==3?Lesson.Live.Length:Lesson.All[i].Length))Set("lesson"+i,0);
  bpm=Get("bpm");if(bpm<40||bpm>200)bpm=72;
  if(Get("sense")>3)Set("sense",2);
  for(int r=0;r<3;r++)for(int k=0;k<16;k++)grid[r,k]=(Get("row"+r)&(1<<k))!=0;
  page=testing?0:Get("version")==2?Math.Min(7,Get("page")):7;Set("version",2);Reset();
 }
 public Studio(bool test){
  testing=test;Title="Svara Studio 3.2   /   Sujal";Background=B(bg);FontFamily=new FontFamily("Segoe UI");
  WindowStartupLocation=WindowStartupLocation.CenterScreen;Width=Math.Min(1210,SystemParameters.WorkArea.Width*.96);
  Height=Math.Min(827,SystemParameters.WorkArea.Height*.96);MinWidth=690;MinHeight=490;
  root=new Canvas{Width=1180,Height=780,Background=B(bg)};Content=new Viewbox{Child=root,Stretch=Stretch.Uniform};
  TextOptions.SetTextFormattingMode(root,TextFormattingMode.Ideal);
  LoadData();LoadAudio();if(!test&&Get("stage32")==0){page=6;Set("page",page);Set("stage32",1);}Draw();
  pulse=new DispatcherTimer(DispatcherPriority.Normal){Interval=TimeSpan.FromMilliseconds(12)};
  pulse.Tick+=delegate{Tick();};if(!test)pulse.Start();
  Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e){if(capturing){e.Cancel=true;return;}if(savingStems||renderingExport){MessageBox.Show("Please wait for the export to finish before closing.","Svara Studio");e.Cancel=true;return;}if(!testing&&dirty&&!CanLeaveSong())e.Cancel=true;};
  Closed+=delegate{pulse.Stop();Hush();a.Dispose();Save();};
  PreviewKeyDown+=delegate(object o,KeyEventArgs e){
   if(e.Key==Key.F1&&!capturing){Manual();e.Handled=true;return;}
   if(page==6&&overlay==null&&!(e.OriginalSource is TextBox)&&System.Windows.Input.Keyboard.Modifiers==ModifierKeys.Control&&(e.Key==Key.Z||e.Key==Key.Y)){History(e.Key==Key.Y);e.Handled=true;return;}
   if(e.Key==Key.F9){QuietNow();e.Handled=true;return;}
   if(e.Key==Key.Space&&page==6&&!capturing&&overlay==null&&!(e.OriginalSource is TextBox)){TogglePlayback();e.Handled=true;return;}
   if(e.Key==Key.Escape){if(capturing){CancelCapture();}else if(overlay!=null){ClosePanel();if(page==6)Draw();}else{Hush();Disconnect();play=click=false;Draw();}e.Handled=true;return;}
   if(page==6&&overlay==null&&e.Key==Key.S&&System.Windows.Input.Keyboard.Modifiers==ModifierKeys.Control&&!capturing){SaveSong();e.Handled=true;return;}
   if(overlay!=null||page>2||e.IsRepeat||KeyboardModifiers())return;
   int i=Array.IndexOf(new[]{Key.A,Key.W,Key.S,Key.E,Key.D,Key.F,Key.T,Key.G,Key.Y,Key.H,Key.U,Key.J,Key.K},e.Key);
   if(i>=0){Tap(60+i);e.Handled=true;}
  };
 }
 bool KeyboardModifiers(){return System.Windows.Input.Keyboard.Modifiers!=ModifierKeys.None;}
 void Reset(){
  step=miss=pass=segment=shift=0;finished=false;partialNotes.Clear();held.Clear();chordDue=0;message="";
  previous=micKey=-1;frames=quiet=0;acceptAfter=0;
 }
 void Navigate(int p){
  if(capturing)return;
  Hush();
  if(own!=null){own=null;Reset();}
  if(page!=p){if(page==3)Topmost=false;if(p>=3)Disconnect();click=play=false;page=p;Set("page",p);Reset();Save();}Draw();
 }
 void Next(){Set("lesson"+page,(Index+1)%(page==3?Lesson.Live.Length:Lesson.All[page].Length));Reset();Draw();}
 void Bpm(int change){bpm=Math.Max(40,Math.Min(200,bpm+change));Set("bpm",bpm);tempoLabel.Text=bpm+" bpm";}
 void Shift(int d){shift=Math.Max(-12,Math.Min(12,shift+d));message="Sing "+Pitch.Name(Target[0])+" gently. Tap Hear first.";Draw();}
 string Guide(){
  if(Free)return "A4   =   440 Hz";
  if(Current.Chords)return string.Join("     ",Target.Select(Pitch.Name))+"    /    "+(ChordMode?"Hold all keys":"One at a time");
  int n=Target[0];
  if(page==1){int s=Current.strings[step],f=n-tuning[s-1];return "String "+s+"    /    "+(f==0?"Open":"Fret "+f)+"    /    "+Pitch.Hz(n).ToString("F1")+" Hz";}
  if(page==2)return Pitch.Hz(n).ToString("F1")+" Hz    /    Hold for half a second";
  if(own!=null)return "Match the highlighted key   /   MIDI "+n;
  int finger=Current.fingers[step];return "Finger "+finger+"    /    "+new[]{"","Thumb","Index","Middle","Ring","Little finger"}[finger]+"    /    MIDI "+n;
 }
 void Launch(string path){try{Process.Start(new ProcessStartInfo(path){UseShellExecute=true});}catch{MessageBox.Show("Could not open "+path+". Open it manually from Windows.","Svara");}}
 void Connect(bool midi,int id,string name){
  Disconnect();try{a.Start(midi,id);device=name;heard=midi?"Play a key":"Listening";info=midi?"Waiting for MIDI":"One note at a time";Reset();Draw();}
  catch(Exception ex){Disconnect();Draw();notice.Text=ex.Message+"   •   "+(midi?"Close other apps using this MIDI port and try again.":"Check Windows mic privacy, then try another input.");}
 }
 void Disconnect(){a.Stop();device="Touch keys";heard="Ready";info="Tap a key or connect an instrument";held.Clear();partialNotes.Clear();chordDue=0;quiet=frames=0;previous=micKey=-1;message="";}
 void Sound(int[] notes,double gain){if(!testing&&!a.Sound(notes,gain))notice.Text="No audio output. Check Windows audio settings or close apps using exclusive audio.";}
 void Reference(){lastActive=Now;suppress=Now+1000;Sound(Target,.34);notice.Text="Reference   •   "+string.Join("  ",Target.Select(Pitch.Name))+"     /     Let it fade before playing back.";}
 void Tap(int key){
  if(finished)return;
  lastActive=Now;suppress=Now+950;Sound(new[]{key},.31);
  Display(Pitch.Name(key),Pitch.Hz(key).ToString("F1")+" Hz   •   Touch key");
  if(ChordMode){Say("Use your MIDI keyboard for this chord, or stop input to check each key in order.");return;}
  if(!Free)Single(key);
 }
 void Display(string s,string more){
  heard=s;info=more;if(detect!=null){detect.Text=s;details.Text=more;detect.FontSize=s.Length>18?19:30;}
 }
 void Say(string s){message=s;if(feedback!=null)feedback.Text=s==""?Current.tip:s;}
 void Fail(string text){
  miss++;Set("miss"+Today(),Get("miss"+Today())+1);
  if(own==null)Set("retry"+page+"."+Index,Get("retry"+page+"."+Index)+1);Say(text);
 }
 void Single(int key){
  int[] t=Target;int expected=t[partialNotes.Count];
  if(key==expected){partialNotes.Add(key);
   if(partialNotes.Count==t.Length)Advance();
   else{Say("Good. Now play "+Pitch.Name(t[partialNotes.Count])+". Play the notes separately so you can hear each one.");PaintKeys();}
  }else{
   int delta=expected-key;string direction=delta>0?"higher":"lower";
   string hint=Math.Abs(delta)==12?"Right note name. Move one octave "+direction+".":Math.Abs(delta)==1?"One key "+direction+", counting black keys.":"Aim "+direction+" for "+Pitch.Name(expected)+".";
   if(page==1)hint="Try "+Guide()+". Let the other strings fall silent.";
   Fail("Heard "+Pitch.Name(key)+". "+hint+" Try again.");
  }
 }
 void Advance(){
  pass++;partialNotes.Clear();message="";lastActive=Now;
  Set("hits"+Today(),Get("hits"+Today())+1);
  if(step+1<Current.seq.Length)step++;
  else{finished=true;click=false;if(segment==0)Completed();Save();}
  Draw();
 }
 void Completed(){string id=own!=null?"myRounds"+page:"done"+page+"."+Index;Set(id,Get(id)+1);Set("rounds"+Today(),Get("rounds"+Today())+1);}
 void MicFrame(double hz){
  if(page>=3||overlay!=null||finished||Now<suppress)return;
  meter.Width=Math.Min(320,Math.Sqrt(a.detector.level)*550);
  if(hz==0){Trace(double.NaN);quiet++;frames=0;if(quiet==4){previous=micKey=-1;PaintKeys();pin.Visibility=Visibility.Hidden;}
   if(quiet==22)Display("Listening","Waiting for a clear pitch");return;}
  quiet=0;double number=Pitch.Number(hz);int n=(int)Math.Round(number);double cents=100*(number-n);
  Trace(cents);if(n!=stable){stable=n;frames=0;}frames++;
  if(frames<3)return;
  if(micKey!=n){micKey=n;PaintKeys();}
  bool tuned=Math.Abs(cents)<=10;string text=hz.ToString("F1")+" Hz     /     "+(cents>0?"+":"")+cents.ToString("F0")+" cents    •    "+(tuned?"In tune":cents<0?"Flat":"Sharp");
  Display(Pitch.Name(n),text);pin.Visibility=Visibility.Visible;Canvas.SetLeft(pin,896+cents*4.02);pin.Background=B(tuned?mint:peach);
  if(Free){lastActive=Now;return;}
  if(previous==n || Now<acceptAfter)return;
  bool tune=own==null&&page==1&&Index==0;
  if(frames<(page==2?25:tune?10:5))return;
  if(n==Target[partialNotes.Count] && Math.Abs(cents)>(page==2?25:tune?10:42)){
   frames=2;Say((cents>0?"A little sharp. Lower":"A little flat. Raise")+" the pitch gently. Hold near the centre of the meter.");return;}
  lastActive=Now;previous=n;acceptAfter=Now+150;Single(n);
 }
 void MidiEvent(int e){
  int n=(e>>8)&127,vel=(e>>16)&127;bool down=(e&240)==144&&vel>0;
  if(!down){held.Remove(n);PaintKeys();return;}
  if(overlay!=null||finished)return;
  held.Add(n);lastActive=Now;Sound(new[]{n},.10+.27*vel/127);
  string chord=Audio.Chord(held);
  Display(string.Join("  ",held.OrderBy(p=>p).Select(Pitch.Name).Take(7)),(chord==""?"":chord+"    /    ")+"MIDI "+n+"    /    Velocity "+vel+(n>=12?"    /    Live "+Pitch.Name(n-12):""));
  PaintKeys();if(Free)return;
  if(Current.Chords){chordDue=Now+105;return;}
  Single(n);
 }
 void CheckChord(){
  chordDue=0;if(overlay!=null||finished||page>2||!ChordMode)return;
  if(held.SetEquals(Target)){Advance();return;}
  var extra=held.Except(Target).Select(Pitch.Name).ToArray();var missing=Target.Except(held).Select(Pitch.Name).ToArray();
  if(extra.Length>0)Fail("Lift "+string.Join(", ",extra)+". Release the shape and try again. Aim for "+string.Join(", ",Target.Select(Pitch.Name))+".");
  else Say("Hold the keys together. Still looking for "+string.Join(", ",missing)+".");
 }
 readonly double[] sensitivities={.013,.004,.0012};
 void Tick(){
  double now=Now;
  if(now-second>=1000){
   second=now;if(now-lastActive<30000){Set("time"+Today(),Get("time"+Today())+1);Daily();if(++run%15==0)Save();}
  }
  try{
   a.Pump(hz=>{if(capturing)CaptureFrame(hz);else MicFrame(hz);},capturing?sensitivities[Sense()]*.55:sensitivities[Sense()],capturing&&captureMode>=2);
   int e;while((e=a.ReadMidi())>=0){if(capturing)CaptureMidi(e);else MidiEvent(e);}
   if(page==6)ComposerTick();
   if(!testing&&now>nextBackup)CheckBackup();
   if(chordDue>0 && now>=chordDue)CheckChord();
   UpdateSound();
  }catch(Exception ex){if(capturing)CancelCapture();Disconnect();play=click=false;Draw();notice.Text=ex.Message+"   •   Reconnect the input to try again.";}
 }
 [STAThread] public static int Main(string[] args){
  bool test=args.Contains("--test");
  try{
   var app=new Application();var s=new Studio(test);
   if(test){s.Tests();return 0;}
   if(args.Contains("--welcome")){s.Navigate(6);s.notice.Text="Svara Studio 3.2 is ready. Press F1 for the illustrated guide or Record to hum a tune.";}
   bool first;using(var guard=new System.Threading.Mutex(true,@"Local\Svara.Surface.Music.21",out first)){
    if(!first){MessageBox.Show("Svara is already open. Switch to it with Alt + Tab.","Svara");return 0;}
    app.Run(s);return 0;}
  }catch(Exception ex){if(test)File.WriteAllText("failure.txt",ex.ToString());else MessageBox.Show(ex.Message,"Svara");return 1;}
 }
}
