@echo off
REM NØVA OS - Post-install Welcome launcher
REM Runs once after OOBE completes
if exist "C:\ProgramData\NovaOS\welcome.completed" goto :end
start "" "C:\Program Files\NovaOS\NovaOS.Welcome.exe"
:end
