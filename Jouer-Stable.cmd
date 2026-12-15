@echo off
setlocal
set "BLACKTSU_CHOOSER_SWITCH="
if /i "%~1"=="--changer" set "BLACKTSU_CHOOSER_SWITCH=-Changer"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Choisir-Jeu.ps1" -Stable %BLACKTSU_CHOOSER_SWITCH%
exit /b %ERRORLEVEL%
