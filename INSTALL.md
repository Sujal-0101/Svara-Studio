# Install Svara Studio 3.2

## Before installing

Use a 64-bit Windows 11 PC with .NET Framework 4.8 or later and an audio output device. A microphone is needed for voice capture. The application installs for the current Windows user. Close Svara and save a separate copy of existing projects before upgrading from 3.1.

## Download and verify

1. Open [Svara-Studio-3.2.msi](Svara-Studio-3.2.msi) on GitHub and choose **Download raw file**. If you downloaded the entire repository ZIP, extract it first.
2. Open the folder containing the MSI. Right-click empty space and choose **Open in Terminal**. In PowerShell run

~~~powershell
Get-FileHash -Algorithm SHA256 .\Svara-Studio-3.2.msi
~~~

3. Compare the entire hash with the tested build below. A match checks file integrity. This package has no publisher signature. Only proceed if you trust its source. Stop if the hash differs or your security policy blocks installation.

~~~text
52CF5F81475438A71A62F270BB30AB5277368CAA25196B05BA6DC21D4765A5BD
~~~

## Install and check

1. Double-click the verified MSI. The installer may finish quickly. Look for **Svara Studio** in the Start menu.
2. Open it and confirm **3.2** appears in the window title. Press **F1** for the offline guide.
3. Start with headphones at low volume. Open **Audio** and select the intended devices. Record a short hum and listen to **Original take** before testing **Melody**. See the [first sketch](README.md#make-your-first-sketch) for the remaining steps.

## Troubleshooting

- **Installer disappears** — Check Start and **Settings → Apps → Installed apps** first. If Svara is missing, run the following in PowerShell from the installer folder for a diagnostic log. Review it for personal paths before sharing.

~~~powershell
msiexec.exe /i ".\Svara-Studio-3.2.msi" /L*v "$env:TEMP\Svara-install.log"
~~~

- **No microphone input** — Check **Settings → Privacy & security → Microphone** and desktop app access. Confirm the input in Windows Sound settings and reopen Svara.
- **Crackling** — Press **F9**, try 70 or 90 ms in Audio, close other audio applications and retry with wired headphones.
- **Wrong notes** — Record a single clear voice away from speaker playback. Leave short gaps between repeated notes. Compare the take with Melody before editing.
- **Missing vocals** — Use Song playback. Section previews omit the continuous vocal.

## Recovery and removal

**Project → Recovery copies** holds up to three rotating local drafts across projects. They can include voice recordings. Switching recovery off leaves old copies in place. Save important projects separately. To remove the application, close it and choose **Settings → Apps → Installed apps → Svara Studio → Uninstall**. Review any remaining personal files separately.
