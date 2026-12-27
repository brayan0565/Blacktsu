$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$test = Join-Path $env:TEMP ('Blacktsu-test-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $test | Out-Null
Push-Location $test
try {
    Copy-Item -LiteralPath (Join-Path $root 'Jouer.cmd'),(Join-Path $root 'Choisir-Jeu.ps1') -Destination $test
    # Read-Host suppresses its prompt on redirected stdin. Mark entry into the prompt loop.
    $chooser = (Get-Content .\Choisir-Jeu.ps1 -Raw).Replace('while (!$game) {','while (!$game) { Write-Host "ASK_PATH"')
    Set-Content .\Choisir-Jeu.ps1 -Value $chooser -Encoding UTF8
    $runner = Get-Content -LiteralPath (Join-Path $root 'run-Blacktsu.cmd') -Raw
    $index = $runner.IndexOf('"%~dp0Blacktsu.exe" run')
    if ($index -lt 0) { throw 'Commande de lancement inconnue' }
    $runner = $runner.Substring(0,$index) + (@('set GAME_EXE','set LARP_','exit /b 0') -join [Environment]::NewLine)
    Set-Content -LiteralPath .\run-Blacktsu.cmd -Value $runner -Encoding ASCII
    New-Item -ItemType Directory -Path '.\Test & jeu' | Out-Null
    $game = New-Item -ItemType File -Path '.\Test & jeu\game_scarlett_master.exe'
    function Test-JouerCase([string]$flag, [string]$answer, [bool]$prompt, [string]$res, [string]$fg) {
        $result = ($answer | & .\Jouer.cmd $flag 2>&1 | Out-String)
        if (($result.Contains('ASK_PATH') -ne $prompt) -or
            !$result.Contains('GAME_EXE=' + $game.FullName) -or
            !$result.Contains('LARP_RESOLUTION=' + $res) -or
            !$result.Contains('LARP_FRAME_GENERATION=' + $fg)) { throw "Echec Jouer.cmd $flag : $result" }
        Write-Host "OK Jouer.cmd $flag demande=$prompt resolution=$res MVFG=$fg"
    }
    Test-JouerCase '' $game.FullName $true '1280x720' '2x'
    Test-JouerCase '' 'Q' $false '1280x720' '2x'
    Test-JouerCase '--changer' $game.FullName $true '1280x720' '2x'
    Test-JouerCase '--sans-fg' 'Q' $false '1280x720' 'off'
    New-Item -ItemType Directory -Path 'data\7952987A' -Force | Out-Null
    @('upscaler_mode = quality','texture_detail = 1 level down','upscaler_sharpening = 0.3') | Set-Content data\7952987A\settings.ini
    '{"Resolution":"600x800","Mvfg":false}' | Set-Content .\lanceur.json -Encoding UTF8
    $stable = & .\Jouer.cmd --direct | Out-String
    foreach ($setting in 'LARP_FRAME_GENERATOR=mvfg','LARP_FRAME_GENERATION=2x','LARP_FG_TURN_RESET=12','LARP_RESOLUTION=1280x720') {
        if (!$stable.Contains($setting)) { throw "Parametre absent : $setting" }
    }
    if (!$stable.Contains('LARP_UPSCALER_SCALE=0.4') -or !$stable.Contains('LARP_TEXTURE_DETAIL=0') -or !$stable.Contains('LARP_SHARPENING=off')) { throw 'Profil stable incorrect' }
    Test-JouerCase '' 'Q' $false '1280x720' '2x'
    '{"exe":"","folder":"","exeBytes":0}' | Set-Content .\game-path.txt -Encoding UTF8
    Test-JouerCase '' $game.FullName $true '1280x720' '2x'
    '{"exe":"absent.exe"}' | Set-Content .\game-path.txt -Encoding UTF8
    Test-JouerCase '' $game.FullName $true '1280x720' '2x'
    if ((Get-Content .\game-path.txt -Raw | ConvertFrom-Json).exe -ne $game.FullName) { throw 'Chemin incorrect' }
    '{"exe":"Z:\\retour-avant-video\\restauration.ok"}' | Set-Content .\game-path.txt -Encoding UTF8
    New-Item -ItemType Directory -Path '.\jeu' | Out-Null
    $game = New-Item -ItemType File -Path '.\jeu\game_scarlett_master.exe'
    Test-JouerCase '' 'Q' $false '1280x720' '2x'
} finally {
    Pop-Location
    $resolved = (Resolve-Path -LiteralPath $test).Path
    if ((Split-Path $resolved -Parent) -eq (Resolve-Path -LiteralPath $env:TEMP).Path.TrimEnd('\') -and
        (Split-Path $resolved -Leaf) -match '^Blacktsu-test-[0-9a-f]{32}$') {
        Remove-Item -LiteralPath $resolved -Recurse -Force
    }
}
