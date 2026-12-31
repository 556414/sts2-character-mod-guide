#requires -Version 7.0
[CmdletBinding()]
param(
    [string]$GameDir = $env:STS2_GAME_DIR,
    [string]$BaseLibDll = $env:STS2_BASELIB_DLL
)
$ErrorActionPreference = 'Stop'
$data = Join-Path (Get-Item -LiteralPath $GameDir).FullName 'data_sts2_windows_x86_64'
$base = (Get-Item -LiteralPath $BaseLibDll).FullName
Push-Location -LiteralPath "$PSScriptRoot\.."
try {
    $mod = (Get-Item -LiteralPath '.\output\mods\Minato\Minato.dll').FullName
    dotnet build .\tests\VerifyMinato.csproj -c Release "-p:Sts2Path=$GameDir" "-p:BaseLibDll=$base"
    if ($LASTEXITCODE) { throw 'Gameplay test compilation failed' }
    dotnet exec --runtimeconfig "$data\sts2.runtimeconfig.json" --depsfile "$data\sts2.deps.json" "$PSScriptRoot\bin\Release\net9.0\VerifyMinato.dll" "$data" "$base" "$mod"
    if ($LASTEXITCODE) { throw 'Gameplay tests failed' }
} finally { Pop-Location }
