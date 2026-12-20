[CmdletBinding(SupportsShouldProcess)]
param(
    [Parameter(Mandatory)][string]$SourceDirectory,
    [Parameter(Mandatory)][string]$GameRoot,
    [Parameter(Mandatory)][ValidateSet('Russian', 'English')][string]$Language
)

$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $SourceDirectory).Path
$root = (Resolve-Path -LiteralPath $GameRoot).Path
if (-not (Test-Path -LiteralPath $source -PathType Container)) { throw 'Source must be a directory.' }
if (-not (Test-Path -LiteralPath (Join-Path $source 'GAME.exe') -PathType Leaf)) {
    throw 'The source directory must contain GAME.exe and the complete game files.'
}
if (-not (Test-Path -LiteralPath $root -PathType Container)) { throw 'GameRoot must be a directory.' }
$folder = if ($Language -eq 'Russian') { 'Game' } else { 'GameEnglish' }
$destination = Join-Path $root $folder
$separator = [System.IO.Path]::DirectorySeparatorChar
$sourcePrefix = $source.TrimEnd($separator) + $separator
$destinationFull = [System.IO.Path]::GetFullPath($destination)
if ($destinationFull.StartsWith($sourcePrefix, [StringComparison]::OrdinalIgnoreCase) -or
    $destinationFull.Equals($source, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The destination must be outside the source directory.'
}
if (Test-Path -LiteralPath $destination) { throw "Destination already exists: $destination" }
if ($PSCmdlet.ShouldProcess($destination, "Copy game files from $source")) {
    Copy-Item -LiteralPath $source -Destination $destination -Recurse
    Write-Host "Game files copied to $destination"
}
