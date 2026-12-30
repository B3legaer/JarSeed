@echo off
cd /d "%~dp0"
call "C:\Program Files (x86)\Microsoft Visual Studio\2022\BuildTools\VC\Auxiliary\Build\vcvars64.bat"
if errorlevel 1 exit /b 1
nvcc -O3 -std=c++17 -cudart static ^
 -gencode=arch=compute_86,code=sm_86 ^
 -gencode=arch=compute_89,code=sm_89 ^
 -gencode=arch=compute_120,code=sm_120 ^
 search.cu -o ../JarGPU.exe
exit /b %errorlevel%
