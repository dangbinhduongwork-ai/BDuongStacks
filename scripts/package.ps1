#Requires -Version 7.0
param([string]$Iscc="$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe")
$ErrorActionPreference='Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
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
    if ((Test-Path "$out/engine/fixture-only") -or (Test-Path "$out/engine/adb.dll")) {throw 'Found a test bridge'}
    foreach($file in (Get-ChildItem "$out/engine" -File)) {
        $original=Join-Path "$PWD/.cache/scrcpy-win64-v5.1" $file.Name
        if((Get-FileHash $file.FullName).Hash -ne (Get-FileHash $original).Hash){throw "Engine mismatch"}
    }
    Copy-Item licenses,docs $out -Recurse
    Copy-Item README.md,THIRD-PARTY.md,AGENTS.md $out
    & "$PSScriptRoot/smoke.ps1" -AppPath "$out/BDuongStacks.exe"
    [IO.Compression.ZipFile]::CreateFromDirectory($out,"$dist/$base.zip",[IO.Compression.CompressionLevel]::Optimal,$true)
    & $Iscc /Qp "/DVersion=$version" "/DPayload=$out" "/O$dist" "$PSScriptRoot/installer.iss"
    if($LASTEXITCODE){throw 'Installer failed'}
    $files=Get-ChildItem $dist -File
    if($files.Count -ne 2){throw 'Unexpected release contents'}
    $files | ForEach-Object { "$( (Get-FileHash $_.FullName).Hash.ToLower() )  $($_.Name)" } |
        Set-Content -Encoding ascii "$dist/SHA256SUMS.txt"
    (git rev-parse HEAD) | Set-Content "$root/revision.txt"
    $dist | Set-Content artifacts/current-package.txt
    Write-Host "Ready $dist"
} finally {Pop-Location}
