#Requires -Version 7.0
param([Parameter(Mandatory)][string]$AppPath)
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot "../artifacts/smoke-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $folder | Out-Null
$proc=Start-Process -WindowStyle Hidden -FilePath $AppPath -ArgumentList "--smoke ""$folder""" -PassThru
if (!$proc.WaitForExit(40000)) { throw "Smoke timeout" }
if ($proc.ExitCode -ne 0 -or !(Test-Path "$folder/titlebar.png") -or !(Test-Path "$folder/review.png") -or !(Test-Path "$folder/dialog.png") -or !(Test-Path "$folder/playback.png") -or @(Get-ChildItem -LiteralPath $folder -Filter 'page-*.png').Count -ne 5) {
    if (Test-Path "$folder/error.log") {Get-Content "$folder/error.log"}
    throw "UI smoke failed for $AppPath"
}
Write-Host "PASS · 5 screens, liquid navigation at 8 widths, clock reversal, updater cancel, rail at 3 sizes, glass dialogs, FPS setting, keymap, engine version · $folder"
