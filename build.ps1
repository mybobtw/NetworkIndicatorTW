# Targets .NET Framework 4.0 (XP SP3 needs .NET 4.0 installed; Win7+ / Server 2016 have 4.x built in)
# Source in src\, output exe in build\
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$src = Join-Path $PSScriptRoot 'src'
$out = Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force $out | Out-Null
$args0 = '/nologo','/target:winexe','/optimize+','/codepage:65001',"/win32manifest:$src\NetworkIndicatorTW.manifest","/out:$out\NetworkIndicatorTW.exe",'/r:System.Windows.Forms.dll','/r:System.Drawing.dll'
$cs = "$src\NetworkIndicatorTW.cs"
if (-not (Test-Path "$src\app.ico")) { & $csc $args0 $cs; powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\makeico.ps1" }
& $csc $args0 "/win32icon:$src\app.ico" $cs
