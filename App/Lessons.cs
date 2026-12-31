using System;
using System.Linq;
using System.IO;
using System.Text;
using System.Collections.Generic;

class Lesson {
 public string title,tip,goal;
 public int[][] seq;
 public string[] labels;
 public int[] fingers;
 public int[] strings;
 public Lesson(string name,string aim,string notes,string hint,string digits="",string shapes="",string pos=""){
  title=name;goal=aim;tip=hint;
  seq=notes.Split(' ').Select(s=>s.Split('+').Select(int.Parse).ToArray()).ToArray();
  labels=shapes==""?seq.Select(a=>Pitch.Name(a[0])).ToArray():shapes.Split(' ');
  fingers=digits.Select(c=>c-'0').ToArray();strings=pos.Select(c=>c-'0').ToArray();
 }
 public bool Chords{get{return seq[0].Length>1;}}
 public static Lesson[][] All={
 new[]{
 new Lesson("Five clean notes","Right hand   /   C major","60 62 64 65 67 65 64 62 60","Rest one finger on each white key from C to G. Keep the others close to the keys. Lift just the finger you played.","123454321"),
 new Lesson("Thumb under","Right hand   /   One octave","60 62 64 65 67 69 71 72","As your middle finger plays E, glide your thumb underneath to F. Keep your wrist loose. Repeat E to F slowly.","12312345"),
 new Lesson("Coming home","Right hand   /   Descending","72 71 69 67 65 64 62 60","On the way down, cross your middle finger over the thumb after F. Land on E before moving on.","54321321"),
 new Lesson("Find the gaps","Right hand   /   Thirds","60 64 62 65 64 67 65 62 60","Skip one white key for each third. Aim for the centre of each key. If two keys sound, slow down and reset your hand.","132435421"),
 new Lesson("Build a triad","Right hand   /   Broken C major","60 64 67 64 60","Use thumb, middle and little finger. Play one note at a time. These same three notes played together make a C major chord.","13531"),
 new Lesson("Major or minor?","Right hand   /   Listen to the middle","60 64 67 60 63 67","Move just the middle finger one key lower, from E to E flat (D♯). Listen to what changes when you play the second group.","135135"),
 new Lesson("Close chord changes","Triads   /   C and G","60+64+67 59+62+67 60+64+67 59+62+67","C–E–G becomes B–D–G. G stays in place. Reuse the same finger position, releasing all three keys between shapes for this check.","","C G/B C G/B"),
 new Lesson("Two shapes, one shift","Triads   /   A minor and F","57+60+64 57+60+65 57+60+64 57+60+65","Keep A and C under the same fingers. Move E up to F. Release all keys between attempts. The slash tells you the bottom note.","","Am F/A Am F/A"),
 new Lesson("Leave room to sing","Left hand   /   Bass notes","48 55 57 53","Play each root once. Count four beats before moving. On a second pass, hum a comfortable note over the bass. Use MIDI while singing.","5213"),
 new Lesson("Free play","Explore   /   No score","60","Try a note, then a chord on MIDI. Svara names common chords and their bass notes. Middle C is MIDI 60, shown as C4 here and C3 in Live.")
 },
 new[]{
 new Lesson("Tune six strings","Standard tuning   /   Within 10 cents","40 45 50 55 59 64","Start with the thickest string. Pluck gently and mute the others. Flat means tune up, sharp means down. Move a little at a time.","","","654321"),
 new Lesson("Meet the first frets","High E string   /   Frets 0 to 3","64 65 67 65 64","Zero means open. Use your index finger for fret 1 and ring finger for fret 3. Press just behind the fret wire, then release.","","","11111"),
 new Lesson("A steady thumb","Bass strings   /   Alternating thumb","40 45 40 50 45 50 40","Use your thumb on strings 6, 5 and 4. Let it move through each string without brushing the next one. Mute between notes.","","","6564546"),
 new Lesson("Three picking fingers","Treble strings   /   Index to ring","55 59 64 59 55","Rest index on string 3, middle on 2 and ring on 1. Curl each fingertip toward the palm. Keep the motion small.","","","32123"),
 new Lesson("Put the hands together","Open E minor   /   Fingerstyle","40 52 55 59 64 59 55 52","Hold E minor (0 2 2 0 0 0 from thick to thin). Pick strings 6 and 4 with the thumb. Dampen each note before the next for mic practice.","","","64321234"),
 new Lesson("Check a C shape","Open C major   /   One string at a time","48 52 55 60 64","From thick to thin, skip the lowest string and play 3 2 0 1 0. Curve your fingers so the two open strings sound clearly.","","","54321"),
 new Lesson("Change to A minor","C to Am   /   Keep two fingers planted","48 52 55 60 45 52 57 60","Keep index on string 2 fret 1 and middle on string 4 fret 2. Move the ring finger from string 5 fret 3 to string 3 fret 2.","","","54325432"),
 new Lesson("Free play","Chromatic tuner   /   No score","40","Play one string at a time. Aim for the middle of the meter. The same pitch can live on several strings, so check your position by sight.")
 },
 new[]{
 new Lesson("Find a comfortable note","Pitch matching   /   Within 25 cents","55 57 59 57 55","Tap Hear, wait for the tone to fade and hum it back gently. Hold the centre for a moment. Move the exercise by an octave if needed."),
 new Lesson("Small steps","Pitch matching   /   Half steps","59 60 61 60 59","Listen first. Sing a soft ‘oo’ and move as little as you can. Leave a little silence between pitches. Stop if it feels strained."),
 new Lesson("Hear a third","Intervals   /   Major and minor","60 64 60 63 60","Sing the first two notes on ‘la’. Return to C. Now aim for the slightly smaller jump. E flat appears as D♯ here."),
 new Lesson("Sing the chord","Broken chord   /   A minor","57 60 64 60 57","Hum each target separately. Then try your own vowel. Keep the volume even and take a breath when you need one."),
 new Lesson("Free play","Voice monitor   /   No score","60","Sing a sustained vowel and watch where it settles. Try a line of your own in English or Nepali. The mic tracks pitch only.")
 }};
 public static string[][] Live={
 new[]{"Your first sound","Create a Live Set","If a project is already open, save it first. Press Ctrl + N. The Set is your project. Use Ctrl + Shift + S to save it in a new folder.","Find Session View","Press Tab until you see vertical tracks with empty slots. Each column is a track. A slot can hold a clip, a small piece of music or audio.","Give a track a voice","Press Ctrl + Shift + T for a MIDI track. Press Ctrl + F, type piano, then drag an instrument preset from the Browser onto that track. A MIDI note needs an instrument to make sound.","Play and check","Arm the track with its record button. Use Monitor Auto. Press M to enable the computer MIDI keyboard and try A, S and D. If the track meter moves but you hear nothing, check Settings → Audio → Output Device. Save with Ctrl + S."},
 new[]{"Connect the MiniLab","Choose the music port","Stop input in Svara first. Connect the MiniLab 3. In Live, open Settings with Ctrl + comma. In Link, Tempo & MIDI, enable Track for the MiniLab 3 MIDI input. The DAW port handles controls.","Test the route","Load a piano on a MIDI track. Choose the MiniLab under MIDI From, set Monitor to Auto and arm the track. Press one key. Look for a moving level meter and listen.","Compare the labels","In Live, middle C is C3. Here it is C4. They are both MIDI note 60. If the labels differ by more than one octave, check the controller’s octave buttons."},
 new[]{"Make a one-bar clip","Draw your first note","In Session View double-click an empty slot on your piano track. In Clip View set the loop length to 1.0.0 (one bar). Press B for Draw Mode and put a note on C3 at the start.","Listen for the loop","Launch the clip with its small triangle. Count 1, 2, 3, 4. A bar in 4/4 lasts four beats. One note should repeat every bar. Space stops playback.","Change one thing","Move the note one beat later. Launch again. Did the silence at the start change the feel? Undo with Ctrl + Z and save."},
 new[]{"Build your own beat","Start with a kit","Make a new MIDI track. Search Drums for a Drum Rack kit and load it. Tap the pad previews. Find a kick, a snare and a closed hat.","Use the Beat lab","In Svara open Beat lab. Each group of four squares lasts one beat. Put a kick on beat 1 and try a snare on beat 2. Add your own hats. Listen, change one hit and save the MIDI file.","Bring it into Live","Drag the .mid file from Explorer onto an empty Session slot on your kit track. Launch it. The lab uses MIDI notes 36, 38 and 42. If a row sounds wrong, move the notes to the matching pad in Clip View."},
 new[]{"Record keys in time","Prepare a take","Arm a MIDI track with a sound. Set the tempo to a comfortable number. Enable the metronome and choose a one-bar count-in from its menu.","Catch a short idea","Click the round record button in an empty Session slot. Count in, play your own two-bar idea, then click the clip launch button to loop it. Stop with Space.","Compare timing","Select the notes in Clip View. Open Quantize Settings with Ctrl + Shift + U. Try 1/8 and 50% to pull notes partway toward the grid. Compare before and after with Undo. Keep the feel you prefer."},
 new[]{"Record a vocal","Prepare your mic","Wear headphones. Choose your mic under Settings → Audio. Press Ctrl + T for an audio track. Select Ext. In and the mono channel that moves when you sing. Set Monitor Off for an unprocessed take without software echo.","Set the level","Arm that track and sing the loudest line. If the meter hits red, lower the input gain at the source. Leave some room above the peaks.","Make two takes","Record a short original phrase into one empty Session slot. Stop and repeat in another. Listen to both. Choose the clearer delivery. Rename the chosen clip with Ctrl + R."},
 new[]{"From loop to song","Place the first section","Copy your favourite clip, press Tab for Arrangement View, click the matching track at bar 1 and paste. If the track is greyed out, use Back to Arrangement to hear the timeline.","Create contrast","Select four bars across your tracks. Press Ctrl + D to repeat that time. Strip one layer from the first section. Bring it back in the second. Sing a different line over each.","Name the sections","Right-click the scrub area above the timeline and add locators for Verse and Chorus. Listen from the beginning. Can you hear the change without watching the screen?"},
 new[]{"Mix and export","Put the voice first","Turn down the backing tracks. Bring up the vocal, then add one track at a time. Check the Main meter for clipping. Compare quietly with headphones.","Add space","On the vocal track, raise a send to a reverb return slightly if your Set has one. Toggle the return off and on. Keep it only if the words stay clear.","Export a draft","Select the finished time range in Arrangement. Press Ctrl + Shift + R. Choose Main, enable PCM and select WAV. Check Render Start and Length. Export to your project folder and listen to the file from start to finish."}
 };
}

class BeatFile {
 static void Var(List<byte> data,int n){if(n>=128)data.Add((byte)(128|(n>>7))); data.Add((byte)(n&127));}
 public static byte[] Midi(bool[,] grid,int bpm){
  int tempo=60000000/bpm;
  List<byte> tr=new List<byte>{0,255,81,3,(byte)(tempo>>16),(byte)(tempo>>8),(byte)tempo};
  int last=0;int[] drum={36,38,42};
  for(int tick=0;tick<16;tick++)for(int j=0;j<2;j++)for(int r=0;r<3;r++)if(grid[r,tick]){
   int t=tick*120+j*60;Var(tr,t-last);last=t;tr.Add((byte)(j==0?153:137));tr.Add((byte)drum[r]);tr.Add((byte)(j==0?98:0));}
  Var(tr,1920-last);tr.AddRange(new byte[]{255,47,0});
  List<byte> data=new List<byte>{77,84,104,100,0,0,0,6,0,0,0,1,1,224,77,84,114,107,0,0,(byte)(tr.Count>>8),(byte)tr.Count};data.AddRange(tr);return data.ToArray();
 }
}
