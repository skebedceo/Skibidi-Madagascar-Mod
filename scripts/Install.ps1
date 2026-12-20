[CmdletBinding(SupportsShouldProcess)]
param([Parameter(Mandatory)][string]$GameRoot)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$target = (Resolve-Path -LiteralPath $GameRoot).Path
$games = @('Game', 'GameEnglish') | Where-Object {
    Test-Path -LiteralPath (Join-Path (Join-Path $target $_) 'GAME.exe') -PathType Leaf
}
if (-not $games) { throw 'The target must contain Game\GAME.exe or GameEnglish\GAME.exe.' }
if (Get-Process -Name GAME -ErrorAction SilentlyContinue) { throw 'Close the game before installing.' }
$dist = Join-Path $root 'dist'
$files = @('Skibidi Madagascar.exe', 'SkibidiOverlay.exe', 'SkibidiGamepad.exe', 'TextureBuilder.exe')
foreach ($file in ($files + @('Skibidi.fx'))) {
    if (-not (Test-Path -LiteralPath (Join-Path $dist $file) -PathType Leaf)) {
        throw 'Run scripts\Build.ps1 first.'
    }
}
if (-not $PSCmdlet.ShouldProcess($target, 'Install mod and back up replaced files')) { return }
$pairs = @()
foreach ($file in $files) { $pairs += @{ Source = (Join-Path $dist $file); Destination = (Join-Path $target $file); Name = $file } }
foreach ($game in $games) {
    $pairs += @{ Source = (Join-Path $dist 'Skibidi.fx'); Destination = (Join-Path (Join-Path $target $game) 'Skibidi.fx'); Name = (Join-Path $game 'Skibidi.fx') }
}
$existing = @($pairs | Where-Object { Test-Path -LiteralPath $_.Destination -PathType Leaf })
if ($existing.Count -gt 0) {
    $backup = Join-Path $target ('Skibidi-backup-' + (Get-Date -Format 'yyyyMMdd-HHmmss-fff'))
    foreach ($pair in $existing) {
        $destination = Join-Path $backup $pair.Name
        New-Item -ItemType Directory -Path (Split-Path -Parent $destination) -Force | Out-Null
        Copy-Item -LiteralPath $pair.Destination -Destination $destination
    }
    Write-Host "Backup saved to $backup"
}
foreach ($pair in $pairs) { Copy-Item -LiteralPath $pair.Source -Destination $pair.Destination -Force }
Write-Host 'Mod installed. Launch Skibidi Madagascar.exe.'
