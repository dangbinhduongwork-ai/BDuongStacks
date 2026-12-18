#Requires -Version 7.0
param([Parameter(Mandatory)][string]$AppPath, [ValidateSet('Free','Pro')][string]$Edition='Free')
$ErrorActionPreference='Stop'
$folder=Join-Path $PSScriptRoot "../artifacts/smoke-$([guid]::NewGuid())"
New-Item -ItemType Directory -Path $folder | Out-Null
# Keep runtime failures visible in CI instead of waiting on a hidden apphost dialog.
$start=[Diagnostics.ProcessStartInfo]::new($AppPath)
$start.UseShellExecute=$false
$start.WindowStyle='Hidden'
$start.Environment['DOTNET_DISABLE_GUI_ERRORS']='1'
$start.ArgumentList.Add('--smoke')
$start.ArgumentList.Add($folder)
$proc=[Diagnostics.Process]::Start($start)
if (!$proc.WaitForExit(40000)) {
    if (!$proc.HasExited) { $proc.Kill() }
    throw "Smoke timeout for $AppPath"
}
if ($proc.ExitCode -ne 0 -and !(Test-Path "$folder/error.log")) {
    throw "Smoke process exited with $($proc.ExitCode) for $AppPath. Check the build output for stale runtime files."
}
if ($proc.ExitCode -ne 0) { Get-Content "$folder/error.log"; throw "UI smoke failed for $AppPath" }
if ((Get-Content "$folder/edition.txt" -Raw) -cne $Edition) { throw "Unexpected edition. Expected $Edition" }
if ($Edition -eq 'Free') {
    foreach ($name in 'page-0','page-1','page-2','page-3','page-4','usb-help','titlebar','player','player-small','playback','compact') {
        if (!(Test-Path "$folder/$name.png")) { throw "Missing Free capture $name" }
    }
    Write-Output "PASS · Free · five pages, compact controls, video caps, shooter, grouped touch and map limits · $folder"
    return
}
if ($proc.ExitCode -ne 0 -or !(Test-Path "$folder/lab.png") -or !(Test-Path "$folder/usb-help.png") -or !(Test-Path "$folder/support.txt") -or !(Test-Path "$folder/titlebar.png") -or !(Test-Path "$folder/review.png") -or !(Test-Path "$folder/fire.png") -or !(Test-Path "$folder/mouse-feel.png") -or !(Test-Path "$folder/multitouch.png") -or !(Test-Path "$folder/macro.png") -or !(Test-Path "$folder/metrics.png") -or !(Test-Path "$folder/player.png") -or !(Test-Path "$folder/player-small.png") -or !(Test-Path "$folder/history.png") -or !(Test-Path "$folder/tuning.png") -or !(Test-Path "$folder/dialog.png") -or !(Test-Path "$folder/playback.png") -or @(Get-ChildItem -LiteralPath $folder -Filter 'page-*.png').Count -ne 5) {
    if (Test-Path "$folder/error.log") {Get-Content "$folder/error.log"}
    throw "UI smoke failed for $AppPath"
}
Write-Output "PASS · Pro · 5 screens, USB diagnosis, redacted report, native player captions, mouse modes and 240 Hz picker, five mouse assignments, grouped taps, water buttons, 16 tools including held fire, liquid navigation at 8 widths, icon progress and cancel, rail at 3 sizes, dialogs, FPS settings, game history comparison, six tuning choices, live metrics, engine · $folder"
