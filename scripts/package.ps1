#Requires -Version 7.0
param([string]$Iscc="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe")
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    if (([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.ProductChannel -cne 'Community') {
        throw 'Only Community builds may be packaged.'
    }
    if (!(Test-Path $Iscc)) {throw "Supply -Iscc with Inno Setup 6 compiler path"}
    $version=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.Version
    $base="BDuongStacks-$version-win-x64"
    $root=Join-Path $PWD "artifacts/package-$([guid]::NewGuid())"
    $out=Join-Path $root $base
    $dist=Join-Path $root dist
    New-Item -ItemType Directory -Path $dist | Out-Null
    & "$PSScriptRoot/setup.ps1"
    & "$PSScriptRoot/check.ps1"
    dotnet publish App/BDuongStacks.csproj -r win-x64 -c Release --self-contained true -o $out -p:DebugType=None -p:DebugSymbols=false
    if ($LASTEXITCODE) { throw 'Publish failed' }
    $engineId=([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup.EngineDirectory
    $engine=Join-Path $out "engine/$engineId"
    # Compare with the pinned ZIP, not an old or modified cache directory.
    $archive=[IO.Compression.ZipFile]::OpenRead("$PWD/.cache/scrcpy.zip")
    try {
        $entries=@($archive.Entries | Where-Object { $_.Name -and $_.Name -notmatch '\.(bat|vbs)$' })
        $published=@(Get-ChildItem "$out/engine" -Recurse -File -Force)
        if (!$entries.Count -or $published.Count -ne ($entries.Count+1)) {throw 'Unexpected engine content'}
        if ((Get-FileHash "$engine/BDSharp.exe").Hash -ne (Get-FileHash "$PWD/.cache/sharp/BDSharp.exe").Hash) { throw 'BDSharp mismatch' }
        foreach ($entry in $entries) {
            $file=Join-Path $engine $entry.Name
            $stream=$entry.Open()
            try { $expected=(Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
            if ((Get-FileHash -LiteralPath $file).Hash -ne $expected) {throw "Engine mismatch $file"}
        }
    } finally { $archive.Dispose() }
    Copy-Item licenses,docs $out -Recurse
    Copy-Item README.md,THIRD-PARTY.md,AGENTS.md $out
    & "$PSScriptRoot/smoke.ps1" -AppPath "$out/BDuongStacks.exe"
    [IO.Compression.ZipFile]::CreateFromDirectory($out,"$dist/$base.zip",[IO.Compression.CompressionLevel]::Optimal,$true)
    & "$PSScriptRoot/compile-installer.ps1" -Iscc $Iscc -Version $version -Payload $out -OutputDir $dist
    & "$PSScriptRoot/installer-signing.ps1" -Path "$dist/$base-Setup.exe" -Sign
    & "$PSScriptRoot/test-installer.ps1" -Iscc $Iscc -Payload $out -Smoke
    $inventory="$dist/Files-v$version.sha256"
    Get-ChildItem -LiteralPath $out -File -Recurse -Force | Sort-Object FullName | ForEach-Object {
        $relative=[IO.Path]::GetRelativePath($out,$_.FullName).Replace('\','/')
        "$((Get-FileHash -LiteralPath $_.FullName).Hash)  $relative"
    } | Set-Content -LiteralPath $inventory -Encoding ascii
    # The outer ZIP digest cannot detect corruption introduced during compression.
    $remaining = [Collections.Generic.Dictionary[string,string]]::new([StringComparer]::Ordinal)
    foreach ($line in Get-Content -LiteralPath $inventory) {
        $remaining.Add($line.Substring(66), $line.Substring(0,64))
    }
    $portable = [IO.Compression.ZipFile]::OpenRead("$dist/$base.zip")
    try {
        foreach ($entry in $portable.Entries) {
            if (!$entry.FullName.StartsWith("$base/", [StringComparison]::Ordinal)) {throw 'Unexpected portable archive root'}
            if (!$entry.Name) {continue}
            $name = $entry.FullName.Substring($base.Length + 1)
            $stream = $entry.Open()
            try {
                if (!$remaining.ContainsKey($name) -or (Get-FileHash -InputStream $stream).Hash -ne $remaining[$name]) {
                    throw "Portable archive mismatch: $name"
                }
            } finally { $stream.Dispose() }
            [void]$remaining.Remove($name)
        }
        if ($remaining.Count) {throw 'Portable archive incomplete'}
        Write-Host "PASS · verified every portable file against $inventory"
    } finally { $portable.Dispose() }
    & "$PSScriptRoot/build-deltas.ps1" -Dist $dist -Payload $out -Version $version
    $files=Get-ChildItem $dist -File
    $bases=@(Get-Content "$PSScriptRoot/delta-bases.txt" | Where-Object {$_})
    if($files.Count -ne (3+$bases.Count)){throw 'Unexpected release contents'}
    $files | ForEach-Object { "$( (Get-FileHash $_.FullName).Hash.ToLower() )  $($_.Name)" } |
        Set-Content -Encoding ascii "$dist/SHA256SUMS.txt"
    if((Get-Item "$dist/SHA256SUMS.txt").Length -gt 4096){throw 'Manifest exceeds legacy client limit'}
    (git rev-parse HEAD) | Set-Content "$root/revision.txt"
    $dist | Set-Content artifacts/current-package.txt
    Write-Host "Ready $dist"
} finally {Pop-Location}
