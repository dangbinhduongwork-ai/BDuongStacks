namespace BDuong;

// An opt-in change to a single video component for this connection only.
// The caller has already applied the player's explicit profile and video history.
public sealed record PlaybackTrial(Options Settings, Plan? Restore, string Hint)
{
    public static PlaybackTrial Choose(Phone phone, Options settings, TuningProfile? profile, bool physical,
        IReadOnlyList<PlayRun> history, DateTimeOffset now)
    {
        PlaybackTrial Keep(string hint = "") => new(settings, null, hint);
        if (!settings.SmartFps || !settings.UseHistory || !settings.FpsGame || !physical || settings.Record ||
            settings.Fps != 0 || settings.Size != 0 || settings.Mbps != 0 || settings.MonitorHz <= 0 ||
            profile is not { Mode: TuneMode.Auto, UseCodec: false, UseDecoder: false } ||
            !PerformanceStudy.Cool(phone.BatteryC)) return Keep();
        var report = profile.Report;
        if (!report.Matches(phone) || profile.NeedsRefresh(phone) || report.RunId == Guid.Empty || report.Captured > now ||
            report.Captured < now.AddDays(-30) || report.Levels.Any(r => !r.Video.PhysicalUsb)) return Keep();
        var stable = report.Baseline;
        var original = Plan.Pick(phone, settings);
        if (!TuneReport.Stable(stable) || PlayPolicy.Unsteady(stable.Transport) ||
            (original with { Audio = false }) != (report.Tested with { Fps = stable.Cap, Audio = false })) return Keep();
        if (report.MotionCost && report.Tested.Fps == stable.Cap && !settings.Competition)
            return new(settings with { Competition = true }, null,
                "Auto FPS · giảm chuyển động trong phiên này sau ba lần so sánh bật và tắt hiệu ứng.");
        var codec = report.Best;
        bool preferCodec = codec != null && codec.PhysicalUsb && codec.Codec != original.Codec &&
            codec.Codec is "h264" or "h265" && !PlayPolicy.Unsteady(codec.Transport) &&
            !string.IsNullOrWhiteSpace(stable.Decoder) &&
            string.Equals(codec.Decoder, stable.Decoder, StringComparison.OrdinalIgnoreCase);
        bool preferDecoder = report.CanSwitchDecoder && !PlayPolicy.Unsteady(report.Decode?.Video?.Transport);
        if (!preferCodec && !preferDecoder) return Keep();
        // Compare only two separately measured alternatives. Do not combine them.
        bool decoder = preferDecoder && (!preferCodec || report.Decode!.Video!.P10Fps >= codec!.P10Fps);
        var changed = decoder ? settings with { Hardware = !original.Hardware } : settings with { Codec = codec!.Codec };
        var candidate = Plan.Pick(phone, changed);
        var mode = PlayerMode.Pick(changed);
        var recent = history.Where(r => r.Gpu==null && r.CompleteWindows && r.Matches(phone, settings.MonitorHz) && r.Mode == mode && r.Video == candidate &&
            r.Ended > report.Captured && r.Ended <= now && PerformanceStudy.Cool(r.PeakC) && r.Texture == stable.Texture)
            .OrderByDescending(r => r.Ended).DistinctBy(r => r.SessionId).Take(2).ToArray();
        if (recent.Length == 2 && recent.All(r => r.Stats.LossPercent > 2 ||
            r.Stats.MeanFps >= .85 * candidate.Fps && r.Stats.P10Fps < .70 * candidate.Fps))
            return Keep("Auto FPS · giữ cấu hình gốc sau hai phiên thử thiếu ổn định.");
        string label = decoder ? (changed.Hardware ? "giải mã GPU tự chọn" : "giải mã CPU") : changed.Codec.ToUpperInvariant();
        return new(changed, original, $"Auto FPS · thử {label} theo bài đo USB ở trần {candidate.Fps} FPS.");
    }
}
