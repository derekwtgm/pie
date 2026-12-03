@echo off
rem EightMax 5.23: allow mwcli.exe if Defender flags it (one exclusion for that one file, checked against the 5.23 hash).
cd /d "%~dp0"
if not exist "Run 5.11 to 5.23 validation.bat" (
  echo Put this file and allow-mwcli-5.23.ps1 in the EightMax folder, beside "Run 5.11 to 5.23 validation.bat".
  pause & exit /b 1
)
echo Windows will ask for administrator permission to add one Defender exclusion for mwcli.exe.
powershell -NoProfile -ExecutionPolicy Bypass -Command "$p = Start-Process powershell -Verb RunAs -Wait -PassThru -ArgumentList '-NoProfile','-ExecutionPolicy','Bypass','-Command','& ''%~dp0allow-mwcli-5.23.ps1'' *> ''%~dp0allow-mwcli-5.23.log''; exit $LASTEXITCODE'; exit $p.ExitCode"
set rc=%errorlevel%
type "%~dp0allow-mwcli-5.23.log"
echo.
if "%rc%"=="0" (echo Done. Now run "Run 5.11 to 5.23 validation.bat".) else (echo Stopped ^(code %rc%^).)
pause
exit /b %rc%
