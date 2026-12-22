@echo off
setlocal
cd /d "%~dp0"
set "VSWHERE=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer\vswhere.exe"
if not exist "%VSWHERE%" goto missing
for /f "usebackq tokens=*" %%i in (`"%VSWHERE%" -latest -products * -requires Microsoft.VisualStudio.Component.VC.Tools.x86.x64 -property installationPath`) do set "VSROOT=%%i"
if not defined VSROOT goto missing
call "%VSROOT%\VC\Auxiliary\Build\vcvars32.bat" || exit /b 1
python tools\assets.py || exit /b 1
if not exist dist mkdir dist
pushd build
ml /nologo /c /coff ..\src\progression\Circuit.asm || exit /b 1
python ..\tools\circuit.py || exit /b 1
set "LIBS=opengl32.lib glu32.lib winmm.lib xinput.lib user32.lib gdi32.lib"
cl /nologo /std:c++17 /EHsc /O2 /MT /I. /LD ..\src\graphics\Rally.cpp ..\src\input\Controllers.cpp /link dinput8.lib dxguid.lib /DEF:..\src\graphics\Rally020.def /OUT:Rally020.dll %LIBS% || exit /b 1
cl /nologo /std:c++17 /EHsc /O2 /MT /I. /I..\src\graphics ..\tests\Smoke.cpp /link /OUT:Smoke.exe %LIBS% || exit /b 1
Smoke.exe || exit /b 1
popd
set "CSC=%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /platform:x86 /main:AssignmentTests /out:build\AssignmentTests.exe tests\AssignmentTests.cs src\launcher\Launcher.cs src\launcher\Players.cs || exit /b 1
build\AssignmentTests.exe || exit /b 1
"%CSC%" /nologo /codepage:65001 /platform:x86 /target:winexe /win32icon:build\Rally.ico /resource:build\Circuit.bin,Circuit.bin /resource:build\icon.png,icon.png /resource:build\Rally020.dll,Rally020.dll /resource:src\launcher\default.ini,default.ini "/out:dist\Rally Recharged.exe" src\launcher\Launcher.cs src\launcher\Players.cs || exit /b 1
copy /y docs\PlayerGuide.txt dist\README.txt >nul
copy /y LICENSE dist\LICENSE.txt >nul
echo Built dist\Rally Recharged.exe
exit /b 0
:missing
echo Install Visual Studio Build Tools with Desktop development with C++.
exit /b 1
