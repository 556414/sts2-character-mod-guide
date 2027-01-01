#requires -Version 7.0
# Run the release DLL and PCK together. All user data goes under the output folder.
[CmdletBinding()]
param(
    [string]$GameDir = $env:STS2_GAME_DIR,
    [string]$GodotExe = $env:STS2_GODOT_EXE,
    [string]$BaseLibDll = $env:STS2_BASELIB_DLL
)
$ErrorActionPreference = 'Stop'
$oldGame=$env:STS2_GAME_DIR
$oldBase=$env:STS2_BASELIB_DLL
$oldDll=$env:BADGE_DLL
$oldRoaming=$env:APPDATA
$gamePath=(Get-Item -LiteralPath $GameDir).FullName
$basePath=(Get-Item -LiteralPath $BaseLibDll).FullName
$exe=(Get-Item -LiteralPath $GodotExe).FullName
$release=(Get-Item -LiteralPath "$PSScriptRoot\..\output\mods\Minato\Minato.dll").FullName
$dir=Join-Path $PSScriptRoot '..\output\scene-test'
[void][IO.Directory]::CreateDirectory($dir)
Push-Location -LiteralPath $dir
try {
    $env:BADGE_DLL=$release
    $env:STS2_GAME_DIR=$gamePath
    $env:STS2_BASELIB_DLL=$basePath
    $env:APPDATA=Join-Path $PWD 'isolated-data'
    [void][IO.Directory]::CreateDirectory($env:APPDATA)
    Copy-Item -LiteralPath "$PSScriptRoot\SceneProbe.cs.txt" -Destination .\Probe.cs -Force
@'
<Project Sdk="Godot.NET.Sdk/4.5.1">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <EnableDynamicLoading>true</EnableDynamicLoading>
  </PropertyGroup>
</Project>
'@ | Set-Content -Encoding utf8 BadgeCheck.csproj
@'
config_version=5
[application]
config/name="MinatoVoiceProbe_v020"
run/main_scene="res://probe.tscn"
config/features=PackedStringArray("4.5", "C#")
[dotnet]
project/assembly_name="BadgeCheck"
[rendering]
renderer/rendering_method="gl_compatibility"
'@ | Set-Content -Encoding utf8 project.godot
@'
[gd_scene load_steps=2 format=3]
[ext_resource type="Script" path="res://Probe.cs" id="1"]
[node name="Probe" type="Node"]
script=ExtResource("1")
'@ | Set-Content -Encoding utf8 probe.tscn
    dotnet build .\BadgeCheck.csproj -c Debug
    if ($LASTEXITCODE) { throw 'Scene probe compilation failed' }
    & $exe --headless --path . --audio-driver Dummy --quit-after 1300 *> .\probe.log
    $rc=$LASTEXITCODE
    Get-Content .\probe.log
    if ($rc -or !(Select-String -Path .\probe.log -SimpleMatch 'PASS local WAV and subtitle overrides') -or
        (Select-String -Path .\probe.log -Pattern 'FAIL |ERROR:')) { throw 'Scene verification failed' }
} finally {
    $env:APPDATA=$oldRoaming
    $env:BADGE_DLL=$oldDll
    $env:STS2_GAME_DIR=$oldGame
    $env:STS2_BASELIB_DLL=$oldBase
    Pop-Location
}
