$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
& "$env:windir\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /out:..\Package32.exe ..\Package32.cs
if($LASTEXITCODE -ne 0){throw 'MSI builder compile failed'}
makecab.exe Svara.exe studio.cab | Out-Null
if($LASTEXITCODE -ne 0){throw 'Compression failed'}
& ..\Package32.exe
if($LASTEXITCODE -ne 0){throw 'MSI creation failed'}
$check=New-Item -ItemType Directory -Path ('check-'+[guid]::NewGuid().ToString('N'))
expand.exe embedded.cab -F:* $check.FullName | Out-Null
$binary=Get-ChildItem -LiteralPath $check.FullName -File
if((Get-FileHash $binary.FullName).Hash -ne (Get-FileHash Svara.exe).Hash){throw 'Payload mismatch'}
Write-Output "Embedded application verified against tested binary"
Get-FileHash Svara.exe,Svara-Studio-3.2.msi | Format-List Hash,Path
