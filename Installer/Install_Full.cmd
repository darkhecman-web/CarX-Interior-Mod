@echo off
pushd "%~dp0" || exit /b 1
powershell.exe -NoProfile -File ".\CarXFull\Setup.ps1" -Mode Install
if errorlevel 1 echo Operation stopped. Check the message above.
popd
pause
