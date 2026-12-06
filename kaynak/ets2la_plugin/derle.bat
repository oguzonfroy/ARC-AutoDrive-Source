@echo off
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat" >nul
cd /d "%~dp0"
set C=C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\Common7\IDE\CommonExtensions\Microsoft\CMake
set PATH=%PATH%;%C%\Ninja
"%C%\CMake\bin\cmake.exe" -S . -B out -G Ninja -DCMAKE_BUILD_TYPE=Release || exit /b 1
"%C%\CMake\bin\cmake.exe" --build out || exit /b 1
