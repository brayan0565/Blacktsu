@echo off
setlocal
cd /d "%~dp0"
set "LARP_DATA_DIR=%~dp0data"
set "LARP_CACHE_DIR=%~dp0cache"
set "LARP_DSTORAGE_CACHE_GB=2"
if exist "%TEMP%\Blacktsu-cache-jeu\blacktsu-cache.ready" if exist "%TEMP%\Blacktsu-cache-jeu\dstorage\index.bin" if exist "%TEMP%\Blacktsu-cache-jeu\dstorage\data.bin" (
    set "LARP_CACHE_DIR=%TEMP%\Blacktsu-cache-jeu"
    set "LARP_DSTORAGE_CACHE_GB=3"
)
set "LARP_INFLATE_CACHE_MB=384"
rem ---------------------------------------------------------------
rem  Pascal (GTX 10) launcher for this package.
rem
rem  First time:  run-Blacktsu.cmd "F:\Games\YourGameFolder"
rem  After that:  run-Blacktsu.cmd            (the folder is remembered)
rem
rem  Everything below is optional; the defaults are the ones tested on a
rem  GTX 1080 Ti. Edit the values, not the commands.
rem ---------------------------------------------------------------

set "GAME=%~1"
set "LARP_RESOLUTION=%~2"

if not defined GAME if defined BLACKTSU_SELECTED_EXE (
    set "GAME_EXE=%BLACKTSU_SELECTED_EXE%"
    goto check_game_exe
)

rem A folder, or the executable itself, or nothing (use the imported one).
if defined GAME (
    if exist "%GAME%\" (
        set "GAMEDIR=%GAME%"
    ) else (
        set "GAMEDIR=%~dp1"
    )
) else (
    if exist "%~dp0game-path.txt" (
        for /f "usebackq delims=" %%p in (`powershell -NoProfile -Command "(Get-Content '%~dp0game-path.txt' -Raw | ConvertFrom-Json).folder"`) do set "GAMEDIR=%%p"
    )
)

if not defined GAMEDIR (
    echo.
    echo   Usage: run-Blacktsu.cmd "F:\Games\YourGameFolder"
    echo          or:  run-Blacktsu.cmd "F:\Games\YourGameFolder\game_scarlett_master.exe"
    echo          or:  .\scripts\import-game.ps1 "F:\Games\YourGameFolder"   ^(once^)
    echo.
    pause
    exit /b 1
)

set "GAME_EXE=%GAMEDIR%\game_scarlett_master.exe"
:check_game_exe
if not exist "%GAME_EXE%" (
    echo   No game_scarlett_master.exe in "%GAMEDIR%"
    echo   Point this at the folder that holds it, or run .\scripts\import-game.ps1
    pause
    exit /b 1
)

if "%LARP_RESOLUTION%"=="" set "LARP_RESOLUTION=1280x720"

rem Bibliotheques locales
if exist "%~dp0fsr\amd_fidelityfx_loader_dx12.dll" set "LARP_FSR_PATH=%~dp0fsr"

rem --- picture -----------------------------------------------------
set "LARP_UPSCALER=fsr"
set "LARP_UPSCALER_SCALE=0.4"
set "LARP_SHARPENING=off"
set "LARP_TEXTURE_DETAIL=0"
set "LARP_FRAME_GENERATOR="
set "LARP_FRAME_GENERATION=off"
set "LARP_FG_HUDLESS=1"
set "LARP_FG_TURN_RESET=8"
rem  Skip emulated mesh draws in the sun shadow cascades.
set "LARP_SKIP_SHADOW_MESH=all"
set "LARP_FRAME_RATE=30"
set "LARP_REFLEX=off"
set "LARP_DISPLAY_MODE=windowed"
set "LARP_PROMPTS=xbox"
set "LARP_FIRST_PERSON=0"

rem --- light -------------------------------------------------------
rem  The indirect-light stand-in. Without these three the resolve never runs
rem  and interiors go dark (and a CPU-read water target can abort the layer).
set "LARP_AMBIENT=0.8"
set "LARP_AMBIENT_ASIDE=1"
if exist "%~dp0ambient-live.txt" set "LARP_AMBIENT_LIVE=%~dp0ambient-live.txt"

rem --- no ray-tracing hardware ---------------------------------------
rem  On a card below ray-tracing tier 1.1 the layer makes every substituted
rem  ray-tracing site miss by itself, so the lighting passes still run. These
rem  three indirect-light programs walk structures nothing builds: skipping
rem  them avoids the white grain they leave indoors.
set "LARP_SKIP_PIPELINES=f22a76fcb967ee59,b58eb3ca6ee46427,f607780aa8e502d0"

rem --- intro -------------------------------------------------------
rem  Straight to the menu: the intro movie is skipped, story cutscenes
rem  are not. Set to 0 to watch the intro. LARP_SKIP_BINK=1 would skip
rem  every movie, including cutscenes.
set "LARP_SKIP_INTRO=1"

rem --- diagnostics -------------------------------------------------
set "LARP_HITCH_MS=90"

rem Avoid starting a second instance while its log is open.
powershell -NoProfile -Command "if (Get-Process -Name Blacktsu -ErrorAction SilentlyContinue) { exit 1 }"
if errorlevel 1 (
    echo Blacktsu est deja ouvert. Reviens au jeu avec Alt+Tab.
    echo Pour redemarrer, ferme le jeu avant de relancer.
    exit /b 0
)

call :init_settings "%~dp0data\7952987A" "%~dp0settings-standard.ini"
if errorlevel 1 exit /b 1
set "BLACKTSU_LOG=jeu-fps-%RANDOM%-%RANDOM%.log"
if defined BLACKTSU_MINIMUM (
    call :init_settings "%~dp0data-minimum\7952987A" "%~dp0settings-minimum.ini"
    if errorlevel 1 exit /b 1
    for %%D in (saves storage) do (
        if not exist "%~dp0data-minimum\7952987A\%%D\." (
            if not exist "%~dp0data\7952987A\%%D\." mkdir "%~dp0data\7952987A\%%D"
            mklink /J "%~dp0data-minimum\7952987A\%%D" "%~dp0data\7952987A\%%D" >nul
            if errorlevel 1 (
                echo Impossible de partager %%D. Le dossier Blacktsu doit etre sur un volume NTFS accessible en ecriture.
                exit /b 1
            )
        )
    )
    set "LARP_DATA_DIR=%~dp0data-minimum"
    set "LARP_UPSCALER_SCALE="
    set "BLACKTSU_LOG=jeu-minimum-%RANDOM%-%RANDOM%.log"
)
if defined BLACKTSU_STABLE (
    set "LARP_DRAW_SCALE=30%%"
    set "LARP_CROWD_DENSITY=0%%"
    set "BLACKTSU_LOG=jeu-stable-%RANDOM%-%RANDOM%.log"
)
"%~dp0Blacktsu.exe" run "%GAME_EXE%" --execute --console series-s > "%~dp0%BLACKTSU_LOG%" 2>&1
set "CODE_JEU=%ERRORLEVEL%"
if not "%CODE_JEU%"=="0" (
    echo Le jeu s'est arrete. Consulte %BLACKTSU_LOG%.
    pause
)
exit /b %CODE_JEU%

:init_settings
if exist "%~1\settings.ini" exit /b 0
if not exist "%~1\." mkdir "%~1"
copy /-Y "%~2" "%~1\settings.ini" <nul >nul
if exist "%~1\settings.ini" exit /b 0
echo Impossible de creer "%~1\settings.ini".
exit /b 1
