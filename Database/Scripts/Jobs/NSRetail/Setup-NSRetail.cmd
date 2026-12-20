@echo off
setlocal
cd /d "%~dp0" || exit /b 1
set "NSRETAIL_SETUP=%~dp0Setup-NSRetail.ps1"
"%SystemRoot%\System32\WindowsPowerShell\v1.0\powershell.exe" -NoProfile -Command "try { $p = Start-Process -FilePath (Join-Path $PSHOME 'powershell.exe') -Verb RunAs -ArgumentList ('-NoProfile -ExecutionPolicy RemoteSigned -File ' + [char]34 + $env:NSRETAIL_SETUP + [char]34 + ' -PauseAtEnd') -Wait -PassThru; exit $p.ExitCode } catch { Write-Host $_; exit 1 }"
if not errorlevel 1 exit /b 0
echo Setup failed or elevation was cancelled.
pause
exit /b 1
