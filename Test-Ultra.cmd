@echo off
setlocal
powershell -NoProfile -ExecutionPolicy Bypass -File "%~dp0Test-Ultra.ps1"
if errorlevel 1 pause
