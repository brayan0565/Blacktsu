@echo off
setlocal
set "BLACKTSU_MINIMUM=1"
call "%~dp0Jouer-FPS.cmd" %*
exit /b %ERRORLEVEL%
