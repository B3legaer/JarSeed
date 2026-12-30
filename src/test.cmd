@echo off
setlocal
cd /d "%~dp0.."
JarGPU.exe --probe || exit /b 1
rem Synthetic seed zero, first three upper-23-bit words.
set "f=%TEMP%\JarSeed-test-%RANDOM%-%RANDOM%.txt"
> "%f%" (
 echo 1508949 1508950
 echo 518034 518035
 echo 2047153 2047154
)
JarGPU.exe "%f%" 0 257 128 auto | findstr /x /c:"seed=0 cursor=0"
set "rc=%errorlevel%"
del "%f%"
exit /b %rc%
