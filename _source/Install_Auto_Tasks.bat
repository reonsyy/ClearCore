@echo off
echo ========================================================
echo  Installing Savero Startup and Shutdown Tasks...
echo ========================================================

set "EXE_PATH=%~dp0..\Savero.exe"
if not exist "%EXE_PATH%" set "EXE_PATH=%~dp0Savero.exe"

schtasks.exe /create /tn "Savero_Startup" /tr "\"%EXE_PATH%\" --silent" /sc onlogon /rl highest /f
schtasks.exe /create /tn "Savero_Shutdown" /tr "\"%EXE_PATH%\" --silent" /sc onevent /ec System /mo "*[System[(EventID=1074)]]" /rl highest /f

:: Remove legacy Backuper tasks if present
schtasks.exe /delete /tn "Backuper_Startup" /f >nul 2>&1
schtasks.exe /delete /tn "Backuper_Shutdown" /f >nul 2>&1

echo.
echo Tasks installed successfully!
pause
