namespace BDuong;

// Combine the short A/B/A test with two independent matches on the same
// phone, game and transport. A slow network alone says nothing about GPU cost.
public readonly record struct LongPlayAdvice(bool KeepOriginal, string Message)
{
    public static LongPlayAdvice Evaluate(bool wifi, bool enabled, Layout layout, Phone phone, int display,
        Plan plan, PlayerMode mode, string texture, PlayRun[] usb, PlayRun[]? wireless, DateTimeOffset now)
    {
        if (!enabled || wifi && wireless==null || display<=0 || phone.Hz<=0)
            return new(false,"");
        var setup=MouseSetup.From(layout);
        var rate=layout.Fps.ResolveHz(plan.Fps);
        var cutoff=now.AddDays(wifi ? -7 : -30);
        var runs=(wifi ? wireless! : usb)
            .Where(r=>r is not null && r.Gpu==null && r.Matches(phone,display) && r.Ended>=cutoff && r.Ended<=now &&
                r.Video==plan && r.Mode==mode && r.Texture==texture && r.Seconds>=900 &&
                MousePolicy.Valid(r.Mouse) && r.Mouse!.Setup==setup && r.Mouse.Rate==rate &&
                PlayEvidence.Reliable(r.Scoped) && r.CompleteWindows && r.Checkpoints is {Length:>0 and <=3})
            .OrderByDescending(r=>r.Ended).DistinctBy(r=>r.SessionId).Take(2).ToArray();
        if (runs.Length<2) return new(false,"");
        var points=runs.Select(r=>r.Checkpoints!.LastOrDefault(p=>p is { Minute:15 or 30 or 60 } &&
            p.Minute*60<=r.Seconds)).ToArray();
        if (points.Any(p=>p?.Video is not { Count:>=100, MeanFps:>0, P10Fps:>=0, LossPercent:>=0 and <=100 } ||
            p.Video.MeanFps>plan.Fps*1.1 || p.Video.P10Fps>plan.Fps*1.1)) return new(false,"");

        string source=wifi ? "Wi-Fi cùng mạng" : "USB";
        string title=$"{source} · hai phiên từ 15 phút · p10 cuối {points[0]!.Video.P10Fps} và {points[1]!.Video.P10Fps} FPS.";
        bool stressed=points.All(p=>
            (p!.Video.P10Fps<plan.Fps*.9 || p.Video.LossPercent>=1) &&
            (p.BatteryC is >=42 and <65 || p.Load is {Samples:>=30, Gpu:>=90 and <=100}));
        if (stressed) return new(true,title+" Hai lượt đều hụt nhịp khi pin nóng hoặc GPU bận. Ưu tiên Gốc.");
        if (runs.All(r=>r.Scoped!.P95>1000d/rate))
            return new(false,title+" Gửi bốn điểm thường quá một nhịp. Kiểm tra hàng đợi và thử so nhịp chuột.");
        return new(false,title+" Giữ đề xuất từ lượt đo hiện tại.");
    }
}
