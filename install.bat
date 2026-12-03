@echo off
title FileLock Pro Installer
cd /d "%~dp0"

REM Check admin privileges
net session >nul 2>&1
if %errorLevel% == 0 (
    goto :install
) else (
    echo Requesting admin privileges...
    powershell -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

:install
echo ========================================
echo   FileLock Pro - Installer
echo ========================================
echo.

set "INSTALL_DIR=%ProgramFiles%\FileLockPro"
set "EXE=%INSTALL_DIR%\FileLockPro.UI.exe"
set "ICO=%INSTALL_DIR%\lock.ico"

REM Create install directory
if not exist "%INSTALL_DIR%" mkdir "%INSTALL_DIR%"

REM Copy and extract files
echo [1/3] Installing files...
copy /Y "FileLockPro-Package.zip" "%INSTALL_DIR%\package.zip" >nul 2>&1
powershell -Command "Expand-Archive -Path '%INSTALL_DIR%\package.zip' -DestinationPath '%INSTALL_DIR%' -Force"
del "%INSTALL_DIR%\package.zip" >nul 2>&1

REM Copy icon
copy /Y "assets\lock.ico" "%INSTALL_DIR%\lock.ico" >nul 2>&1
echo Done.

REM Register right-click menu via PowerShell
echo [2/3] Registering right-click menu...
powershell -Command ^
    "$exe = '%EXE%';" ^
    "$ico = '%ICO%';" ^
    "$lockLabel = 'FileLock Pro ' + [char]0x9501 + [char]0x5B9A;" ^
    "$unlockLabel = 'FileLock Pro ' + [char]0x89E3 + [char]0x9501;" ^
    "$roots = @('HKCU:\SOFTWARE\Classes');" ^
    "foreach ($root in $roots) {" ^
    "  $dirLock = New-Item -Path ($root + '\Directory\shell\FileLockProLock') -Force;" ^
    "  $dirLock.SetValue('', $lockLabel);" ^
    "  $dirLock.SetValue('Icon', $ico);" ^
    "  $cmd = New-Item -Path ($root + '\Directory\shell\FileLockProLock\command') -Force;" ^
    "  $cmd.SetValue('', ('\"' + $exe + '\" --lock \"%%1\"'));" ^
    "  $dirUnlock = New-Item -Path ($root + '\Directory\shell\FileLockProUnlock') -Force;" ^
    "  $dirUnlock.SetValue('', $unlockLabel);" ^
    "  $dirUnlock.SetValue('Icon', $ico);" ^
    "  $cmd2 = New-Item -Path ($root + '\Directory\shell\FileLockProUnlock\command') -Force;" ^
    "  $cmd2.SetValue('', ('\"' + $exe + '\" --unlock \"%%1\"'));" ^
    "  $fileLock = New-Item -Path ($root + '\*\shell\FileLockProLock') -Force;" ^
    "  $fileLock.SetValue('', $lockLabel);" ^
    "  $fileLock.SetValue('Icon', $ico);" ^
    "  $cmd3 = New-Item -Path ($root + '\*\shell\FileLockProLock\command') -Force;" ^
    "  $cmd3.SetValue('', ('\"' + $exe + '\" --lock \"%%1\"'));" ^
    "  $fileUnlock = New-Item -Path ($root + '\*\shell\FileLockProUnlock') -Force;" ^
    "  $fileUnlock.SetValue('', $unlockLabel);" ^
    "  $fileUnlock.SetValue('Icon', $ico);" ^
    "  $cmd4 = New-Item -Path ($root + '\*\shell\FileLockProUnlock\command') -Force;" ^
    "  $cmd4.SetValue('', ('\"' + $exe + '\" --unlock \"%%1\"'));" ^
    "}"
echo Done.

REM Create shortcuts with icon
echo [3/3] Creating shortcuts...
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut([Environment]::GetFolderPath('Desktop') + '\FileLock Pro.lnk'); $s.TargetPath = '%EXE%'; $s.WorkingDirectory = '%INSTALL_DIR%'; $s.IconLocation = '%ICO%'; $s.Save()"
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut([Environment]::GetFolderPath('StartMenu') + '\Programs\FileLock Pro.lnk'); $s.TargetPath = '%EXE%'; $s.WorkingDirectory = '%INSTALL_DIR%'; $s.IconLocation = '%ICO%'; $s.Save()"
REM Uninstaller shortcut
powershell -Command "$ws = New-Object -ComObject WScript.Shell; $s = $ws.CreateShortcut([Environment]::GetFolderPath('StartMenu') + '\Programs\Uninstall FileLock Pro.lnk'); $s.TargetPath = '%INSTALL_DIR%\FileLockPro-Uninstaller.exe'; $s.WorkingDirectory = '%INSTALL_DIR%'; $s.IconLocation = '%ICO%'; $s.Save()"
echo Done.

echo.
echo ========================================
echo   Installation Complete!
echo ========================================
echo.
echo Installed to: %INSTALL_DIR%
echo Right-click menu: Registered
echo Desktop shortcut: Created
echo Start menu: Created
echo.
echo Now you can:
echo   - Right-click any folder/file - Lock or Unlock
echo   - Open FileLock Pro from Desktop or Start Menu
echo.
pause
