@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || goto erreur
if not exist ".git" goto erreur
powershell -NoProfile -Command "if ((git symbolic-ref --short HEAD) -cne 'main') { exit 1 }" || goto erreur
git remote get-url --push --all origin | powershell -NoProfile -Command "$urls = @($input); if ($urls.Count -ne 1 -or $urls[0] -notmatch '^(https://github\.com/|git@github\.com:)brayan0565/Blacktsu(\.git)?$') { exit 1 }"
if errorlevel 1 goto erreur
git add -A -- . || goto erreur
git diff --cached --quiet
if errorlevel 2 goto erreur
if errorlevel 1 (
    git commit -m "Mise a jour de Blacktsu" || goto erreur
)
git push origin refs/heads/main:refs/heads/main || goto erreur
echo Blacktsu est a jour sur GitHub.
pause
exit /b 0

:erreur
echo Echec. Verifie Git, la branche main et origin vers brayan0565/Blacktsu.
echo Si GitHub refuse le push, verifie les changements distants avant de relancer.
pause
exit /b 1
