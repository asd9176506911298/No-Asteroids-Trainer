@echo off
rem Builds dist\NaTrainer.exe with the C# compiler that ships with Windows (.NET Framework 4.x). Nothing to install.
setlocal
set "CSC=%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" (
  echo .NET Framework 4 compiler not found: %CSC%
  exit /b 1
)
if not exist dist mkdir dist
"%CSC%" /nologo /target:winexe /platform:x64 /optimize+ /out:dist\NaTrainer.exe ^
  /r:System.Web.Extensions.dll /r:System.Management.dll /r:System.Windows.Forms.dll /r:System.Drawing.dll ^
  /resource:src\agent.js,agent.js src\*.cs
if errorlevel 1 exit /b 1
echo.
echo Built dist\NaTrainer.exe
certutil -hashfile dist\NaTrainer.exe SHA256
