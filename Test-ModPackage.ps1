#requires -Version 7.0
# 对本指南的 Windows 角色包做只读结构检查，不执行 Mod，不启动游戏。
[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [ValidateNotNullOrEmpty()]
    [string]$PackageDir
)

$ErrorActionPreference = 'Stop'
$dir = Get-Item -LiteralPath $PackageDir
if ($dir -isnot [IO.DirectoryInfo]) { throw 'PackageDir 必须是角色包目录。' }
$id = $dir.Name
$stem = Join-Path $dir.FullName $id
foreach ($ext in 'json', 'dll', 'pck') {
    if (-not (Test-Path -LiteralPath "$stem.$ext" -PathType Leaf)) { throw "缺少 $id.$ext" }
}

$manifest = Get-Content -LiteralPath "$stem.json" -Raw -Encoding utf8 | ConvertFrom-Json
if ($manifest.id -cne $id) { throw "清单 id 与目录名 $id 不一致。" }
foreach ($flag in 'has_dll', 'has_pck', 'affects_gameplay') {
    if ($manifest.$flag -isnot [bool] -or !$manifest.$flag) { throw "清单中的 $flag 应为 true。" }
}
$lib = @($manifest.dependencies | Where-Object { $_.id -ceq 'BaseLib' })
if ($lib.Count -ne 1 -or [string]::IsNullOrWhiteSpace($lib[0].min_version)) {
    throw '请在 dependencies 中声明一项 BaseLib 依赖并填写 min_version。'
}
if ([Reflection.AssemblyName]::GetAssemblyName("$stem.dll").Name -cne $id) {
    throw "程序集名称与 $id 不一致。"
}

$required = [Collections.Generic.HashSet[string]]::new([StringComparer]::Ordinal)
foreach ($lang in 'eng', 'zhs') {
    foreach ($table in 'characters', 'ancients') {
        [void]$required.Add("$id/localization/$lang/$table.json")
    }
}

# 只支持 Godot 4.5.1 默认导出的独立 PCK v3，目录在数据区之后。
$reader = [IO.BinaryReader]::new([IO.File]::OpenRead("$stem.pck"))
$stream = $reader.BaseStream
$textures = 0
try {
    $magic = [Text.Encoding]::ASCII.GetString($reader.ReadBytes(4))
    if ($magic -cne 'GDPC' -or $reader.ReadUInt32() -ne 3) { throw '需要 GDPC 格式 3 的资源包。' }
    $version = ($reader.ReadUInt32(), $reader.ReadUInt32(), $reader.ReadUInt32()) -join '.'
    if ($version -ne '4.5.1') { throw "PCK 版本为 $version，指南的验证基线为 4.5.1。" }
    if ($reader.ReadUInt32() -ne 2) { throw '仅支持未加密且使用相对偏移的 PCK。' }
    $base = $reader.ReadInt64()
    $index = $reader.ReadInt64()
    if ($base -lt 104 -or $index -lt $base -or $index -gt $stream.Length - 4) {
        throw 'PCK 数据区或目录位置越界。'
    }
    $stream.Position = $index
    $count = $reader.ReadUInt32()
    if ($count -gt ($stream.Length - $stream.Position) / 40) { throw 'PCK 目录条目数异常。' }
    for ($i = 0; $i -lt $count; $i++) {
        $length = $reader.ReadUInt32()
        if ($length -lt 1 -or $length -gt 65536 -or $length -gt $stream.Length - $stream.Position - 36) {
            throw "PCK 目录第 $i 项路径长度异常。"
        }
        $path = [Text.Encoding]::UTF8.GetString($reader.ReadBytes($length)).TrimEnd([char]0)
        $offset = $reader.ReadInt64()
        $size = $reader.ReadInt64()
        $stream.Position += 16  # 跳过文件摘要
        if ($reader.ReadUInt32() -ne 0) { throw "不支持该条目的存储方式 $path" }
        if ($offset -lt 0 -or $size -lt 0 -or $size -gt $index - $base - $offset) {
            throw "PCK 文件范围越界 $path"
        }
        if ($size -gt 0) { [void]$required.Remove($path) }
        if ($size -ge 4 -and $path.EndsWith('.ctex', [StringComparison]::Ordinal)) {
            $next = $stream.Position
            $stream.Position = $base + $offset
            if ([Text.Encoding]::ASCII.GetString($reader.ReadBytes(4)) -ceq 'GST2') { $textures++ }
            $stream.Position = $next
        }
    }
} finally {
    $reader.Dispose()
}
if ($required.Count) { throw "PCK 中下列资源缺失或为空 $($required -join ', ')" }
if (!$textures) { throw 'PCK 中没有找到带 GST2 文件头的编译纹理。' }

[pscustomobject]@{
    ModId = $id
    BaseLibMinimum = $lib[0].min_version
    Godot = $version
    Entries = $count
    Textures = $textures
    PackageStructure = '通过'
}
