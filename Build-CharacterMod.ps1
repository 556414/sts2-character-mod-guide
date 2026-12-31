#requires -Version 7.0
[CmdletBinding()]
param([Parameter(Mandatory)][string]$ProjectDir)
$ErrorActionPreference = 'Stop'

$project = Get-Item -LiteralPath $ProjectDir
$name = $project.Name
$csproj = Join-Path $project.FullName "$name.csproj"
$editor = $env:STS2_GODOT_EXE
$game = $env:STS2_GAME_DIR
if (!$game -or !$editor) { throw '请设置 STS2_GAME_DIR 和 STS2_GODOT_EXE，路径示例见 README。' }
foreach ($file in @($csproj, "$($project.FullName)/$name.sln", $editor,
    "$game/data_sts2_windows_x86_64/sts2.dll", "$game/data_sts2_windows_x86_64/0Harmony.dll")) {
    if (!(Test-Path -LiteralPath $file -PathType Leaf)) { throw "缺少文件 $file" }
}

$root = Join-Path $project.Parent.FullName 'artifacts'
$mods = Join-Path $root 'mods'
$package = Join-Path $mods $name
$gamePath = (Get-Item -LiteralPath $game).FullName.TrimEnd('\','/')
foreach ($path in $project.FullName, $root) {
    if ($path -eq $gamePath -or $path.StartsWith($gamePath + '\', [StringComparison]::OrdinalIgnoreCase)) {
        throw '请将开发工程和输出放在游戏安装目录之外。'
    }
}
$verify = Join-Path $PSScriptRoot 'Test-ModPackage.ps1'
[void][IO.Directory]::CreateDirectory($root)

function Invoke-CheckedStep {
    param([string]$Step, [string]$Program, [string[]]$Arguments)
    $log = Join-Path $root "$name-$Step.log"
    & $Program @Arguments *> $log
    $exit = $LASTEXITCODE
    if ($exit -or (Select-String -LiteralPath $log -Quiet -Pattern 'MSB3077|MSB3073|^\s*(?:EXEC\s*:\s*)?(?:ERROR|SCRIPT ERROR)\s*:|completed with warnings|no solution file')) {
        Get-Content -LiteralPath $log -Tail 25 | Out-Host
        throw "$Step 未通过，检查 $log"
    }
    Write-Host "$Step 完成，日志 $log"
}

Push-Location -LiteralPath $project.FullName
try {
    # 模板的 Build 也会复制文件。先解析最终生效的 MSBuild 属性。
    $json = & dotnet msbuild $csproj '-getProperty:ModsPath,Sts2DataDir,GodotPath'
    if ($LASTEXITCODE) { throw "无法读取工程属性。请检查 SDK 和 NuGet 源。$json" }
    $props = ($json -join [Environment]::NewLine | ConvertFrom-Json).Properties
    $expected = @{
        ModsPath = $mods
        Sts2DataDir = Join-Path $game 'data_sts2_windows_x86_64'
        GodotPath = $editor
    }
    foreach ($key in $expected.Keys) {
        if (!$props.$key -or [IO.Path]::GetFullPath($props.$key).TrimEnd('\','/') -ne [IO.Path]::GetFullPath($expected[$key])) {
            throw "工程路径与预期不符。$key = $($props.$key)"
        }
    }
    Invoke-CheckedStep 'restore' 'dotnet' @('restore', $csproj)
    Invoke-CheckedStep 'build' 'dotnet' @('build', $csproj, '--no-restore', '-c', 'Release')
    Invoke-CheckedStep 'import' $editor @('--headless', '--path', '.', '--import')
    $pck = Join-Path $package "$name.pck"
    $oldWrite = if (Test-Path -LiteralPath $pck) { (Get-Item -LiteralPath $pck).LastWriteTimeUtc }
    Invoke-CheckedStep 'publish' 'dotnet' @('publish', $csproj, '--no-restore', '-c', 'Release')
    if (!(Test-Path -LiteralPath $pck) -or ($oldWrite -and (Get-Item -LiteralPath $pck).LastWriteTimeUtc -le $oldWrite)) {
        throw '本次没有生成新的 PCK，检查 publish 日志。'
    }
    & $verify -PackageDir $package
    Write-Host "产物目录 $package"
}
finally { Pop-Location }
