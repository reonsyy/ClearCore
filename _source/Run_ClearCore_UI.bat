@echo off
set "EXE_PATH=%~dp0..\ClearCore.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0ClearCore.exe"
start "" "%EXE_PATH%"
exit
