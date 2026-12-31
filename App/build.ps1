$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
$wpf="$fx\WPF"
Add-Type -AssemblyName System.Drawing
$bitmap=[System.Drawing.Bitmap]::new(128,128)
$graphics=[System.Drawing.Graphics]::FromImage($bitmap)
$graphics.SmoothingMode='AntiAlias'
$back=[System.Drawing.SolidBrush]::new([System.Drawing.ColorTranslator]::FromHtml('#1C2029'))
$graphics.FillEllipse($back,1,1,126,126)
$pen=[System.Drawing.Pen]::new([System.Drawing.ColorTranslator]::FromHtml('#83E2C3'),10)
$pen.StartCap='Round'
$pen.EndCap='Round'
$sizes=14,30,21,39,16
for($i=0;$i -lt 5;$i++){
 $x=28+$i*18
 $graphics.DrawLine($pen,$x,(64-$sizes[$i]),$x,(64+$sizes[$i]))
}
$buf=[System.IO.MemoryStream]::new()
$bitmap.Save($buf,[System.Drawing.Imaging.ImageFormat]::Png)
$icon=[System.IO.BinaryWriter]::new([System.IO.File]::Create("$PSScriptRoot\Svara.ico"))
$icon.Write([byte[]](0,0,1,0,1,0,128,128,0,0,1,0,32,0))
$icon.Write([int]$buf.Length)
$icon.Write([int]22)
$icon.Write($buf.ToArray())
$icon.Dispose()
$buf.Dispose()
$pen.Dispose()
$back.Dispose()
$graphics.Dispose()
$bitmap.Dispose()
$guide=@()
if(Test-Path -LiteralPath Svara-3.2-Guide.html){ $guide=@("/resource:Svara-3.2-Guide.html,Guide") }
& "$fx\csc.exe" @guide /nologo /codepage:65001 /target:winexe /platform:x64 /optimize+ /win32icon:Svara.ico /out:Svara.exe "/r:$wpf\WindowsBase.dll" "/r:$wpf\PresentationCore.dll" "/r:$wpf\PresentationFramework.dll" /r:System.Xaml.dll /r:System.Core.dll /r:System.IO.Compression.dll *.cs
if($LASTEXITCODE -ne 0){exit $LASTEXITCODE}
