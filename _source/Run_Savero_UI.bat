@echo off
set "EXE_PATH=%~dp0..\Savero.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0Savero.exe"
start "" "%EXE_PATH%"
exit
