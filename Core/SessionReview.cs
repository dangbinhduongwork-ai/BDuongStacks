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
        if (DisplayRate.Nominal(run.Device.AutoHz)<cap || DisplayRate.Nominal(run.MonitorHz)<cap)
            return summary+" · Cần kiểm tra tần số hai màn hình so với trần đã chọn.";
        if (run.Device.AutoHz<cap || run.MonitorHz<cap)
            return summary+$" · Auto xếp vào mức {cap} FPS. Một màn hình báo thấp hơn 1 Hz nên chưa xác nhận đủ trần khi chơi dài.";
        if (run.Device.CurrentHz is <24 or >360)
            summary += " · Chưa xác nhận tần số đang dùng. Chỉ đánh giá luồng video.";
        if (cap is not (60 or 90 or 120)) return summary;
        var windows=run.Checkpoints;
        if (run.Seconds<3600 || Math.Abs((double)run.Seconds-run.Stats.Count)>run.Seconds*.05 ||
            run.Stats.MeanFps>cap*1.1 || run.Stats.P10Fps>cap*1.1 ||
            run.Endurance==null || !run.CompleteWindows || windows is not {Length:3} ||
            windows[0]?.Minute!=15 || windows[1]?.Minute!=30 || windows[2]?.Minute!=60 ||
            windows.Any(p=>p.Video is not { Count:120, MeanFps:>0, P10Fps:>=0, LossPercent:>=0 and <=100 } ||
                p.Video.MeanFps>cap*1.1 || p.Video.P10Fps>cap*1.1))
            return summary+" · Chưa đủ ba mốc 15, 30 và 60 phút.";
        string Issues(PlaybackStats s)
        {
            List<string> causes=[];
            if (s.MeanFps<cap*115d/120) causes.Add("trung bình thấp");
            if (s.P10Fps<cap*112d/120) causes.Add("p10 thấp");
            if (s.LossPercent>=.5) causes.Add("bỏ khung ≥ 0,5%");
            return string.Join(", ",causes);
        }
        var missed=windows.Select(w=>(w.Minute, Reason:Issues(w.Video)))
            .Where(w=>w.Reason.Length>0).Select(w=>$"Phút {w.Minute} · {w.Reason}.").ToList();
        int passed=windows.Length-missed.Count;
        string total=Issues(run.Stats);
        string tail=total.Length==0 ? "Đủ nhịp trung bình, p10 và tỷ lệ bỏ của cả lượt." :
            $"Cả lượt · {total}.";
        if (missed.Count>0) tail=string.Join(" ",missed)+" "+tail;
        string input=PlayEvidence.Reliable(run.Scoped) ?
            (run.Scoped!.P95<=3 ? "Gửi bốn điểm p95 ≤ 3 ms trên PC." : "Gửi bốn điểm p95 trên 3 ms. Xem hàng đợi.") :
            "Cần thêm mẫu chạy, ngắm, bắn và lia cùng lúc.";
        return $"{summary}\nTrần {cap} FPS · {passed}/3 mốc đạt nhịp video đề xuất. {tail} {input}";
    }
}
