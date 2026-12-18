#Requires -Version 7.0
# Local Windows builds only. No installer, updater, signing, upload or publishing to GitHub.
$ErrorActionPreference = 'Stop'
Push-Location (Join-Path $PSScriptRoot '..')
try {
    $props = ([xml](Get-Content -Raw Directory.Build.props)).Project.PropertyGroup
    if ($props.ProductChannel -cne 'Preview') { throw 'Not a preview revision' }
    $root = Join-Path $PWD "artifacts/preview-$($props.Version)-$([guid]::NewGuid())"
    New-Item -ItemType Directory -Path $root | Out-Null
    & "$PSScriptRoot/setup.ps1"
    foreach ($edition in 'Free','Pro') {
        $output = Join-Path $root $edition
        $pro = $edition -eq 'Pro'
        dotnet publish App -c Release -r win-x64 --self-contained true --artifacts-path "$root/build-$edition" -o $output "-p:ProPreview=$pro" -p:DebugType=None -p:DebugSymbols=false --warnaserror
        if ($LASTEXITCODE) { throw "Failed to build $edition" }
        Copy-Item licenses $output -Recurse
        Copy-Item THIRD-PARTY.md $output
        New-Item -ItemType Directory -Path "$output/docs" | Out-Null
        Copy-Item docs/COMMERCIAL.md "$output/docs"
        & "$PSScriptRoot/audit-preview.ps1" -BuildRoot $output
        Copy-Item "artifacts/audit-$($props.Version).json" "$root/audit-$edition.json"
        & "$PSScriptRoot/smoke.ps1" -AppPath "$output/BDuongStacks.exe" -Edition $edition
    }
    $root | Set-Content artifacts/current-preview.txt
    Write-Output "PASS · local preview builds in $root"
} finally { Pop-Location }
