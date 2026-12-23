@echo off
setlocal
powershell.exe -NoLogo -NoProfile -ExecutionPolicy Bypass -File "%~dp0ReleasePOS.ps1" %*
set "result=%errorlevel%"
if "%~1"=="" pause
exit /b %result%
