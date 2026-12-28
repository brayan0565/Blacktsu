param([switch]$Changer)

$ErrorActionPreference = 'Stop'
$configPath = Join-Path $PSScriptRoot 'game-path.txt'
$previous = $null

if (Test-Path -LiteralPath $configPath -PathType Leaf) {
    try {
        $saved = Get-Content -LiteralPath $configPath -Raw -Encoding UTF8 | ConvertFrom-Json
        $previous = $saved.exe
    } catch {
        Write-Host "Ancien chemin illisible. Il sera redemande."
    }
}

function Get-GameExecutable([string]$Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return $null }
    $item = Get-Item -LiteralPath $Path.Trim().Trim('"') -ErrorAction SilentlyContinue
    if ($item -is [IO.FileInfo] -and $item.Name -ieq 'game_scarlett_master.exe') { return $item }
    return $null
}

$game = $null
if (!$Changer) {
    $game = Get-GameExecutable $previous
    if (!$game) {
        foreach ($folder in @($PSScriptRoot, (Join-Path $PSScriptRoot 'jeu'), (Join-Path $PSScriptRoot 'game'), (Split-Path $PSScriptRoot -Parent))) {
            if (!$folder) { continue }
            $game = Get-GameExecutable (Join-Path $folder 'game_scarlett_master.exe')
            if ($game) { break }
        }
    }
}

while (!$game) {
    if ($previous) { Write-Host "Chemin precedemment enregistre : $previous" }
    $path = (Read-Host 'Colle le chemin complet de game_scarlett_master.exe (ou Q pour quitter)').Trim().Trim('"')
    if ($path -eq 'Q') { exit 0 }
    $game = Get-GameExecutable $path
    if (!$game) { Write-Host 'Fichier introuvable. Il faut selectionner game_scarlett_master.exe lui-meme.' }
}

if ($game.FullName -ne $previous) {
    [ordered]@{
        imported = (Get-Date).ToString('o')
        folder = $game.DirectoryName
        exe = $game.FullName
        exeBytes = $game.Length
    } | ConvertTo-Json | Set-Content -LiteralPath $configPath -Encoding UTF8
    Write-Host "Chemin sauvegarde dans : $configPath"
}

$env:BLACKTSU_SELECTED_EXE = $game.FullName
& (Join-Path $PSScriptRoot 'run-GTX1060.cmd')
exit $LASTEXITCODE
