# Svara Studio 3.2

An offline Windows music studio for turning a hummed idea into an arrangement, practicing it on piano or guitar, and recording a full vocal. Built for the Surface Pro with C#, WPF and local audio processing.

[Install on Windows](INSTALL.md) · [Illustrated manual](App/Svara-3.2-Guide.html) · [Build from source](BUILD.md) · [Test results](App/Svara-3.2-Tests.txt)

## Quick install

On **64-bit Windows 11** with .NET Framework 4.8 or later, open [Svara-Studio-3.2.msi](Svara-Studio-3.2.msi) and click **Download raw file**. Follow the [verification and setup steps](INSTALL.md) before running this unsigned installer. Open **Start → Svara Studio** and press **F1**. No account, external plug-ins or Ableton installation is required for the studio.

## Make your first sketch

1. Connect headphones and choose your microphone under **Audio**. Start with 70 ms buffering.
2. In **Song studio**, choose **Record → Tune + band → Mic**. Wait for Bar 1, hum a short phrase one note at a time, then choose **Stop & use take**.
3. Compare **Original take** and **Melody**. Try **Repair** if the pitch or timing sounds off. Use **Learn my tune** to practice the phrase on piano, guitar or voice.
4. Choose **Intimate**, **Anthemic** or **Groovy**. Try typing “make room for my voice” and select **Review changes**. The director recognizes local phrases and presets.
5. Use **Session** to copy or mute parts and **Arrange** to order sections. Set the tempo and order before recording **Song vocal**. Listen with **Song** to hear the full vocal.
6. **Save** the editable project. Use **Mix → Master → Check song** before exporting a 24-bit stereo WAV. **Live pack** provides aligned stems and MIDI for Ableton. Keep that folder private because it can contain muted parts and original mic takes.

**F9** stops playback. For the illustrated walkthrough, press **F1** or download the HTML manual and open it locally.

## Scope

Eight instrument lanes, four section audio lanes and a continuous vocal share the mix. Songs support up to 80 bars in 4/4. Pitch detection expects a single voice. Playback renders before preview, so restart playback after editing. This build has no VST host or time stretching. The [test report](App/Svara-3.2-Tests.txt) covers synthetic input and muted playback. Actual latency depends on your equipment.

## Project files

Keep personal projects and exports outside this repository. The three Legacy files are synthetic compatibility fixtures. See [BUILD.md](BUILD.md) for the code map, compiler, regression suite and MSI packaging process.
