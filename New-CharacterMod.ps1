#requires -Version 7.0
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidatePattern('^[A-Za-z][A-Za-z0-9]*$')][string]$Name,
    [Parameter(Mandatory)][ValidateNotNullOrEmpty()][string]$Author,
    [string]$Destination = (Join-Path $PSScriptRoot 'work')
)
$ErrorActionPreference = 'Stop'
function Invoke-TemplateCommand {
    & dotnet @args
    if ($LASTEXITCODE) { throw "dotnet 调用失败，退出码 $LASTEXITCODE" }
}

$project = [IO.Path]::GetFullPath((Join-Path $Destination $Name), $PWD.Path)
if (Test-Path -LiteralPath $project) { throw "为避免覆盖，请指定新的项目目录。已有 $project" }
if ((dotnet --version) -notmatch '^10\.') { throw '该脚本按 .NET SDK 10 编写，请检查 dotnet --version 和 global.json。' }
$templates = dotnet new uninstall | Out-String
if ($templates -notmatch '(?m)^\s*Alchyr\.Sts2\.Templates[ \t]*\r?\n[^\r\n]*\b2\.5\.4\s*$') {
    throw '请先运行 dotnet new install Alchyr.Sts2.Templates@2.5.4 并核对版本。'
}

# 只向新目录生成文件，作者字段随后通过 JSON 序列化填入。
Invoke-TemplateCommand new alchyrsts2charmod --ModAuthor ExampleAuthor --name $Name --output $project --no-update-check
Push-Location -LiteralPath $project
try {
    $projectFile = Join-Path $project "$Name.csproj"
    $manifestFile = Join-Path $project "$Name.json"
    [xml]$xml = Get-Content -LiteralPath $projectFile -Raw
    $import = $xml.SelectSingleNode('/Project/Import[@Project=".\Sts2PathDiscovery.props"]')
    if (!$import) { throw '找不到模板路径配置，请核对模板版本。' }

    # 将路径配置放在工程本身。个人机器上的绝对路径只从会话环境变量读取。
    $group = $xml.CreateElement('PropertyGroup')
    $properties = [ordered]@{
        Sts2Path = '$(STS2_GAME_DIR)'
        Sts2DataDir = '$(Sts2Path)/data_sts2_windows_x86_64'
        GodotPath = '$(STS2_GODOT_EXE)'
        ModsPath = '$(MSBuildProjectDirectory)/../artifacts/mods/'
    }
    foreach ($pair in $properties.GetEnumerator()) {
        $element = $xml.CreateElement($pair.Key)
        $element.InnerText = $pair.Value
        [void]$group.AppendChild($element)
    }
    [void]$xml.Project.ReplaceChild($group, $import)
    $versions = @{ 'Alchyr.Sts2.BaseLib' = '[3.4.10]'; 'Alchyr.Sts2.ModAnalyzers' = '[0.2.2]' }
    foreach ($id in $versions.Keys) {
        $package = $xml.SelectSingleNode("//PackageReference[@Include='$id']")
        if (!$package) { throw "模板中缺少 $id" }
        $package.SetAttribute('Version', $versions[$id])
    }
    $xml.Save($projectFile)
    Set-Content -LiteralPath 'Directory.Build.props' -Value '<Project />' -Encoding utf8

    $manifest = Get-Content -LiteralPath $manifestFile -Raw | ConvertFrom-Json
    $manifest.author = $Author
    $manifest.min_game_version = '0.115.0'
    ($manifest.dependencies | Where-Object id -eq 'BaseLib').min_version = '3.4.10'
    $manifest | ConvertTo-Json -Depth 8 | Set-Content -LiteralPath $manifestFile -Encoding utf8

    # 分析器对角色键有命名要求。保留 STS001 诊断，遇到缩写或数字按诊断修正。
    $entry = ($Name -creplace '([A-Z]+)([A-Z][a-z])', '$1_$2' -creplace '([a-z0-9])([A-Z])', '$1_$2').ToUpperInvariant()
    $model = $Name.ToUpperInvariant() + '-' + $entry
    $fields = @(
        'title','titleObject','shortTitle','description','pronounObject','possessiveAdjective',
        'pronounPossessive','pronounSubject','goldMonologue','eventDeathPrevention',
        'aromaPrinciple','cardsModifierTitle','cardsModifierDescription',
        'banter.alive.endTurnPing','banter.dead.endTurnPing'
    )
    foreach ($lang in 'eng','zhs') {
        $folder = Join-Path $project "$Name/localization/$lang"
        [void][IO.Directory]::CreateDirectory($folder)
        $placeholder = if ($lang -eq 'eng') { "TODO $Name" } else { "待填写 $Name" }
        $characters = [ordered]@{}
        foreach ($field in $fields) { $characters["$model.$field"] = $placeholder }
        foreach ($field in 'title','titleObject','shortTitle') { $characters["$model.$field"] = $Name }
        $dialogue = "THE_ARCHITECT.talk.$model"
        $ancients = [ordered]@{
            "$dialogue.0-0r.char" = $placeholder
            "$dialogue.0-0r.next" = '1r'
            "$dialogue.0-1r.ancient" = $placeholder
            "$dialogue.0-attack" = $placeholder
        }
        $characters | ConvertTo-Json | Set-Content -LiteralPath "$folder/characters.json" -Encoding utf8
        $ancients | ConvertTo-Json | Set-Content -LiteralPath "$folder/ancients.json" -Encoding utf8
    }
    Invoke-TemplateCommand new sln --name $Name --format sln --no-update-check
    Invoke-TemplateCommand sln "$Name.sln" add "$Name.csproj"
    Write-Host "已创建 $project 。请替换双语占位文本和图像，按 README 构建并验证。"
}
finally { Pop-Location }
