# Targets .NET Framework 4.0 (XP SP3 needs .NET 4.0 installed; Win7+ / Server 2016 have 4.x built in)
$csc = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$args0 = '/nologo','/target:winexe','/optimize+','/codepage:65001','/win32manifest:NetworkIndicatorTW.manifest','/out:NetworkIndicatorTW.exe','/r:System.Windows.Forms.dll','/r:System.Drawing.dll'
if (-not (Test-Path app.ico)) { & $csc $args0 NetworkIndicatorTW.cs; powershell -NoProfile -ExecutionPolicy Bypass -File "$PSScriptRoot\makeico.ps1" }
& $csc $args0 '/win32icon:app.ico' NetworkIndicatorTW.cs
