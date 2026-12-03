@echo off
title FileLock Pro Uninstaller
cd /d "%~dp0"

REM Check admin privileges
net session >nul 2>&1
if %errorLevel% == 0 (
    goto :uninstall
) else (
    echo Requesting admin privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

:uninstall
echo ========================================
echo   FileLock Pro - Uninstaller
echo ========================================
echo.

set "INSTALL_DIR=%ProgramFiles%\FileLockPro"
set "EXE=%INSTALL_DIR%\FileLockPro.UI.exe"

echo [1/3] Removing right-click menu...
reg delete "HKCR\Directory\shell\FileLockProLock" /f >nul 2>&1
reg delete "HKCR\Directory\shell\FileLockProUnlock" /f >nul 2>&1
reg delete "HKCR\*\shell\FileLockProLock" /f >nul 2>&1
reg delete "HKCR\*\shell\FileLockProUnlock" /f >nul 2>&1

echo [2/3] Removing shortcuts...
del /Q "%USERPROFILE%\Desktop\FileLock Pro.lnk" >nul 2>&1
del /Q "%APPDATA%\Microsoft\Windows\Start Menu\Programs\FileLock Pro.lnk" >nul 2>&1

echo [3/3] Removing files...
rd /s /q "%INSTALL_DIR%" >nul 2>&1

echo.
echo ========================================
echo   Uninstallation Complete!
echo ========================================
echo.
pause
