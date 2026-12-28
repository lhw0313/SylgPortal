@echo off
setlocal enabledelayedexpansion
set "FW=C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
set "CSC="
for /d %%d in ("%ProgramFiles%\dotnet\sdk\*") do set "CSC=%%d\Roslyn\bincore\csc.dll"
if not exist "!CSC!" (
  echo Roslyn csc.dll not found. Please install .NET SDK.
  exit /b 1
)
if not exist "bin" mkdir bin
dotnet "!CSC!" -nologo -target:winexe -optimize+ -codepage:65001 -out:bin\SylgPortal.exe -nostdlib+ ^
  -r:"%FW%\mscorlib.dll" -r:"%FW%\System.dll" -r:"%FW%\System.Core.dll" ^
  -r:"%FW%\System.Drawing.dll" -r:"%FW%\System.Windows.Forms.dll" ^
  -r:"%FW%\System.Web.Extensions.dll" -r:"%FW%\System.Security.dll" ^
  SylgPortal\*.cs Properties\*.cs
if errorlevel 1 exit /b 1
echo Build OK: bin\SylgPortal.exe
