#Requires -Version 7.0
# Compare two explicitly exported, single-setting sessions. No device access.
param([Parameter(Mandatory)][string]$Baseline,[Parameter(Mandatory)][string]$Candidate)
$ErrorActionPreference='Stop'
function Read-VideoTrial([string]$File) {
    $report=& "$PSScriptRoot/session-summary.ps1" -Path $File | ConvertFrom-Json
    if ($report.videoSegments.Count -ne 1 -or $report.excludedWindowProbes) {
        throw 'Cần một đoạn liên tục, không đổi chế độ hay xen lượt đo cửa sổ.'
    }
    $s=$report.videoSegments[0]
    if ($s.samples -lt 60 -or !$s.regularIntervals -or
        [Math]::Abs($s.spanSeconds-($s.samples-1)) -gt .05*($s.samples-1) -or $null -eq $s.skippedPct) {
        throw 'Cần ít nhất 60 mẫu video đều, khoảng một giây mỗi mẫu.'
    }
    $c=$s.config
    if ($c.transport -notin 'usb','wifi' -or $c.video_segment -notmatch '^[1-9]\d*$' -or
        $c.gpu_filter -notin 'off','bypass','lite','full' -or
        ($c.gpu_filter -in 'lite','full' -and ($c.gpu_strength -notmatch '^([1-9]\d?|100)$' -or
        $c.gpu_scaling -notin 'native','upscale'))) {
        throw 'Cần CSV từ v1.52.0 có trạng thái GPU xác định và không chia đôi màn hình.'
    }
    return $s
}
$a=Read-VideoTrial $Baseline
$b=Read-VideoTrial $Candidate
foreach ($name in 'transport','texture','fps_cap','codec','requested_mbps','player','video_buffer_ms','renderer','look_hz','mouse_dpi','mouse_feel','mouse_worker') {
    if ([string]::IsNullOrWhiteSpace($a.config.$name) -or $a.config.$name -cne $b.config.$name) {
        throw "Không đủ điều kiện đối chiếu cùng cấu hình ($name)."
    }
}
if ([Math]::Abs($a.samples-$b.samples) -gt .1*[Math]::Min($a.samples,$b.samples)) {
    throw 'Độ dài hai lượt đo chênh quá 10%.'
}
# A session-wide percentile may include samples from before CSV capture.
# Do not subtract it or turn it into a per-filter response estimate.
[ordered]@{
    baseline=$a
    candidate=$b
    candidateMinusBaseline=[ordered]@{
        averageFps=[Math]::Round($b.averageFps-$a.averageFps,2)
        p10Fps=$b.p10Fps-$a.p10Fps
        skippedPercentagePoints=[Math]::Round($b.skippedPct-$a.skippedPct,3)
    }
    scope='FPS chiếu trên PC. Cần tự đối chiếu cùng máy, cùng cảnh và nhiệt độ. Chưa đo độ trễ bấm đến hình.'
} | ConvertTo-Json -Depth 6
