# Building Svara Studio 3.2 for Surface · 30 December 2026

Start in App. Read Svara-3.2-Guide.html for the illustrated walkthrough. This source distribution includes no personal recordings. The three .svara fixtures are synthetic and were created by older app builds.

## Build and verify

Use 64-bit Windows with WPF and the .NET Framework 4.8 compiler. Node is optional for rebuilding the illustrated manual. No third-party audio packages are required.

From PowerShell inside App, in a fresh extraction, run

```powershell
.\build.ps1
$test = Start-Process -FilePath .\Svara.exe -ArgumentList '--test' -Wait -WindowStyle Hidden -PassThru
if ($test.ExitCode -ne 0) { throw 'Read failure.txt' }
Get-Content tests.log
```

The test harness writes screenshots, a MIDI file and temporary synthetic project folders in App. It uses silent Windows audio output and simulated inputs. For a second load test use .\soak.ps1. The stress harness compiles the application code with PlaybackSoak.txt as the alternate entry point. The monitor level inside that test is zero. System volume stays unchanged.

The guide is prebuilt and embedded by build.ps1. Regenerate it after the screenshot test with node guide.cjs and repeat build and test. The unsigned per-user installer can be produced with .\package.ps1 using Package32.cs one level up, Windows Installer, makecab and expand. This checks the binary inside the MSI. Use a new product code, version, upgrade version ceiling and filenames for any later release. Keep the upgrade code unchanged. The installer builder does not install anything itself.

## Code map

- Stage, Vault, Macros and Composer implement intent review, recording, playback, piano roll and undo.
- Session and Desk cover the 12 by 8 clip grid, two mixer banks, timeline, routing, devices, mix checks and file imports.
- Coach provides pitch exercises based on the active melody and individual note editing. Studio, UI, School, Tools and Lessons contain practice, keyboard, guitar, voice, beat and Ableton lessons.
- Hum, Audio, Retry, Workflow and Safety contain pitch tracking, transcription and recovery snapshots. Playback contains the Windows audio worker.
- Performance handles one continuous vocal and lyric cues. Takes and CompEditor manage short takes, comping and Live handoff.
- Song, Bus and Devices implement project migration, synthesis, processing, stereo rendering, direct 24-bit mix export and MIDI output. MidiInput reads format 0 and 1 note events.
- ReleaseChecks exercises the new workflows. Older test files remain as regression suites.

## Project compatibility and limits

The internal lane IDs preserve legacy numbering. IDs 0 through 3 are melody, chords, bass and drums. IDs 4 through 7 are section audio. IDs 8 through 11 use note arrays 4 through 7. ID 12 represents the separate song vocal. Section previews intentionally exclude it. The fixed eight section slots hold four bars each. Twenty arranged blocks yield at most 80 bars in 4/4. Playback prepares a mix before starting. The session grid is for editing and auditioning, without quantized live launches. Changing a fader requires another preview. There is a shared room return, a shared trigger with per-track ducking, and a dedicated vocal strip.

Recording uses 48 kHz mono PCM16. The 24-bit stereo WAV is rendered directly from the internal mix, with no true-peak or loudness certification. Audio recorded with backing starts with an estimated negative offset based on the playback queue. Device round-trip latency still needs a manual check. Pitch tracking is monophonic. MIDI imports map a selected part to the project sixteenth-note grid. Live pack includes muted material, original microphone references and the optional full vocal. Keep it private. This build has no third-party plug-in host or downloaded AI weights.

Use Project → Save a copy for legacy work. Recovery rotates three automatic drafts across projects in the user's local Svara recovery folder. Saved project files are independent. Drafts may contain voice recordings. Turning recovery off leaves existing drafts intact.

