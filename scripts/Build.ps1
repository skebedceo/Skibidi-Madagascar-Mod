[CmdletBinding()]
param([switch]$RunSmoke)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'src'
$output = Join-Path $root 'dist'
New-Item -ItemType Directory -Path $output -Force | Out-Null
$compiler = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $compiler) { throw 'Install .NET Framework 4.x with the C# compiler.' }

function Invoke-CSharpCompiler {
    param([string[]]$CompilerArguments)
    & $compiler @CompilerArguments
    if ($LASTEXITCODE -ne 0) { throw "C# compilation failed: $LASTEXITCODE" }
}

$references = '/reference:System.dll,System.Drawing.dll,System.Windows.Forms.dll'
$launcherFiles = @(
    'ModLauncher.cs', 'LauncherLayout.cs', 'LauncherLanguage.cs', 'GameLanguage.cs', 'LauncherWindowsFix.cs', 'LauncherControls.cs', 'LauncherShaders.cs', 'LauncherRender.cs',
    'LauncherColor.cs', 'LauncherDetail.cs', 'LauncherFilters.cs', 'LauncherQuality.cs',
    'LauncherFun.cs', 'WindowsGamepad.cs', 'TexturePack.cs', 'DisplayModes.cs'
) | ForEach-Object { Join-Path $source $_ }
Invoke-CSharpCompiler (@('/nologo', '/target:winexe', "/out:$(Join-Path $output 'Skibidi Madagascar.exe')", $references, '/reference:System.IO.Compression.dll') + $launcherFiles)
Invoke-CSharpCompiler (@('/nologo', '/target:winexe', "/out:$(Join-Path $output 'SkibidiOverlay.exe')", $references) +
    @((Join-Path $source 'SkibidiOverlay.cs'), (Join-Path $source 'FunEffects.cs'), (Join-Path $source 'GameLanguage.cs')))
Invoke-CSharpCompiler (@('/nologo', '/target:winexe', '/platform:x86', "/out:$(Join-Path $output 'SkibidiGamepad.exe')", $references) +
    @((Join-Path $source 'Gamepad.cs'), (Join-Path $source 'WindowsGamepad.cs')))
Invoke-CSharpCompiler (@('/nologo', '/target:exe', '/define:TEXTURE_TOOL', "/out:$(Join-Path $output 'TextureBuilder.exe')", $references) +
    @((Join-Path $source 'TexturePack.cs'), (Join-Path $source 'GameLanguage.cs')))
Copy-Item -LiteralPath (Join-Path $root 'shaders\Skibidi.fx') -Destination (Join-Path $output 'Skibidi.fx') -Force

if ($RunSmoke) {
    $smoke = Join-Path $output 'LauncherSmoke.exe'
    Invoke-CSharpCompiler (@('/nologo', '/target:exe', "/out:$smoke", $references, (Join-Path $root 'tests\LauncherSmoke.cs')))
    & $smoke (Join-Path $output 'Skibidi Madagascar.exe')
    if ($LASTEXITCODE -ne 0) { throw 'Launcher smoke test failed.' }
}
Write-Host "Build ready in $output"
