@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || exit /b 1
set "BLACKTSU_CHOOSER_SWITCH="
set "BLACKTSU_SANS_FG="
if /i "%~1"=="--sans-fg" set "BLACKTSU_SANS_FG=1"
if /i "%~1"=="--changer" set "BLACKTSU_CHOOSER_SWITCH=-Changer"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Choisir-Jeu.ps1" %BLACKTSU_CHOOSER_SWITCH%
exit /b %ERRORLEVEL%
