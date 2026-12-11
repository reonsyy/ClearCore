@echo off
set "EXE_PATH=%~dp0..\Savero.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0Savero.exe"
echo Running Savero in silent mode...
"%EXE_PATH%" --silent
echo Done!
timeout /t 3
exit
