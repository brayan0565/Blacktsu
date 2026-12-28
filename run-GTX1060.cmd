@echo off
setlocal
cd /d "%~dp0" || (echo Dossier Blacktsu introuvable.& pause& exit /b 1)
set "LARP_DATA_DIR=%~dp0data"
set "LARP_CACHE_DIR=%~dp0cache"
set "LARP_INFLATE_CACHE_MB=256"

set "GAME_EXE=%BLACKTSU_SELECTED_EXE%"
if not defined GAME_EXE (
 if exist "%~dp0game-path.txt" (
  for /f "usebackq delims=" %%P in (`powershell -NoProfile -Command "$c=Get-Content -Raw -LiteralPath '%~dp0game-path.txt' | ConvertFrom-Json; $c.exe"`) do set "GAME_EXE=%%P"
 )
)
if not defined GAME_EXE (echo Chemin du jeu manquant. Lance Jouer-GTX1060.cmd.& pause& exit /b 1)
if not exist "%GAME_EXE%" (echo Executable introuvable : "%GAME_EXE%"& echo Lance Jouer-GTX1060.cmd --changer.& pause& exit /b 1)
if not exist "%~dp0Blacktsu.exe" (echo Blacktsu.exe est introuvable dans "%~dp0".& pause& exit /b 1)

if exist "%~dp0fsr\amd_fidelityfx_loader_dx12.dll" set "LARP_FSR_PATH=%~dp0fsr"

rem Reglages GTX 1060 6 Go, repris du lanceur run-Blacktsu.cmd du depot
set "LARP_RESOLUTION=1280x720"
set "LARP_UPSCALER=fsr"
set "LARP_UPSCALER_SCALE=0.4"
set "LARP_SHARPENING=off"
set "LARP_TEXTURE_DETAIL=0"
set "LARP_FRAME_GENERATOR=mvfg"
set "LARP_FRAME_GENERATION=2x"
if defined BLACKTSU_SANS_FG (
 set "LARP_FRAME_GENERATOR="
 set "LARP_FRAME_GENERATION=off"
)
set "LARP_FG_HUDLESS=1"
set "LARP_FG_TURN_RESET=12"
set "LARP_SKIP_SHADOW_MESH=far"
set "LARP_FRAME_RATE=30"
set "LARP_REFLEX=off"
set "LARP_DISPLAY_MODE=borderless"
set "LARP_PROMPTS=xbox"
set "LARP_FIRST_PERSON=0"
set "LARP_SKIP_INTRO=1"
set "LARP_HITCH_MS=70"

rem Eclairage de remplacement (sans lui, les interieurs sont noirs)
set "LARP_AMBIENT=0.8"
set "LARP_AMBIENT_ASIDE=1"
set "LARP_AMBIENT_LIVE="
if exist "%~dp0ambient-live.txt" set "LARP_AMBIENT_LIVE=%~dp0ambient-live.txt"

rem Carte sans ray tracing : evite le grain blanc en interieur
set "LARP_SKIP_PIPELINES=f22a76fcb967ee59,b58eb3ca6ee46427,f607780aa8e502d0"

if not exist "%~dp0logs" mkdir "%~dp0logs"
set "LOGFILE=%~dp0logs\jeu-gtx1060-%RANDOM%-%RANDOM%.log"
echo Lancement de Blacktsu avec :
echo "%GAME_EXE%"
"%~dp0Blacktsu.exe" run "%GAME_EXE%" --execute --console series-s > "%LOGFILE%" 2>&1
set "GAME_EXIT=%ERRORLEVEL%"
echo.
echo Code de sortie : %GAME_EXIT%
echo Journal : "%LOGFILE%"
if not "%GAME_EXIT%"=="0" echo Blacktsu a rencontre une erreur. Envoie le contenu du journal.
pause
exit /b %GAME_EXIT%
