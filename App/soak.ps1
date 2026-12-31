$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$wpf="$fx\WPF"
& "$fx\csc.exe" /nologo /codepage:65001 /platform:x64 /optimize+ /out:Soak.exe /main:Soak "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" /r:System.Xaml.dll /r:System.Core.dll /r:System.IO.Compression.dll *.cs PlaybackSoak.txt
if($LASTEXITCODE -ne 0){throw 'Compilation failed'}
& .\Soak.exe
if($LASTEXITCODE -ne 0){throw 'Playback check failed'}
Get-Content soak.log
