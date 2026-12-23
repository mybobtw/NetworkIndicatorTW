@echo off
rem Build the x64 exe with the in-box csc.exe, sign it, write SHA256SUMS.txt.
rem SIGN_NAME = certificate subject in CurrentUser\My. SIGN_NAME=none skips signing.
setlocal DisableDelayedExpansion
cd /d "%~dp0"
if not defined SIGN_NAME set "SIGN_NAME=NetworkIndicatorTW"
set "SYS=%SystemRoot%\System32"
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
set "OUT=build\NetworkIndicatorTW.exe"
if not exist "%CSC%" (
    echo [ERROR] csc.exe not found. Install .NET Framework 4.x.
    exit /b 1
)
rem Robocopy stamps its error line as YYYY/MM/DD HH:MM:SS in every locale. "|" is an invalid source, nothing is copied.
set "STAMP="
for /f "tokens=1-6 delims=/: " %%a in ('%SYS%\robocopy.exe "|" . /l /njh /r:0 /w:0 ^| %SYS%\findstr.exe /r "^20[0-9][0-9]/"') do (
    set "STAMP=%%a%%b%%c_%%d%%e%%f"
    set "YYYY=%%a"
    set "MMDD=1%%b%%c"
    set "HHMM=1%%d%%e"
    set "SS=1%%f"
)
if not defined STAMP (
    echo [ERROR] Cannot read the system time.
    exit /b 1
)
set /a MMDD-=10000, HHMM-=10000, SS-=100
set "NUMVER=%YYYY%.%MMDD%.%HHMM%.%SS%"
if not exist build mkdir build
del /q "%OUT%" build\SHA256SUMS.txt 2>nul
if exist "%OUT%" (
    echo [ERROR] %OUT% is in use. Exit the program from its tray icon first.
    exit /b 1
)
> build\Version.cs echo [assembly: System.Reflection.AssemblyVersion("%NUMVER%")]
>>build\Version.cs echo [assembly: System.Reflection.AssemblyFileVersion("%NUMVER%")]
>>build\Version.cs echo [assembly: System.Reflection.AssemblyInformationalVersion("%STAMP%")]
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /warn:4 /nowarn:1607 /codepage:65001 /win32manifest:src\NetworkIndicatorTW.manifest /win32icon:src\app.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:%OUT% src\NetworkIndicatorTW.cs src\AssemblyInfo.cs build\Version.cs
set "RC=%ERRORLEVEL%"
del /q build\Version.cs
if not "%RC%"=="0" exit /b 1
set "SIGNTOOL="
for /d %%D in ("%ProgramFiles(x86)%\Windows Kits\10\bin\10.*") do if exist "%%D\x64\signtool.exe" set "SIGNTOOL=%%D\x64\signtool.exe"
if /i "%SIGN_NAME%"=="none" (
    echo [WARN] SIGN_NAME=none, the exe is NOT signed.
) else (
    "%SIGNTOOL%" sign /fd SHA256 /s My /n "%SIGN_NAME%" /d "NetworkIndicatorTW" /du "https://github.com/mybobtw/NetworkIndicatorTW" /tr http://timestamp.digicert.com /td SHA256 "%OUT%" || exit /b 1
)
set "HASH="
for /f "skip=1 delims=" %%H in ('%SYS%\certutil.exe -hashfile "%OUT%" SHA256') do if not defined HASH set "HASH=%%H"
if not defined HASH exit /b 1
> build\SHA256SUMS.txt echo %HASH: =% *NetworkIndicatorTW.exe
type build\SHA256SUMS.txt
echo Build OK: %OUT% version %STAMP%
exit /b 0
