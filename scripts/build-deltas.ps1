#Requires -Version 7.0
param([Parameter(Mandatory)][string]$Dist,[Parameter(Mandatory)][string]$Payload,
    [Parameter(Mandatory)][string]$Version,[string]$CatalogCache=$env:BD_CATALOG_CACHE)
$ErrorActionPreference='Stop'
$repo='dangbinhduongwork-ai/BDuongStacks'
function Read-Inventory([byte[]]$Bytes) {
    if ($Bytes.Length -gt 1MB) { throw 'Oversized file inventory' }
    $index=@{}
    foreach($line in ([Text.Encoding]::ASCII.GetString($Bytes) -split '\r?\n')){
        if(!$line){continue}
        if ($line -cnotmatch '^([0-9A-F]{64})  ([A-Za-z0-9_()+ -][A-Za-z0-9_.()+ /-]*)) {throw 'Malformed file inventory'}
        $rel=$Matches[2];$hash=$Matches[1]
        if($rel -match '(^|/)[.]|//|/
    }
    if(!$index.ContainsKey('BDuongStacks.exe') -or $index.Count -gt 4096){throw 'Incomplete file inventory'}
    return $index
}
$next=Read-Inventory ([IO.File]::ReadAllBytes("$Dist/Files-v$Version.sha256"))
$trust=[Security.Cryptography.ECDsa]::Create()
$trust.ImportFromPem((Get-Content "$PSScriptRoot/../Core/UpdateTrust.pem" -Raw))
$web=[Net.Http.HttpClient]::new()
$web.DefaultRequestHeaders.UserAgent.ParseAdd('BDuongStacks-Packager/1')
function Read-PreviousAsset([string]$Tag,[string]$Asset) {
    if($CatalogCache -and (Test-Path -LiteralPath "$CatalogCache/$Tag/$Asset")){
        return ,([IO.File]::ReadAllBytes("$CatalogCache/$Tag/$Asset"))
    }
    $url="https://github.com/$repo/releases/download/$Tag/$Asset"
    return ,($web.GetByteArrayAsync($url).GetAwaiter().GetResult())
}
try {
    $sources=@(Get-Content "$PSScriptRoot/delta-bases.txt" | Where-Object {$_})
    if(!$sources.Count -or $sources.Count -gt 24){throw 'Expected 1-24 supported base versions'}
    foreach($base in $sources) {
        if($base -cnotmatch '^\d+\.\d+\.\d+$' -or [version]$base -ge [version]$Version){throw 'Invalid delta source'}
        $tag="v$base"
        $file="Files-$tag.sha256"
        $manifest=Read-PreviousAsset $tag 'SHA256SUMS.txt'
        $sig=Read-PreviousAsset $tag 'SHA256SUMS.sig'
        if(!$trust.VerifyData($manifest,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)){throw "Failed to authenticate $tag"}
        $data=Read-PreviousAsset $tag $file
        $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
        if(([Text.Encoding]::ASCII.GetString($manifest) -split '\r?\n') -notcontains "$digest  $file"){throw "Inventory mismatch $tag"}
        $prior=Read-Inventory $data
        $changed=@($next.Keys | Where-Object {$next[$_] -ne $prior[$_]} | Sort-Object)
        $removed=@($prior.Keys | Where-Object {!$next.ContainsKey($_)} | Sort-Object)
        $prefix="BDuongStacks-$Version-win-x64/"
        $archive="$Dist/BDuongStacks-$Version-from-$base.zip"
        $zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach($path in $changed){
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $Payload $path),$prefix+$path)
            }
            if($removed.Count){
                $writer=[IO.StreamWriter]::new($zip.CreateEntry('removed.sha256').Open(),[Text.Encoding]::ASCII)
                try { foreach($path in $removed){$writer.WriteLine("$($prior[$path])  $path")} }
                finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
        $zip=[IO.Compression.ZipFile]::OpenRead($archive)
        try {
            if($zip.Entries.Count -ne ($changed.Count+[int]($removed.Count -gt 0))){throw 'Delta file count'}
            foreach($path in $changed){
                $stream=$zip.GetEntry($prefix+$path).Open()
                try {if((Get-FileHash -InputStream $stream).Hash -ne $next[$path]){throw "Delta mismatch $path"}}
                finally {$stream.Dispose()}
            }
        } finally { $zip.Dispose() }
        "PASS · patch $base -> $Version · $($changed.Count) changed · $($removed.Count) retired · $((Get-Item $archive).Length) bytes"
    }
} finally { $web.Dispose(); $trust.Dispose() } -or
            $index.ContainsKey($Matches[2])) {throw 'Malformed file inventory'}
        $index[$Matches[2]]=$Matches[1]
    }
    if(!$index.ContainsKey('BDuongStacks.exe') -or $index.Count -gt 4096){throw 'Incomplete file inventory'}
    return $index
}
$next=Read-Inventory ([IO.File]::ReadAllBytes("$Dist/Files-v$Version.sha256"))
$trust=[Security.Cryptography.ECDsa]::Create()
$trust.ImportFromPem((Get-Content "$PSScriptRoot/../Core/UpdateTrust.pem" -Raw))
$web=[Net.Http.HttpClient]::new()
$web.DefaultRequestHeaders.UserAgent.ParseAdd('BDuongStacks-Packager/1')
function Read-PreviousAsset([string]$Tag,[string]$Asset) {
    if($CatalogCache -and (Test-Path -LiteralPath "$CatalogCache/$Tag/$Asset")){
        return ,([IO.File]::ReadAllBytes("$CatalogCache/$Tag/$Asset"))
    }
    $url="https://github.com/$repo/releases/download/$Tag/$Asset"
    return ,($web.GetByteArrayAsync($url).GetAwaiter().GetResult())
}
try {
    $sources=@(Get-Content "$PSScriptRoot/delta-bases.txt" | Where-Object {$_})
    if(!$sources.Count -or $sources.Count -gt 24){throw 'Expected 1-24 supported base versions'}
    foreach($base in $sources) {
        if($base -cnotmatch '^\d+\.\d+\.\d+$' -or [version]$base -ge [version]$Version){throw 'Invalid delta source'}
        $tag="v$base"
        $file="Files-$tag.sha256"
        $manifest=Read-PreviousAsset $tag 'SHA256SUMS.txt'
        $sig=Read-PreviousAsset $tag 'SHA256SUMS.sig'
        if(!$trust.VerifyData($manifest,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)){throw "Failed to authenticate $tag"}
        $data=Read-PreviousAsset $tag $file
        $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
        if(([Text.Encoding]::ASCII.GetString($manifest) -split '\r?\n') -notcontains "$digest  $file"){throw "Inventory mismatch $tag"}
        $prior=Read-Inventory $data
        $changed=@($next.Keys | Where-Object {$next[$_] -ne $prior[$_]} | Sort-Object)
        $removed=@($prior.Keys | Where-Object {!$next.ContainsKey($_)} | Sort-Object)
        $prefix="BDuongStacks-$Version-win-x64/"
        $archive="$Dist/BDuongStacks-$Version-from-$base.zip"
        $zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach($path in $changed){
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $Payload $path),$prefix+$path)
            }
            if($removed.Count){
                $writer=[IO.StreamWriter]::new($zip.CreateEntry('removed.sha256').Open(),[Text.Encoding]::ASCII)
                try { foreach($path in $removed){$writer.WriteLine("$($prior[$path])  $path")} }
                finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
        $zip=[IO.Compression.ZipFile]::OpenRead($archive)
        try {
            if($zip.Entries.Count -ne ($changed.Count+[int]($removed.Count -gt 0))){throw 'Delta file count'}
            foreach($path in $changed){
                $stream=$zip.GetEntry($prefix+$path).Open()
                try {if((Get-FileHash -InputStream $stream).Hash -ne $next[$path]){throw "Delta mismatch $path"}}
                finally {$stream.Dispose()}
            }
        } finally { $zip.Dispose() }
        "PASS · patch $base -> $Version · $($changed.Count) changed · $($removed.Count) retired · $((Get-Item $archive).Length) bytes"
    }
} finally { $web.Dispose(); $trust.Dispose() }){throw 'Unsafe file path'}
        $index[$rel]=$hash
    }
    if(!$index.ContainsKey('BDuongStacks.exe') -or $index.Count -gt 4096){throw 'Incomplete file inventory'}
    return $index
}
$next=Read-Inventory ([IO.File]::ReadAllBytes("$Dist/Files-v$Version.sha256"))
$trust=[Security.Cryptography.ECDsa]::Create()
$trust.ImportFromPem((Get-Content "$PSScriptRoot/../Core/UpdateTrust.pem" -Raw))
$web=[Net.Http.HttpClient]::new()
$web.DefaultRequestHeaders.UserAgent.ParseAdd('BDuongStacks-Packager/1')
function Read-PreviousAsset([string]$Tag,[string]$Asset) {
    if($CatalogCache -and (Test-Path -LiteralPath "$CatalogCache/$Tag/$Asset")){
        return ,([IO.File]::ReadAllBytes("$CatalogCache/$Tag/$Asset"))
    }
    $url="https://github.com/$repo/releases/download/$Tag/$Asset"
    return ,($web.GetByteArrayAsync($url).GetAwaiter().GetResult())
}
try {
    $sources=@(Get-Content "$PSScriptRoot/delta-bases.txt" | Where-Object {$_})
    if(!$sources.Count -or $sources.Count -gt 24){throw 'Expected 1-24 supported base versions'}
    foreach($base in $sources) {
        if($base -cnotmatch '^\d+\.\d+\.\d+$' -or [version]$base -ge [version]$Version){throw 'Invalid delta source'}
        $tag="v$base"
        $file="Files-$tag.sha256"
        $manifest=Read-PreviousAsset $tag 'SHA256SUMS.txt'
        $sig=Read-PreviousAsset $tag 'SHA256SUMS.sig'
        if(!$trust.VerifyData($manifest,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)){throw "Failed to authenticate $tag"}
        $data=Read-PreviousAsset $tag $file
        $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
        if(([Text.Encoding]::ASCII.GetString($manifest) -split '\r?\n') -notcontains "$digest  $file"){throw "Inventory mismatch $tag"}
        $prior=Read-Inventory $data
        $changed=@($next.Keys | Where-Object {$next[$_] -ne $prior[$_]} | Sort-Object)
        $removed=@($prior.Keys | Where-Object {!$next.ContainsKey($_)} | Sort-Object)
        $prefix="BDuongStacks-$Version-win-x64/"
        $archive="$Dist/BDuongStacks-$Version-from-$base.zip"
        $zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach($path in $changed){
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $Payload $path),$prefix+$path)
            }
            if($removed.Count){
                $writer=[IO.StreamWriter]::new($zip.CreateEntry('removed.sha256').Open(),[Text.Encoding]::ASCII)
                try { foreach($path in $removed){$writer.WriteLine("$($prior[$path])  $path")} }
                finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
        $zip=[IO.Compression.ZipFile]::OpenRead($archive)
        try {
            if($zip.Entries.Count -ne ($changed.Count+[int]($removed.Count -gt 0))){throw 'Delta file count'}
            foreach($path in $changed){
                $stream=$zip.GetEntry($prefix+$path).Open()
                try {if((Get-FileHash -InputStream $stream).Hash -ne $next[$path]){throw "Delta mismatch $path"}}
                finally {$stream.Dispose()}
            }
        } finally { $zip.Dispose() }
        "PASS · patch $base -> $Version · $($changed.Count) changed · $($removed.Count) retired · $((Get-Item $archive).Length) bytes"
    }
} finally { $web.Dispose(); $trust.Dispose() } -or
            $index.ContainsKey($Matches[2])) {throw 'Malformed file inventory'}
        $index[$Matches[2]]=$Matches[1]
    }
    if(!$index.ContainsKey('BDuongStacks.exe') -or $index.Count -gt 4096){throw 'Incomplete file inventory'}
    return $index
}
$next=Read-Inventory ([IO.File]::ReadAllBytes("$Dist/Files-v$Version.sha256"))
$trust=[Security.Cryptography.ECDsa]::Create()
$trust.ImportFromPem((Get-Content "$PSScriptRoot/../Core/UpdateTrust.pem" -Raw))
$web=[Net.Http.HttpClient]::new()
$web.DefaultRequestHeaders.UserAgent.ParseAdd('BDuongStacks-Packager/1')
function Read-PreviousAsset([string]$Tag,[string]$Asset) {
    if($CatalogCache -and (Test-Path -LiteralPath "$CatalogCache/$Tag/$Asset")){
        return ,([IO.File]::ReadAllBytes("$CatalogCache/$Tag/$Asset"))
    }
    $url="https://github.com/$repo/releases/download/$Tag/$Asset"
    return ,($web.GetByteArrayAsync($url).GetAwaiter().GetResult())
}
try {
    $sources=@(Get-Content "$PSScriptRoot/delta-bases.txt" | Where-Object {$_})
    if(!$sources.Count -or $sources.Count -gt 24){throw 'Expected 1-24 supported base versions'}
    foreach($base in $sources) {
        if($base -cnotmatch '^\d+\.\d+\.\d+$' -or [version]$base -ge [version]$Version){throw 'Invalid delta source'}
        $tag="v$base"
        $file="Files-$tag.sha256"
        $manifest=Read-PreviousAsset $tag 'SHA256SUMS.txt'
        $sig=Read-PreviousAsset $tag 'SHA256SUMS.sig'
        if(!$trust.VerifyData($manifest,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256)){throw "Failed to authenticate $tag"}
        $data=Read-PreviousAsset $tag $file
        $digest=[Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($data))
        if(([Text.Encoding]::ASCII.GetString($manifest) -split '\r?\n') -notcontains "$digest  $file"){throw "Inventory mismatch $tag"}
        $prior=Read-Inventory $data
        $changed=@($next.Keys | Where-Object {$next[$_] -ne $prior[$_]} | Sort-Object)
        $removed=@($prior.Keys | Where-Object {!$next.ContainsKey($_)} | Sort-Object)
        $prefix="BDuongStacks-$Version-win-x64/"
        $archive="$Dist/BDuongStacks-$Version-from-$base.zip"
        $zip=[IO.Compression.ZipFile]::Open($archive,[IO.Compression.ZipArchiveMode]::Create)
        try {
            foreach($path in $changed){
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,(Join-Path $Payload $path),$prefix+$path)
            }
            if($removed.Count){
                $writer=[IO.StreamWriter]::new($zip.CreateEntry('removed.sha256').Open(),[Text.Encoding]::ASCII)
                try { foreach($path in $removed){$writer.WriteLine("$($prior[$path])  $path")} }
                finally { $writer.Dispose() }
            }
        } finally { $zip.Dispose() }
        $zip=[IO.Compression.ZipFile]::OpenRead($archive)
        try {
            if($zip.Entries.Count -ne ($changed.Count+[int]($removed.Count -gt 0))){throw 'Delta file count'}
            foreach($path in $changed){
                $stream=$zip.GetEntry($prefix+$path).Open()
                try {if((Get-FileHash -InputStream $stream).Hash -ne $next[$path]){throw "Delta mismatch $path"}}
                finally {$stream.Dispose()}
            }
        } finally { $zip.Dispose() }
        "PASS · patch $base -> $Version · $($changed.Count) changed · $($removed.Count) retired · $((Get-Item $archive).Length) bytes"
    }
} finally { $web.Dispose(); $trust.Dispose() }
