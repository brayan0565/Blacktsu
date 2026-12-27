param([switch]$Tests)
$ErrorActionPreference = 'Stop'
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $fx 'csc.exe'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $PSScriptRoot
try {
    $flags = @('/nologo','/codepage:65001','/optimize+','/platform:x64','/warn:4',
        "/r:$fx\WPF\PresentationFramework.dll","/r:$fx\WPF\PresentationCore.dll",
        "/r:$fx\WPF\WindowsBase.dll",'/r:System.Xaml.dll','/r:System.Web.Extensions.dll',
        '/resource:Fenetre.xaml,Fenetre.xaml', '/resource:..\1.png,PadFront.png', '/resource:..\2.png,PadBack.png',
        'Config.cs','Launcher.cs','Controls.cs','Xbox.cs','PadEditor.cs')
    if ($Tests) {
        & $compiler /target:exe /main:BlacktsuLauncher.Tests /out:Tests.exe @flags Tests.cs
        if ($LASTEXITCODE) { throw 'Compilation des tests impossible' }
        & .\Tests.exe
        if ($LASTEXITCODE) { throw 'Tests en echec' }
        & .\Test-Chemin.ps1
    } else {
        $exe = Join-Path $root 'Blacktsu Launcher.exe'
        $staging = Join-Path $PSScriptRoot 'build'
        [IO.Directory]::CreateDirectory($staging) | Out-Null
        $next = Join-Path $staging 'Blacktsu Launcher.exe'
        & $compiler /target:winexe "/out:$next" @flags
        if ($LASTEXITCODE) { throw 'Compilation impossible' }
        if (Test-Path -LiteralPath $exe) {
            [IO.File]::Replace($next, $exe, (Join-Path $staging 'precedent.exe'))
        } else {
            [IO.File]::Move($next, $exe)
        }
        Write-Host "OK : $exe"
    }
} finally { Pop-Location }
