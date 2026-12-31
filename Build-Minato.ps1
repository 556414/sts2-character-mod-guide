#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$GameDir = $env:STS2_GAME_DIR,
    [string]$GodotExe = $env:STS2_GODOT_EXE,
    [string]$BaseLibDll = $env:STS2_BASELIB_DLL
)
$ErrorActionPreference = 'Stop'
$previousGame = $env:Sts2Path
$previousGodot = $env:GodotPath
if (!$GameDir -or !$GodotExe) { throw 'Set STS2_GAME_DIR and STS2_GODOT_EXE. See Minato/README.md.' }
$gamePath = (Get-Item -LiteralPath $GameDir).FullName
$godotPath = (Get-Item -LiteralPath $GodotExe).FullName
if ($BaseLibDll) { $BaseLibDll = (Get-Item -LiteralPath $BaseLibDll).FullName }
Push-Location -LiteralPath $PSScriptRoot
try {
    $env:Sts2Path = $gamePath
    $env:GodotPath = $godotPath
    Set-Location Minato
    dotnet restore Minato.csproj
    if ($LASTEXITCODE) { throw 'Restore failed' }
    dotnet build Minato.csproj --no-restore -c Release
    if ($LASTEXITCODE) { throw 'Build failed' }
    & $env:GodotPath --headless --path . --import
    if ($LASTEXITCODE) { throw 'Godot import failed' }
    $stamp = [DateTime]::UtcNow
    dotnet publish Minato.csproj --no-restore -c Release
    if ($LASTEXITCODE -or (Get-Item ..\output\mods\Minato\Minato.pck).LastWriteTimeUtc -lt $stamp) { throw 'Pack export failed' }
    Set-Location ..
    .\Test-ModPackage.ps1 -PackageDir .\output\mods\Minato
    if ($BaseLibDll) {
        .\tests\VerifyMinato.ps1 -GameDir $gamePath -BaseLibDll $BaseLibDll
    } else {
        Write-Warning 'Skipping gameplay checks. To enable them, set STS2_BASELIB_DLL to the installed BaseLib.dll.'
    }
    & $env:GodotPath --headless --path .\tests\PackProbe --script res://check.gd -- "$PWD\output\mods\Minato\Minato.pck"
    if ($LASTEXITCODE) { throw 'Packed scene test failed' }
    .\Pack-Minato.ps1
}
finally {
    $env:Sts2Path = $previousGame
    $env:GodotPath = $previousGodot
    Pop-Location
}
