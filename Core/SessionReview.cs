namespace BDuong;

// Explain the data available from an opt-in history entry. The renderer's
// one-second FPS samples cannot establish game FPS or click-to-photon latency.
public static class SessionReview
{
    // Missing an earlier sample window must not hide later, independent checkpoints.
    public static int Due(double seconds, int samples, int lastMinute)
    {
        int minute = seconds switch { >= 900 and < 905 => 15, >= 1800 and < 1805 => 30,
            >= 3600 and < 3605 => 60, _ => 0 };
        return minute > lastMinute && Math.Abs(seconds - samples) <= seconds * .05 ? minute : 0;
    }

    public static string Describe(PlayRun run)
    {
        string build=run.Build is { Build:>=0 } v ? $"v{v.ToString(3)}" : "Chưa rõ phiên bản";
        string summary=$"{build} · Android API {run.Device.Api} · {run.Device.Display.Label} · PC {run.MonitorHz} Hz";
        if (!run.Useful) return summary+" · Dữ liệu chưa đủ.";
        int cap=run.Video.Fps;
        if (run.Device.AutoHz<cap || run.MonitorHz<cap)
            return summary+" · Cần kiểm tra tần số hai màn hình so với trần đã chọn.";
        if (cap is not (60 or 90 or 120)) return summary;
        var windows=run.Checkpoints;
        if (run.Seconds<3600 || run.Endurance==null || windows is not {Length:3} ||
            windows[0]?.Minute!=15 || windows[1]?.Minute!=30 || windows[2]?.Minute!=60 ||
            windows.Any(p=>p.Video is not { Count:120, MeanFps:>0, P10Fps:>=0, LossPercent:>=0 and <=100 } ||
                p.Video.MeanFps>cap*1.1 || p.Video.P10Fps>cap*1.1))
            return summary+" · Chưa đủ ba mốc 15, 30 và 60 phút.";
        static bool Good(PlaybackStats s,int limit) => s.MeanFps>=limit*115d/120 &&
            s.P10Fps>=limit*112d/120 && s.LossPercent is >=0 and <.5;
        int passed=windows.Count(p=>Good(p.Video,cap));
        string tail=Good(run.Stats,cap) ? "Đủ nhịp trung bình, p10 và tỷ lệ bỏ của cả lượt." :
            "Cả lượt còn hụt FPS hoặc bỏ khung.";
        string input=PlayEvidence.Reliable(run.Scoped) ?
            (run.Scoped!.P95<=3 ? "Gửi bốn điểm p95 ≤ 3 ms trên PC." : "Gửi bốn điểm p95 trên 3 ms. Xem hàng đợi.") :
            "Cần thêm mẫu chạy, ngắm, bắn và lia cùng lúc.";
        return $"{summary}\nTrần {cap} FPS · {passed}/3 mốc đạt nhịp video đề xuất. {tail} {input}";
    }
}
