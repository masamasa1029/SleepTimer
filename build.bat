@echo off
rem Build SleepTimer.exe with the C# compiler that ships with Windows.
rem No Visual Studio or .NET SDK is required.
setlocal
cd /d "%~dp0"
set CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe
if not exist "%CSC%" set CSC=%WINDIR%\Microsoft.NET\Framework\v4.0.30319\csc.exe
if not exist "%CSC%" (
    echo csc.exe was not found.
    exit /b 1
)
"%CSC%" /nologo /target:winexe /platform:anycpu /optimize+ ^
    /out:SleepTimer.exe ^
    /win32manifest:SleepTimer.manifest ^
    /win32icon:SleepTimer.ico ^
    /reference:System.dll ^
    /reference:System.Drawing.dll ^
    /reference:System.Windows.Forms.dll ^
    SleepTimer.cs
exit /b %ERRORLEVEL%
