@echo off
cd /d "%~dp0"
if exist "%~dp0dist\AeroShell7.exe" start "" /wait "%~dp0dist\AeroShell7.exe" --restore-windows11
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0tools\restore-windows11.ps1"
echo.
pause
