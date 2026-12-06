@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
cl /nologo /EHsc /O2 /std:c++17 /utf-8 /I ..\src\processing\ffb servo_test.cpp /Fo:..\out\ /Fe:..\out\servo_test.exe
