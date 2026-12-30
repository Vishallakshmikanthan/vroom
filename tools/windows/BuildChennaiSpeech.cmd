@echo off
setlocal
pushd "%~dp0..\.."
for /f "tokens=*" %%i in ('"%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath') do set "VS=%%i"
call "%VS%\VC\Auxiliary\Build\vcvars64.bat" || exit /b 1
if not exist .local mkdir .local
if not exist VroomUnity\Assets\Chennai\Plugins\x86_64 mkdir VroomUnity\Assets\Chennai\Plugins\x86_64
cl /nologo /O2 /MT /EHsc /LD /DUNICODE /D_UNICODE /Fo.local\ChennaiSpeech.obj tools\windows\ChennaiSpeech.cpp /link /IMPLIB:.local\ChennaiSpeech.lib /OUT:VroomUnity\Assets\Chennai\Plugins\x86_64\ChennaiSpeech.dll ole32.lib sapi.lib shlwapi.lib uuid.lib advapi32.lib
set "RESULT=%ERRORLEVEL%"
popd
exit /b %RESULT%
