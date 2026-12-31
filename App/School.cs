using System;
using System.Linq;
using System.Windows.Controls;
partial class Studio{
 // title | concept | small action | check | correct | distractor | sound | workspace | lesson
 static readonly string[][] courses={
 new[]{
 "What is a note?|Sing one steady sound. A note gives that pitch a name, like C. Pitch means how high or low it sounds. Loudness is separate.|Tap Hear. Hum it back at a comfortable volume. On a piano the notes get higher as you move right.|Which direction raises the pitch on a piano?|Right|Left|60|0|9",
 "Find the pulse|Imagine footsteps at a steady pace. Each step is a beat. Tempo is how quickly the beats come. We measure it in beats per minute, or bpm.|Tap your knee once every second. In Piano, set the metronome to 60 bpm and compare.|How many beats fit in a minute at 60 bpm?|60|4|-1|0|0",
 "Count a bar|A bar groups beats together. In 4/4, count ONE two three four, then begin again. Four bars contain sixteen beats.|Open Beat lab. Count the four groups. Each little square lasts a quarter of one beat.|How many beats are in two bars of 4/4?|8|16|-1|4|0",
 "Hear a chord|A melody is a line of notes. A chord stacks notes together. A bass note sits lower and can make a chord feel grounded.|Tap Hear for three pitches together. In Piano, play the same shape one note at a time.|Which term means several notes sounding together?|Chord|Tempo|60,64,67|0|4",
 "What is MIDI?|Audio stores a sound. MIDI stores instructions such as which note to play and when. A virtual instrument turns those instructions into sound.|Open Song studio. Build a section, then tap Mix and change the melody instrument. The notes stay in place.|Which file lets you move individual notes in Live?|MIDI|WAV|64|6|0",
 "Listen for layers|Melody carries the tune. Chords give it colour. Bass anchors the low end. Drums mark time. These are four separate parts in Song studio.|Build the starter section. Turn off three tracks and listen to each one alone, then bring them back.|Which layer carries the tune you hummed?|Melody|Drums|48|6|0"},
 new[]{
 "Find C|Look at the repeating groups of two and three black keys. The white key immediately left of a pair of black keys is C. Middle C is labelled C4 here.|Place your right thumb on middle C. Let your other fingers rest on the next four white keys.|What sits immediately to the right of C, counting black keys?|C sharp|E|60|0|0",
 "Number your fingers|On either hand your thumb is 1, index 2, middle 3, ring 4 and little finger 5. The numbers guide movement, not pitch.|Play C with 1, D with 2, E with 3. Lift one finger before the next. Keep your wrist loose.|Which finger is number 3?|Middle|Ring|64|0|0",
 "Steps and octaves|Moving to the closest key, black or white, is a semitone. An octave is twelve semitones. The note name repeats, higher or lower.|Find a second C by looking for the next group of two black keys. Compare it with middle C.|How many semitones are in an octave?|12|7|60,72|0|1",
 "Your first scale|A scale is a set of notes in order. The white keys from C to the next C play the C major scale. The thumb moves under after the third note.|Practise the E to F move. Keep fingers 4 and 5 close to the keys so they do not come down too.|Which right-hand finger plays F on the way up from C?|Thumb|Ring|65|0|1",
 "Major and minor|A simple three-note chord is a triad. C major uses C, E and G. Lower just the E by one semitone and it becomes C minor.|Hear C minor. Compare the middle note with E on your keys. Notice what stays in place.|Which note moves when changing C major to C minor?|E|G|60,63,67|0|5",
 "Keep a common note|The same chord can use different note orders. Putting B at the bottom of a G chord gives G/B. This can shorten the distance your fingers travel.|Play C, E, G. Next try B, D, G. Keep the little finger above G. Lift all keys between scored attempts.|Which note is shared by these shapes?|G|E|59,62,67|0|6"},
 new[]{
 "Meet the strings|The thinnest string is 1 and the thickest is 6. Standard tuning goes E A D G B E from thick to thin. Open means you are pressing no fret.|Hold the guitar comfortably. Pluck string 6 gently. Stop it with your thumb before touching string 5.|Which string is thickest?|6|1|40|1|0",
 "Tune safely|The tuner measures how far a pitch is from the nearest note. Flat is low and sharp is high. Match the note name and octave first.|Start with low E2. Turn the correct peg a tiny amount and pluck again. Stop if tension feels excessive.|What does flat mean?|Too low|Too high|40|1|0",
 "Press a fret|The metal strips are fret wires. Press just behind the desired wire, toward the headstock. Moving one fret toward the body raises pitch one semitone.|Try string 1 open, then fret 1. Use the least pressure that gives a clean sound.|What does fret zero mean?|Open string|Mute the string|65|1|1",
 "Thumb and fingers|In fingerstyle the thumb often covers strings 6, 5 and 4. Index, middle and ring can rest on 3, 2 and 1.|Pick string 3 with index, 2 with middle and 1 with ring. Keep the motion small and relaxed.|Which finger is usually assigned to the bass strings here?|Thumb|Ring|55|1|3",
 "Check a shape|A chord shape tells you where to place fingers. Read numbers from thick to thin. An X means avoid that string. C major is X 3 2 0 1 0.|Play each string separately. If an open string buzzes, check whether another fingertip is leaning against it.|Which string should you skip in this C shape?|6|1|48,52,55|1|5",
 "Change cleanly|C and A minor share finger positions. Leave the index on string 2 fret 1 and middle on string 4 fret 2. Move only the ring finger.|Alternate slowly for one minute. Pause after each change to hear every string before trying to go faster.|How many fingers can stay planted?|Two|None|45,52,57|1|6"},
 new[]{
 "Start with a hum|Pitch matching means hearing a note and reproducing it. Your comfortable range matters. A lower or higher octave is fine for getting started.|Hear the note. Relax your jaw and hum quietly. In Voice, use the octave buttons to find a comfortable target.|What should you do if a target feels strained?|Change the octave|Push harder|55|2|0",
 "Hold the centre|The pitch meter shows cents. A hundred cents equal one semitone. A steady pitch near the centre is the first goal.|Sing an easy vowel. Watch whether the meter drifts left or right as your breath runs out.|How many cents make one semitone?|100|12|57|2|0",
 "Small steps|A semitone is the smallest step on this keyboard. Between B and C there is no black key. Those two white keys are only a semitone apart.|Hum B, pause, then move slightly up to C. Use Hear for each target inside Voice.|Which distance separates B and C?|One semitone|One octave|59|2|1",
 "Hear an interval|An interval measures the distance between two pitches. A major third spans four semitones. A minor third spans three.|Compare the two jumps in Hear a third. Use the same vowel and listen for the smaller jump.|Which interval is smaller?|Minor third|Major third|60,63|2|2",
 "Give words a rhythm|A lyric has natural stresses. Speak one original line in English, Nepali or French before singing it. Tap where the important syllables land.|Write the line in Lyrics & ideas. Hum it on a single pitch, then let just one word rise.|What can you try before choosing pitches?|Speak the line|Master the mix|60|6|0",
 "Shape a chorus|A verse can tell the story. A chorus can repeat the central thought. Contrast can come from rhythm, a higher register or fewer words.|Record your own idea and choose Arrange song. Replace the chorus with another take if you prefer it.|Which section usually returns to the central thought?|Chorus|Count-in|67|6|0"},
 new[]{
 "Capture an idea|A DAW is a digital audio workstation. It helps you capture, edit and combine sounds. Here a section lasts four bars. You can start with words or a hum.|Open Song studio. Tap Record, choose a mic and wait for four flashes. Hum a short idea. Or tap Build section with the starter description.|What should you use to capture your voice?|Record|Undo|60|6|0",
 "Choose your sound|Timbre is what makes a guitar and a flute sound different on the same pitch. Brightness changes upper harmonics. Echo repeats a little of the sound.|Try warm guitar, then bright flute. Use Build section both times. The melody stays while the sound changes.|What changes when you swap instruments on the same notes?|Timbre|Note order|62|6|0",
 "Read a piano roll|Time runs left to right. Higher rows mean higher notes. The length of a block tells you how long a note lasts. Repair lets you change how closely notes follow the grid.|Tap the green notes. Tap a block to erase it and an empty spot to add a note. Use Undo if you preferred the first version.|Which direction is later in time?|Right|Up|64|6|0",
 "Mix and arrange|Mixing balances sounds. Arrangement decides when each section happens. In Svara the three section types share their instrument and volume settings.|Try lowering the chords in Mix. Choose Arrange song to build the other sections. Press Song to hear them.|What controls how loud the bass sounds?|Level|Tempo|43|6|0",
 "Open Live 12|Live has two main views. Session View holds clips in slots. Arrangement View shows music across time. Tab switches between them.|Open the Ableton Live section and launch Live. Find the two views. Save a new empty Set before loading sounds.|Which view shows the timeline?|Arrangement|Session|-1|3|0",
 "Finish a draft|A project keeps editable details. WAV is for listening. MIDI transfers the notes to new instruments. A finished rough idea gives you something to improve tomorrow.|Save your Svara project, export the song as WAV, then export MIDI to try in Live. The mic take has its own WAV export.|What can you share for immediate listening?|WAV|Project file|-1|3|7"}
 };
 string[] subjects={"First steps","Piano","Guitar","Singing","Production"};
 void School(){
  int c=Math.Min(4,Get("course")),k=Math.Min(5,Get("read"+c));
  var item=courses[c][k].Split('|');
  int all=0;for(int i=0;i<5;i++)for(int j=0;j<6;j++)if(Get("learn"+i+j)>0)all++;
  T(root,all+" of 30 checked",700,41,241,29,16,mint,true).TextAlignment=System.Windows.TextAlignment.Right;
  Btn(root,"All lessons  ⌄",967,27,176,48,()=>IndexSchool(c));
  for(int i=0;i<5;i++){int p=i;Btn(root,subjects[i],244+i*181,112,174,44,()=>{Set("course",p);Draw();},c==i?mint:sub,c==i?dark:ink);}
  Box(root,244,175,899,290,card,18,edge);
  T(root,"LESSON  "+(k+1)+"  /  6     •     "+subjects[c].ToUpperInvariant(),268,195,520,24,13,mint,true);
  T(root,item[0],267,224,649,51,30,ink,true);
  if(item[6]!="-1")Btn(root,"▷   Hear",981,202,137,46,()=>Sound(item[6].Split(',').Select(int.Parse).ToArray(),.35),sub,mint);
  T(root,item[1],269,281,846,90,19);
  T(root,"TRY IT",269,385,83,29,14,lilac,true);T(root,item[2],354,376,759,78,17,dim);
  T(root,item[3],245,483,898,57,20,ink,true);
  TextBlock note=T(root,Get("learn"+c+k)>0?"Checked. You can revisit this anytime.":"Try either answer. You can skip ahead at any time.",246,614,895,47,16,dim);
  for(int i=0;i<2;i++){
   bool good=(i==(c*7+k*3+k/2)%2);
   Btn(root,item[good?4:5],244+i*455,545,444,53,()=>{
    if(good){Set("learn"+c+k,1);lastActive=Now;Draw();notice.Text="Correct. "+item[4]+" is the answer. Try it or keep going.";}
    else{note.Text="Try again. "+item[1].Split('.')[0]+".";note.Foreground=B(peach);}
   },Get("learn"+c+k)>0&&good?"#26443C":sub,Get("learn"+c+k)>0&&good?mint:ink,17);
  }
  Btn(root,"←  Back",244,676,120,52,()=>MoveLesson(c,k,-1));
  Btn(root,"Skip ahead",373,676,146,52,()=>MoveLesson(c,k,1));
  Btn(root,"Try it in "+tabs[int.Parse(item[7])],631,676,272,52,()=>{int p=int.Parse(item[7]);if(p<4)Set("lesson"+p,int.Parse(item[8]));Navigate(p);},lilac,dark);
  Btn(root,c==4&&k==5?"Review lessons":"Next lesson  →",913,676,230,52,()=>{if(c==4&&k==5)IndexSchool(c);else MoveLesson(c,k,1);},mint,dark);
 }
 void MoveLesson(int c,int k,int delta){
  int n=Song.Clamp(c*6+k+delta,0,29);Set("course",n/6);Set("read"+n/6,n%6);lastActive=Now;Draw();
 }
 void IndexSchool(int c){
  Canvas d=Dialog(subjects[c]+"   /   Choose a lesson",505);
  for(int i=0;i<6;i++){int j=i;Btn(d,"",28,85+i*65,596,56,()=>{Set("read"+c,j);Draw();});
   T(d,(i+1)+"     "+courses[c][i].Split('|')[0],47,98+i*65,465,36,18,ink,true);
   T(d,Get("learn"+c+i)>0?"✓  Done":"Open   →",516,101+i*65,100,29,15,mint,true);}
 }
}
