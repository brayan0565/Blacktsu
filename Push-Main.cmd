@echo off
setlocal DisableDelayedExpansion
cd /d "%~dp0" || goto erreur
if not exist ".git" goto erreur
powershell -NoProfile -Command "if ((git symbolic-ref --short HEAD) -cne 'main') { exit 1 }" || goto erreur
git remote get-url --push --all origin | powershell -NoProfile -Command "$urls = @($input); if ($urls.Count -ne 1 -or $urls[0] -notmatch '^(https://github\.com/|git@github\.com:)brayan0565/Blacktsu(\.git)?$') { exit 1 }"
if errorlevel 1 goto erreur
git rev-parse -q --verify MERGE_HEAD >nul && goto conflit
git diff --quiet --diff-filter=U || goto conflit
git fetch origin refs/heads/main || goto erreur
git add -A -- . || goto erreur
git diff --cached --quiet
if errorlevel 2 goto erreur
if errorlevel 1 (
    git commit -m "Mise a jour de Blacktsu" || goto erreur
)
git merge --no-edit FETCH_HEAD
if errorlevel 1 (
    git rev-parse -q --verify MERGE_HEAD >nul && goto conflit
    goto erreur
)
powershell -NoProfile -Command "$files = git log --full-history -m --format= --name-only --diff-filter=AMT --no-renames FETCH_HEAD..HEAD -- ':(glob,icase)**/7952987a/**' ':(icase)Push-Main.cmd'; if ($LASTEXITCODE -ne 0 -or $files) { exit 1 }"
if errorlevel 1 (
    echo Envoi bloque. Verifie les commits locaux pour 7952987A ou Push-Main.cmd.
    pause
    exit /b 1
)
git push origin refs/heads/main:refs/heads/main || goto erreur
echo Blacktsu est a jour sur GitHub.
pause
exit /b 0

:conflit
echo Fusion en attente. Envoi interrompu pour proteger tes modifications.
echo Consulte git status et termine la fusion avant de relancer.
pause
exit /b 1

:erreur
echo Echec. Verifie Git, la branche main et origin vers brayan0565/Blacktsu.
echo Si GitHub refuse le push, verifie les changements distants avant de relancer.
pause
exit /b 1
