namespace BDuong;

// Compare the decoded result, not just fields that the writer attempted to
// emit. Only display known settings and validated keys, never CFG commands.
internal static class CfgDifferences
{
    static string Show(object? value) => value switch
    {
        null => "tự động", "" => "không gán", bool b => b ? "bật" : "tắt",
        double n => n.ToString("0.######"),
        AxisResponse r => $"{Show(r.Slow)} / {Show(r.Medium)} / {Show(r.Fast)}",
        VerticalGains v => $"{Show(v.Ads)} / {Show(v.Fire)} / {Show(v.Scoped)}",
        _ => value.ToString()!
    };

    internal static void Compare(Layout a, Layout b, List<string> notes)
    {
        void Diff(string label,object? old,object? current)
        {
            if (Equals(old,current) || old is double x && current is double y && Math.Abs(x-y)<1e-8) return;
            notes.Add($"{label} · {Show(old)} → {Show(current)}");
        }
        static string Percent(double n) => $"{n*100:0.###}%";
        var m=a.Aim; var n=b.Aim;
        Diff("Tăng tốc chuột",Percent(m.Boost),Percent(n.Boost));
        Diff("Camera",m.Camera,n.Camera);
        Diff("Tách tốc độ X/Y",m.SeparateSpeed,n.SeparateSpeed);
        Diff("Độ nhạy X",a.SensitivityX,b.SensitivityX);
        Diff("Độ nhạy Y",a.SensitivityY,b.SensitivityY);
        Diff("DPI chuột",m.MouseDpi,n.MouseDpi);
        Diff("DPI tham chiếu",m.ReferenceDpi,n.ReferenceDpi);
        Diff("Hệ số đường cong",m.Curve,n.Curve);
        Diff("Đường cong X",m.ResponseX,n.ResponseX);
        Diff("Đường cong Y",m.ResponseY,n.ResponseY);
        Diff("Giới hạn vùng lia",m.UseZone,n.UseZone);
        Diff("Biên trái",m.Left,n.Left); Diff("Biên phải",m.Right,n.Right);
        Diff("Biên trên",m.Top,n.Top); Diff("Biên dưới",m.Bottom,n.Bottom);
        Diff("Điểm lia X",m.StartX,n.StartX); Diff("Điểm lia Y",m.StartY,n.StartY);
        Diff("Tạm thả chuột",m.Suspend,n.Suspend);
        Diff("Tâm ngắm",m.Cross,n.Cross); Diff("Luôn hiện tâm",m.Always,n.Always);
        Diff("Tâm X",m.X,n.X); Diff("Tâm Y",m.Y,n.Y);
        Diff("Cỡ tâm",m.Size,n.Size); Diff("Màu tâm",m.Color,n.Color);
        Diff("Độ rõ tâm",Percent(m.Opacity),Percent(n.Opacity));
        Diff("Hiện phím",a.ShowKeys,b.ShowKeys);
        Diff("Độ rõ phím",Percent(a.Visibility),Percent(b.Visibility));
        Diff("Hiện hướng dẫn",a.Guidance,b.Guidance);
        Diff("Chuột trái bấm điểm đã gán",a.LeftWhileUnlocked,b.LeftWhileUnlocked);
        Diff("Phím đổi bộ",a.SwitchKey,b.SwitchKey);
        Diff("Phím chơi / hiện chuột",a.Shortcuts?.Toggle??"",b.Shortcuts?.Toggle??"");
        Diff("Phím tạm thả",a.Shortcuts?.Suspend??"",b.Shortcuts?.Suspend??"");
        Diff("Nhấn để chuyển ngắm",a.Shortcuts?.ToggleAds??false,b.Shortcuts?.ToggleAds??false);
        Diff("Cho phép F2/F3",a.GameFunctions,b.GameFunctions);
        for(int i=0;i<a.Layers.Length;i++) Diff($"Phím lớp {i+1}",a.Layers[i],b.Layers[i]);
        Diff("Vùng chết D-pad",Percent(a.Deadzone),Percent(b.Deadzone));
        Diff("Bán kính D-pad",Percent(a.Radius),Percent(b.Radius));
        var f=a.Fps; var g=b.Fps;
        Diff("Chế độ chuột",f.Feel,g.Feel); Diff("Nhịp lia (Hz, 0 là Auto)",f.LookHz,g.LookHz);
        Diff("Ghép chuột",f.PairedMouse,g.PairedMouse);
        Diff("Dành 4 điểm",f.ReserveCombat,g.ReserveCombat);
        Diff("Lia kiểu FPS",f.FireLock,g.FireLock);
        Diff("Một chuột",f.SingleMouse,g.SingleMouse);
        Diff("Lia gọn",f.CompactLook,g.CompactLook);
        Diff("Bù tỷ lệ màn hình",f.MatchAspect,g.MatchAspect);
        Diff("Luồng chuột riêng",f.Worker,g.Worker);
        Diff("Tự học nhịp",f.LearnRate,g.LearnRate);
        Diff("Tự chọn luồng",f.LearnWorker,g.LearnWorker);
        Diff("Làm mượt",f.Smooth,g.Smooth);
        Diff("Độ nhạy khi ngắm",f.RightScale,g.RightScale);
        Diff("Độ nhạy khi bắn",f.FireScale,g.FireScale);
        Diff("Độ nhạy ngắm và bắn",f.ScopedFireScale,g.ScopedFireScale);
        Diff("Hệ số Y ngắm / bắn / cả hai",f.Vertical,g.Vertical);
        Diff("Chuyển ngắm (ms)",f.AdsMs,g.AdsMs);
        Diff("Chuyển bắn (ms)",f.FireMs,g.FireMs);
        Diff("Độ nhạy lớp 1",f.Layer1,g.Layer1); Diff("Độ nhạy lớp 2",f.Layer2,g.Layer2);
        Diff("Phím đổi DPI",f.DpiKey,g.DpiKey); Diff("DPI phụ",f.AlternateDpi,g.AlternateDpi);
        Diff("Ưu tiên hướng nhấn sau",f.LastDirection,g.LastDirection);
        Diff("Khóa hướng",f.Snap,g.Snap);
        Diff("Phím đi bộ",f.WalkKey,g.WalkKey); Diff("Tỷ lệ đi bộ",f.WalkScale,g.WalkScale);
        Diff("Phím chạy",f.SprintKey,g.SprintKey); Diff("Tỷ lệ chạy",f.SprintScale,g.SprintScale);
        Diff("Chờ kích hoạt (ms)",f.ActivationMs,g.ActivationMs);
        Diff("Kéo ban đầu (ms)",f.StartSwipeMs,g.StartSwipeMs);
        Diff("Đổi hướng (ms)",f.SteeringMs,g.SteeringMs);
        if (a.PreviousMouse!=null) notes.Add("Chỉ JSON giữ cấu hình chuột trước khi hiệu chỉnh.");
    }
}
