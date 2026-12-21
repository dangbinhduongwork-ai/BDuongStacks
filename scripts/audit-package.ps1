#Requires -Version 7.0
param([string]$BuildRoot = "$PSScriptRoot/../artifacts/bin/BDuongStacks/release")
$ErrorActionPreference='Stop'
$root = Split-Path $PSScriptRoot
$props = ([xml](Get-Content -Raw "$root/Directory.Build.props")).Project.PropertyGroup
if ($props.ProductChannel -cne 'Community') { throw 'Expected Community' }
$version = [Diagnostics.FileVersionInfo]::GetVersionInfo((Resolve-Path "$BuildRoot/BDuongStacks.dll")).FileVersion
if ($version -ne "$($props.Version).0") { throw 'Rebuild the app before the audit' }
$zip = "$root/.cache/scrcpy.zip"
$pin = 'c605b06a5875f54dcceecc499dcee0eca0e3102ecfacf738660c12dbcbdc78d4'
if ((Get-FileHash $zip).Hash -ne $pin) { throw 'Unexpected engine archive' }
$components = @{
    'scrcpy' = @('scrcpy.exe','scrcpy-server','scrcpy.png','disconnected.png','LICENSE.txt')
    'Android platform-tools' = @('adb.exe','AdbWinApi.dll','AdbWinUsbApi.dll')
    'FFmpeg' = @('avcodec-63.dll','avformat-63.dll','avutil-61.dll','swresample-7.dll')
    'libusb' = @('libusb-1.0.dll')
    'SDL' = @('SDL3.dll')
}
$notices = @('android-platform-tools','dav1d','desktop','dotnet-notices','dotnet','LGPL-2.1','libusb','SDL','NIS','llvm-mingw')
$rows = [Collections.Generic.List[object]]::new()
function Add-InventoryFile([string]$Component,[string]$Path) {
    $item = Get-Item -LiteralPath $Path
    if (!$item.Length) { throw "Empty file $Path" }
    $rows.Add([ordered]@{ component=$Component; file=$item.Name; sha256=(Get-FileHash -LiteralPath $Path).Hash })
}
foreach ($name in $notices) { Add-InventoryFile 'notice' "$root/licenses/$name.txt" }
foreach ($name in 'Microsoft.Windows.SDK.NET.dll','WinRT.Runtime.dll') { Add-InventoryFile 'Windows SDK' "$BuildRoot/$name" }
$engine = "$BuildRoot/engine/$($props.EngineDirectory)"
$archive = [IO.Compression.ZipFile]::OpenRead($zip)
try {
    $members = @($archive.Entries | Where-Object { $_.Name -and $_.Name -notmatch '\.(bat|vbs)$' })
    $expected = @($components.Values | ForEach-Object { $_ })
    $actual = @(Get-ChildItem "$BuildRoot/engine" -File -Recurse -Force)
    if ($actual.Count -ne ($expected.Count+1) -or $members.Count -ne $expected.Count) { throw 'Unexpected engine file count' }
    if ((Get-FileHash "$engine/BDSharp.exe").Hash -ne (Get-FileHash "$root/.cache/sharp/BDSharp.exe").Hash) { throw 'Unexpected BDSharp build' }
    Add-InventoryFile 'BDSharp' "$engine/BDSharp.exe"
    foreach ($part in $components.Keys | Sort-Object) {
        foreach ($name in $components[$part]) {
            $member = @($members | Where-Object Name -CEQ $name)
            if ($member.Count -ne 1) { throw "Unexpected archive contents for $name" }
            $path = Join-Path $engine $name
            Add-InventoryFile $part $path
            $stream = $member[0].Open()
            try { $hash = (Get-FileHash -InputStream $stream).Hash } finally { $stream.Dispose() }
            if ($rows[-1].sha256 -ne $hash) { throw "Engine mismatch $name" }
            if ($part -eq 'FFmpeg') {
                $text = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($path))
                $flags = [regex]::Match($text,'--prefix=[ -~]+').Value
                if ($text -notmatch 'license: LGPL version 2\.1 or later' -or $flags -notmatch '--enable-shared' -or
                    $flags -match '--enable-(gpl|nonfree|version3)\b') { throw "Review FFmpeg build $name" }
                $rows[-1].configuration = $flags
            }
        }
    }
} finally { $archive.Dispose() }
$report = "$root/artifacts/audit-$($props.Version).json"
[ordered]@{
    version=$props.Version; channel=$props.ProductChannel; scrcpyZip=$pin
    commercialClearance='pending'; inventory=$rows
} | ConvertTo-Json -Depth 5 | Set-Content -Encoding utf8 $report
Write-Host "PASS · $($rows.Count) files checked · commercial review pending · $report"
