@echo off
cd /d "%~dp0"
"%windir%\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /codepage:65001 /optimize+ /platform:x64 /target:winexe /resource:icons.bin,icons /out:..\JarSeed.exe ImageRead.cs Capture.cs App.cs
