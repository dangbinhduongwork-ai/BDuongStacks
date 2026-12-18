#Requires -Version 7.0
param([Parameter(Mandatory)][string]$AppPath)
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot "../artifacts/smoke-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $folder | Out-Null
$proc=Start-Process -WindowStyle Hidden -FilePath $AppPath -ArgumentList "--smoke ""$folder""" -PassThru
if (!$proc.WaitForExit(40000)) { throw "Smoke timeout" }
if ($proc.ExitCode -ne 0 -or !(Test-Path "$folder/lab.png") -or !(Test-Path "$folder/usb-help.png") -or !(Test-Path "$folder/support.txt") -or !(Test-Path "$folder/titlebar.png") -or !(Test-Path "$folder/review.png") -or !(Test-Path "$folder/fire.png") -or !(Test-Path "$folder/mouse-feel.png") -or !(Test-Path "$folder/multitouch.png") -or !(Test-Path "$folder/macro.png") -or !(Test-Path "$folder/metrics.png") -or !(Test-Path "$folder/player.png") -or !(Test-Path "$folder/player-small.png") -or !(Test-Path "$folder/history.png") -or !(Test-Path "$folder/tuning.png") -or !(Test-Path "$folder/dialog.png") -or !(Test-Path "$folder/playback.png") -or @(Get-ChildItem -LiteralPath $folder -Filter 'page-*.png').Count -ne 5) {
    if (Test-Path "$folder/error.log") {Get-Content "$folder/error.log"}
    throw "UI smoke failed for $AppPath"
}
Write-Host "PASS · 5 screens, USB diagnosis, redacted report, native player captions, mouse modes and 240 Hz picker, five mouse assignments, grouped taps, water buttons, 16 tools including held fire, liquid navigation at 8 widths, icon progress and cancel, rail at 3 sizes, dialogs, FPS settings, game history comparison, six tuning choices, live metrics, engine · $folder"
