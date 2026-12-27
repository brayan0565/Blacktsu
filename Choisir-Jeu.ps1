param([switch]$Changer)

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
if (!$Changer) {
    $game = Get-GameExecutable $previous
    if (!$game) {
        foreach ($folder in @($PSScriptRoot, (Join-Path $PSScriptRoot 'jeu'),
                              (Join-Path $PSScriptRoot 'game'), (Split-Path $PSScriptRoot -Parent))) {
            if (!$folder) { continue }
            $game = Get-GameExecutable (Join-Path $folder 'game_scarlett_master.exe')
            if ($game) { break }
        }
    }
}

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
        folder   = $game.DirectoryName
        exe      = $game.FullName
        exeBytes = $game.Length
    } | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding UTF8 -ErrorAction Continue
}

$env:BLACKTSU_SELECTED_EXE = $game.FullName
$resolution = '1280x720'
# The empty first argument keeps the selected path in the environment.
& (Join-Path $PSScriptRoot 'run-Blacktsu.cmd') '""' $resolution
exit $LASTEXITCODE
