#Requires -Version 7.0
$ErrorActionPreference = 'Stop'
$file = [IO.Path]::GetTempFileName()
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
    $rows | Export-Csv -LiteralPath $file -NoTypeInformation
    $report = & "$PSScriptRoot/session-summary.ps1" -Path $file | ConvertFrom-Json
    $first = $report.videoSegments[0]
    if ($report.videoSegments.Count -ne 4 -or $first.samples -ne 11 -or $first.p10Fps -ne 102 -or
        $first.averageFps -ne 106 -or $first.skippedPct -ne 0.935 -or $report.excludedWindowProbes -ne 1 -or
        $report.lastSessionCombatMotionToSocket.p95ms -ne 15 -or $null -ne $report.videoSegments[1].p10Fps) {
        throw 'Session summary mismatch'
    }
    Set-Content -LiteralPath $file -Value "utc,unknown","bad,0"
    try { & "$PSScriptRoot/session-summary.ps1" -Path $file; throw 'Missing columns accepted' }
    catch { if ($_.Exception.Message -notmatch 'Missing column') { throw } }
    Write-Output 'PASS · segmented sample CSV, missing columns, probe and cumulative latency'
} finally { Remove-Item -LiteralPath $file }
