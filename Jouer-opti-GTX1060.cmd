@echo off
setlocal
cd /d "%~dp0" || (echo Dossier Blacktsu introuvable.& pause& exit /b 1)
set "CHANGE="
set "BLACKTSU_SANS_FG="
if /i "%~1"=="--sans-fg" set "BLACKTSU_SANS_FG=1"
if /i "%~1"=="--changer" set "CHANGE=-Changer"
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Choisir-Jeu-GTX1060.ps1" %CHANGE%
if errorlevel 1 (
 echo.
 echo Le lanceur a rencontre une erreur.
 pause
)
exit /b %ERRORLEVEL%
