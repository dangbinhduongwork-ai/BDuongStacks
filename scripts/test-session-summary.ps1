#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$file = [IO.Path]::GetTempFileName()
$other = [IO.Path]::GetTempFileName()
try {
    $time = [DateTimeOffset]::UtcNow
    $rows = 1..15 | ForEach-Object {
        [pscustomobject]@{
            utc=$time.AddSeconds($(if ($_ -lt 15) {$_} else {21})).UtcDateTime.ToString('O')
            texture='1600x720'; fps_cap=120; codec=if ($_ -lt 12) {'h264'} else {'h265'}
            requested_mbps=30; player='integrated'; video_buffer_ms=0; renderer='direct3d11'
            look_hz=120; mouse_dpi=800; mouse_feel='Competitive'; mouse_worker=1
            window_probe=[int]($_ -eq 13); rendered_fps=100+$_; skipped_frames=1; battery_c='38.5'
            session_combatmotion_n=100+$_; session_combatmotion_p95_ms=$_; session_combatmotion_p99_ms=20
        }
    }
    $rows | Export-Csv -LiteralPath $file
    $report = & "$PSScriptRoot/session-summary.ps1" -Path $file | ConvertFrom-Json
    $first = $report.videoSegments[0]
    if ($report.videoSegments.Count -ne 4 -or $first.samples -ne 11 -or $first.p10Fps -ne 102 -or
        $first.averageFps -ne 106 -or $first.skippedPct -ne 0.935 -or $report.excludedWindowProbes -ne 1 -or
        $report.lastSessionCombatMotionToSocket.p95ms -ne 15 -or $null -ne $report.videoSegments[1].p10Fps) {
        throw 'Session summary mismatch'
    }
    $new = $rows | Select-Object *,@{n='transport';e={'wifi'}},@{n='wifi_n';e={31}},@{n='wifi_age_seconds';e={'0.5'}},
        @{n='wifi_p95_ms';e={'12.5'}},@{n='wifi_median_ms';e={'5.0'}},@{n='session_scopedmotion_n';e={50}},
        @{n='session_scopedmotion_p95_ms';e={'8.0'}},@{n='session_scopedmotion_p99_ms';e={''}}
    $new[3].skipped_frames = $new[4].skipped_frames = 10
    $new[-1].transport='usb'
    $new | Export-Csv -LiteralPath $file
    $report = & "$PSScriptRoot/session-summary.ps1" -Path $file | ConvertFrom-Json
    if ($report.videoSegments[0].lastWifiAdbProbe.p95ms -ne 12.5 -or $report.videoSegments[0].longestHighSkipSamples -ne 2 -or
        $null -ne $report.videoSegments[-1].lastWifiAdbProbe -or $report.lastSessionScopedMotionToSocket.samples -ne 50) {
        throw 'Transport or scoped timing mismatch'
    }
    $trial=1..60 | ForEach-Object {
        $line=$rows[0] | Select-Object *,transport,video_segment,gpu_filter,gpu_strength,gpu_scaling
        $line.utc=$time.AddSeconds($_).UtcDateTime.ToString('O')
        $line.transport='usb'
        $line.video_segment=1
        $line.gpu_filter='off'
        $line.gpu_strength=0
        $line.rendered_fps=120
        $line.skipped_frames=0
        $line
    }
    $trial | Export-Csv -LiteralPath $file
    foreach ($line in $trial) {
        $line.gpu_filter='lite'
        $line.gpu_strength=30
        $line.gpu_scaling='native'
        $line.rendered_fps=117
        $line.skipped_frames=3
    }
    $trial | Export-Csv -LiteralPath $other
    $diff=& "$PSScriptRoot/compare-sessions.ps1" $file $other | ConvertFrom-Json
    if ($diff.candidateMinusBaseline.averageFps -ne -3 -or $diff.candidateMinusBaseline.p10Fps -ne -3 -or
        $diff.candidateMinusBaseline.skippedPercentagePoints -ne 2.5) { throw 'GPU comparison mismatch' }
    function Assert-TrialRefused([string]$Expected) {
        $trial | Export-Csv -LiteralPath $other
        try { $null=& "$PSScriptRoot/compare-sessions.ps1" $file $other }
        catch { if ($_.Exception.Message -like "*$Expected*") {return}; throw }
        throw 'Accepted unequal video sessions'
    }
    $trial[-1].video_segment=2
    Assert-TrialRefused 'một đoạn'
    $trial[-1].video_segment=1
    foreach ($line in $trial) { $line.transport='wifi' }
    Assert-TrialRefused 'transport'
    foreach ($line in $trial) { $line.transport='usb'; $line.gpu_filter='split' }
    Assert-TrialRefused 'GPU'
    foreach ($line in $trial) { $line.gpu_filter='full' }
    $trial[10].utc=$time.AddSeconds(11.6).UtcDateTime.ToString('O')
    Assert-TrialRefused '60 mẫu'
    Write-Output 'PASS · GPU A/B, colour change, mixed transport, split and irregular samples'
    Set-Content -LiteralPath $file -Value "utc,unknown","bad,0"
    try { & "$PSScriptRoot/session-summary.ps1" -Path $file; throw 'Missing columns accepted' }
    catch { if ($_.Exception.Message -notmatch 'Missing column') { throw } }
    Write-Output 'PASS · segmented sample CSV, missing columns, probe and cumulative latency'
} finally { Remove-Item -LiteralPath $file,$other }
