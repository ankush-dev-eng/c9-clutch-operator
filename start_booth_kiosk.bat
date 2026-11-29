@echo off
title Cloud9 Clutch Operator - Booth Kiosk Watchdog
color 0b

echo ======================================================================
echo           CLOUD9 CLUTCH OPERATOR - BOOTH KIOSK SUPERVISOR
echo ======================================================================
echo [INFO] Initializing Kiosk Watchdog Environment...
echo [INFO] Display Mode: 1080p Borderless Windowed (-popupwindow)
echo [INFO] Operator Exit Key: Hold Ctrl + Shift + Q for 3 seconds
echo [INFO] Watchdog Auto-Restart: Active on unexpected termination
echo ======================================================================

:: Determine Game Executable Path
set EXE_PATH=""
if exist "build\StandaloneWindows64\c9_clutch_operator.exe" (
    set EXE_PATH="build\StandaloneWindows64\c9_clutch_operator.exe"
) else if exist "c9_clutch_operator.exe" (
    set EXE_PATH="c9_clutch_operator.exe"
) else if exist "unity\Build\c9_clutch_operator.exe" (
    set EXE_PATH="unity\Build\c9_clutch_operator.exe"
)

if %EXE_PATH%=="" (
    echo [ERROR] Game binary not found at default build paths.
    echo Expected: build\StandaloneWindows64\c9_clutch_operator.exe
    echo Please run Unity Build first.
    pause
    exit /b 1
)

echo [INFO] Target Executable: %EXE_PATH%

:KioskLoop
echo [%date% %time%] [WATCHDOG] Launching Cloud9 Clutch Operator...
%EXE_PATH% -popupwindow -screen-width 1920 -screen-height 1080 -screen-fullscreen 0 -logFile "%USERPROFILE%\AppData\LocalLow\Cloud9\C9ClutchOperator\Player.log"

set EXIT_CODE=%ERRORLEVEL%
echo [%date% %time%] [WATCHDOG] Process terminated with Exit Code: %EXIT_CODE%

:: If exit code was intentional quit (or user broke execution), prompt or allow restart
timeout /t 2 /nobreak >nul
echo [%date% %time%] [WATCHDOG] Relaunching in 3 seconds (Press Ctrl+C to stop supervisor)...
timeout /t 3
goto KioskLoop
