@echo off
setlocal
cd /d "%~dp0"
if not exist dist mkdir dist
set "CSC=%SystemRoot%\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if not exist "%CSC%" set "CSC=%SystemRoot%\Microsoft.NET\Framework\v4.0.30319\csc.exe"
"%CSC%" /nologo /codepage:65001 /target:winexe /optimize+ /out:dist\ImageCleaner.exe src\*.cs
exit /b %errorlevel%
