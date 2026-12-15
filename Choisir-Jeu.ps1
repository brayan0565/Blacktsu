param([switch]$Changer, [switch]$Stable)

$ErrorActionPreference = 'Stop'
$configPath = Join-Path $PSScriptRoot 'game-path.txt'
$previous = $null

if (Test-Path -LiteralPath $configPath -PathType Leaf) {
    try {
        $previous = (Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json).exe
    } catch {
        Write-Host "Le chemin enregistre est illisible. Saisis le chemin du jeu."
    }
}

function Get-GameExecutable([string]$Path) {
    if (!$Path) { return }
    $item = Get-Item -LiteralPath $Path -ErrorAction SilentlyContinue
    if ($item -is [IO.FileInfo] -and $item.Name -ieq 'game_scarlett_master.exe') { $item }
}

$game = $null
if (!$Changer) { $game = Get-GameExecutable $previous }

while (!$game) {
    if ($previous) { Write-Host "Chemin enregistre : $previous" }
    $path = (Read-Host 'Chemin complet de game_scarlett_master.exe (ou Q pour quitter)').Trim().Trim('"')
    if ($path -eq 'Q') { exit 0 }
    if (!$path) { $path = $previous }

    $game = Get-GameExecutable $path
    if ($game) { break }

    Write-Host 'Fichier introuvable ou nom incorrect. Glisse le fichier game_scarlett_master.exe ici ou colle son chemin.'
}

if ($game.FullName -cne $previous) {
    [ordered]@{
        imported = (Get-Date).ToString('o')
        folder = $game.DirectoryName
        exe = $game.FullName
        exeBytes = $game.Length
    } | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding UTF8
}

if ($Stable) {
    $env:BLACKTSU_SELECTED_EXE = $game.FullName
    $env:BLACKTSU_MINIMUM = '1'
    $env:BLACKTSU_STABLE = '1'
    & (Join-Path $PSScriptRoot 'Jouer-FPS.cmd')
    exit $LASTEXITCODE
}

$profileDirectory = Join-Path $PSScriptRoot 'data\7952987A'
$settingsFile = Join-Path $profileDirectory 'settings.ini'
if (!(Test-Path -LiteralPath $settingsFile -PathType Leaf)) {
    New-Item -ItemType Directory -Path $profileDirectory -Force | Out-Null
    [IO.File]::Copy((Join-Path $PSScriptRoot 'settings-standard.ini'), $settingsFile)
}

# Retablir une seule fois les reglages graphiques du 13/12 a 22 h 35.
$launcher = Join-Path $PSScriptRoot 'run-Blacktsu.cmd'
$cache384 = '8F4FE5C0175122BD696BAC3B49FC27A53A68EE15EEAC24EAC3A733C86A9F53E7'
$cache192 = '7F6B17630AA02DDFA4ADA13A15FE0629BC47CE73D8A95DAC8BCEFF9CEF7F5BC9'
$done = Join-Path $PSScriptRoot 'retour-avant-video-20261214\restauration.ok'
if (!(Test-Path -LiteralPath $done)) {
    try {
        if (Get-Process -Name Blacktsu,game_scarlett_master -ErrorAction SilentlyContinue) {
            throw 'Ferme le jeu puis relance Jouer.cmd.'
        }
        $settings = Join-Path $PSScriptRoot 'data\7952987A\settings.ini'
        $profile = Join-Path $PSScriptRoot 'settings-profil-13-decembre.ini.bak'
        $defaults = '2A121EB9BC60169906505104506B928060C2408345BDC39DB9208596232A2153'
        $video = 'D1F0E8FD42A2F5CFD0F697C583C3B70F89E623F2A90183EB94063ADBAFE747D0'
        $iniHash = (Get-FileHash -LiteralPath $settings).Hash
        $cmdHash = (Get-FileHash -LiteralPath $launcher).Hash
        if ($iniHash -notin @($defaults,$video) -or $cmdHash -notin @($cache384,$cache192)) {
            throw 'Les fichiers ont change depuis la sauvegarde. Aucun remplacement.'
        }
        if ((Get-FileHash -LiteralPath $profile).Hash -ne $video) {
            throw 'Copie du profil du 13 decembre modifiee.'
        }
        if ($iniHash -eq $defaults) {
            [IO.File]::Copy($profile, $settings, $true)
        }
        if ((Get-FileHash -LiteralPath $settings).Hash -ne $video -or
            (Get-FileHash -LiteralPath $launcher).Hash -ne $cmdHash) {
            throw 'Verification des reglages impossible.'
        }
        Set-Content -LiteralPath $done -Value 'Profil graphique du 13/12 verifie.' -Encoding Ascii
        Write-Host 'Reglages du 13/12 a 22 h 35 retablis et verifies.'
    } catch {
        Write-Warning "Restauration incomplete. $($_.Exception.Message)"
        Read-Host 'Appuie sur Entree pour fermer'
        exit 1
    }
}
# Permet de tester le rendu du sol avec le biais de profondeur neutralise.
$depthBiasPath = Join-Path $PSScriptRoot 'meshemu\prepass-bias.txt'
if (!(Test-Path -LiteralPath $depthBiasPath)) {
    try {
        Set-Content -LiteralPath $depthBiasPath -Value '0' -Encoding Ascii -ErrorAction Stop
        Write-Host 'Test du sol active pour ce lancement.'
    } catch {
        Write-Warning "Impossible d'activer le test du sol. $($_.Exception.Message)"
    }
}
try {
    if ((Get-FileHash -LiteralPath $launcher).Hash -eq $cache384) {
        $cmd = [IO.File]::ReadAllText($launcher)
        $cmd = $cmd.Replace('LARP_INFLATE_CACHE_MB=384','LARP_INFLATE_CACHE_MB=192')
        [IO.File]::WriteAllText($launcher, $cmd, [Text.Encoding]::ASCII)
        if ((Get-FileHash -LiteralPath $launcher).Hash -ne $cache192) {
            throw 'Verification du lanceur impossible.'
        }
        Write-Host 'Cache de decompression retabli a 192 Mo.'
    }
} catch {
    Write-Warning "Restauration du cache impossible. $($_.Exception.Message)"
}
$env:BLACKTSU_SELECTED_EXE = $game.FullName
& $launcher
exit $LASTEXITCODE
