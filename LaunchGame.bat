@echo off
title Commaze - Twitch Launcher

cd /d "%~dp0"

echo ========================================
echo       COMMAZE - TWITCH LAUNCHER
echo ========================================
echo.

powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0Tools\Twitch\TwitchAuth.ps1"

if errorlevel 1 (
    echo.
    echo Twitch authentication failed.
    pause
    exit /b 1
)

exit /b 0