@echo off
cd /d "%~dp0"
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
nvcc -O3 -arch=sm_120 -std=c++17 search.cu -o ../JarGPU.exe
