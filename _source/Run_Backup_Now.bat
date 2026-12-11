@echo off
set "EXE_PATH=%~dp0..\ClearCore.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0ClearCore.exe"
echo Running ClearCore in silent mode...
"%EXE_PATH%" --silent
echo Done!
timeout /t 3
exit
