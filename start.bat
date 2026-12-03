@echo off
title FileLock Pro
cd /d "%~dp0"

net session >nul 2>&1
if %errorLevel% == 0 (
    goto :run
) else (
    echo Requesting admin privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

:run
start "" "%~dp0src\FileLockPro.UI\bin\Release\net10.0-windows\FileLockPro.UI.exe"
echo FileLock Pro started. Run as Administrator for Lock feature.
echo.
pause
