#requires -Version 7.0
[CmdletBinding()]
param()
$ErrorActionPreference = 'Stop'
Push-Location -LiteralPath $PSScriptRoot
try {
    $release = Join-Path $PWD 'output'
    $files = [ordered]@{}
    foreach ($ext in 'dll','json','pck') {
        $files["Minato/Minato.$ext"] = (Get-Item -LiteralPath "output\mods\Minato\Minato.$ext").FullName
    }
    $ver = (Get-Content -LiteralPath $files['Minato/Minato.json'] -Raw -Encoding utf8 | ConvertFrom-Json).version
    if ($ver -notmatch '^v\d+\.\d+\.\d+$') {throw 'Unexpected version'}
    function New-MinatoPackage([string]$Name, $Entries) {
        $path = Join-Path $release $Name
        $temp = Join-Path $release ("tmp-" + [guid]::NewGuid() + '.zip')
        $out = [System.IO.Compression.ZipFile]::Open($temp,'Create')
        try {
            foreach($entry in $Entries.GetEnumerator()) {
                [void][System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($out, $entry.Value, $entry.Key, 'Optimal')
            }
        } finally { $out.Dispose() }
        $zip=[System.IO.Compression.ZipFile]::OpenRead($temp)
        try {
            if ($zip.Entries.Count -ne $Entries.Count) {throw 'Zip count mismatch'}
            foreach ($item in $zip.Entries) {
                $stream=$item.Open()
                try { $hash=(Get-FileHash -InputStream $stream -Algorithm SHA256).Hash }
                finally { $stream.Dispose() }
                if($hash -cne (Get-FileHash -LiteralPath $Entries[$item.FullName] -Algorithm SHA256).Hash) {throw "Mismatch in $($item.FullName)"}
                if($item.FullName -match '(^|/)BaseLib\.dll$|(^|/)sts2\.dll$|^/|(\.\./)') {throw "Unexpected zip entry $($item.FullName)"}
            }
        } finally { $zip.Dispose() }
        [System.IO.File]::Move($temp,$path,$true)
        [PSCustomObject]@{ File=$path; Entries=$Entries.Count; Size=(Get-Item $path).Length; SHA256=(Get-FileHash -LiteralPath $path).Hash }
    }
    New-MinatoPackage "Minato-$ver.zip" $files
} finally { Pop-Location }
