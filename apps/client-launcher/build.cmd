@echo off
setlocal
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo Could not find csc.exe from .NET Framework 4.x
  exit /b 1
)
set "ICON=%~dp0..\..\assets\StellarisNakama.ico"
if not exist "%ICON%" (
  echo Could not find the application icon: %ICON%
  exit /b 1
)
"%CSC%" /nologo /target:winexe /codepage:65001 /r:System.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll /win32icon:"%ICON%" /out:"%~dp0StellarisLanLauncher.exe" "%~dp0StellarisLanLauncher.cs" "%~dp0UiText.cs"
if errorlevel 1 (
  echo Build failed.
  pause
  exit /b 1
)
echo Built %~dp0StellarisLanLauncher.exe
