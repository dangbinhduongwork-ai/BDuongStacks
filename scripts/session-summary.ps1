#Requires -Version 7.0
# Read an explicitly exported CSV. No ADB, network, profiles, or automatic reporting.
param([Parameter(Mandatory)][string]$Path)
$ErrorActionPreference = 'Stop'
if ((Get-Item -LiteralPath $Path).Length -gt 64MB) { throw 'CSV too large' }
$rows = @(Import-Csv -LiteralPath $Path | Select-Object -First 21601)
if (!$rows.Count -or $rows.Count -gt 21600) { throw 'Expected 1 to 21600 samples' }
$fields = 'texture','fps_cap','codec','requested_mbps','player','video_buffer_ms','renderer','look_hz','mouse_dpi','mouse_feel','mouse_worker'
foreach ($field in $fields + @('utc','rendered_fps','skipped_frames','battery_c','window_probe','session_combatmotion_n','session_combatmotion_p95_ms','session_combatmotion_p99_ms')) {
    if ($field -notin $rows[0].PSObject.Properties.Name) { throw "Missing column $field" }
}
$segments = [Collections.Generic.List[object]]::new()
if ('transport' -in $rows[0].PSObject.Properties.Name) { $fields += 'transport' }
foreach ($column in 'video_segment','gpu_filter','gpu_strength','gpu_scaling') {
    if ($column -in $rows[0].PSObject.Properties.Name) { $fields += $column }
}
$scoped = $null
$last = $null
$combat = $null
$probe = 0
foreach ($row in $rows) {
    $at = [DateTimeOffset]::ParseExact($row.utc,'O',[Globalization.CultureInfo]::InvariantCulture)
    if ($row.rendered_fps -notmatch '^\d{1,5}$' -or $row.skipped_frames -notmatch '^\d{1,8}$' -or $row.window_probe -notin '0','1') {
        throw 'Invalid frame sample'
    }
    if ($row.session_combatmotion_n -match '^[1-9]\d*$') {
        # Already cumulative across video restarts. Never average percentiles.
        $combat = [ordered]@{ samples=[long]$row.session_combatmotion_n; p95ms=$row.session_combatmotion_p95_ms; p99ms=$row.session_combatmotion_p99_ms }
    }
    if ($row.window_probe -eq '1') { $probe++; $last = $null; continue }
    if ($row.session_scopedmotion_n -match '^[1-9]\d{0,14}$') {
        $scoped = [ordered]@{ samples=[long]$row.session_scopedmotion_n; p95ms=$row.session_scopedmotion_p95_ms; p99ms=$row.session_scopedmotion_p99_ms }
    }
    $config = $row | Select-Object -Property $fields
    $key = $config | ConvertTo-Json -Compress
    if (!$last -or $previous -cne $key -or ($at-$last).TotalSeconds -gt 5 -or $at -le $last) {
        $segment = [pscustomobject]@{ config=$config; started=$at; elapsed=0; fps=[Collections.Generic.List[int]]::new(); skipped=0L; peakC=$null; wifi=$null; maxBurst=0; burst=0; continuous=$true }
        $segments.Add($segment)
    } elseif (($at-$last).TotalSeconds -lt .5 -or ($at-$last).TotalSeconds -gt 1.5) {
        $segment.continuous=$false
    }
    $segment.elapsed = ($at-$segment.started).TotalSeconds
    $segment.fps.Add([int]$row.rendered_fps)
    $segment.skipped += [long]$row.skipped_frames
    $totalHere = [long]$row.rendered_fps + [long]$row.skipped_frames
    if ($totalHere -ge 20 -and [long]$row.skipped_frames * 20 -ge $totalHere) {
        $segment.burst++
        $segment.maxBurst = [Math]::Max($segment.maxBurst, $segment.burst)
    } else { $segment.burst = 0 }
    # The same probe appears on several frames. Report only a fresh reading
    # at the end of its segment, never a mean of repeated percentiles.
    $segment.wifi = $null
    if ($row.transport -eq 'wifi' -and $row.wifi_n -eq '31' -and $row.wifi_age_seconds -match '^\d{1,3}(\.\d+)?$' -and
        [double]$row.wifi_age_seconds -le [Math]::Min(45.0, $segment.elapsed + 0.05) -and
        $row.wifi_p95_ms -match '^\d{1,5}(\.\d+)?$' -and $row.wifi_median_ms -match '^\d{1,5}(\.\d+)?$' -and
        [double]$row.wifi_p95_ms -ge [double]$row.wifi_median_ms) {
        $segment.wifi = [ordered]@{ p95ms=[double]$row.wifi_p95_ms; medianMs=[double]$row.wifi_median_ms; ageSeconds=[double]$row.wifi_age_seconds }
    }
    if ($row.battery_c -match '^\d{1,3}(\.\d+)?$' -and [double]$row.battery_c -gt $segment.peakC) { $segment.peakC=[double]$row.battery_c }
    $previous=$key
    $last=$at
}
$streams = foreach ($s in $segments) {
    $s.fps.Sort()
    $stats = $s.fps | Measure-Object -Average -Sum
    $total = $stats.Sum + $s.skipped
    [ordered]@{
        config=$s.config; samples=$stats.Count; spanSeconds=[Math]::Round($s.elapsed,2)
        regularIntervals=$s.continuous
        averageFps=[Math]::Round($stats.Average,2)
        p10Fps=if ($stats.Count -ge 10) { $s.fps[[int][Math]::Ceiling($stats.Count/10)-1] }
        skippedPct=if ($total -gt 0) { [Math]::Round(100*$s.skipped/$total,3) }
        peakBatteryC=$s.peakC
        longestHighSkipSamples=$s.maxBurst
        lastWifiAdbProbe=$s.wifi
    }
}
[ordered]@{ videoSegments=@($streams); excludedWindowProbes=$probe; lastSessionCombatMotionToSocket=$combat; lastSessionScopedMotionToSocket=$scoped } | ConvertTo-Json -Depth 5
