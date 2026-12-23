namespace BDuong;

// Proposed settings are used only on a temporary, read-only player until
// the user accepts the exact combination shown in the game report.
public static class PlayOptimization
{
    public static Options? Trial(Device d, Options o)
    {
        if(!d.Online || !o.UseOverlay || o.Record || o.Suggestion!=null)return null;
        var trial=o with { SuperSharp=true,ProtectSharp=true };
        if(!o.FpsGame || o.Preset!=VideoPreset.Auto || o.Size!=0 || o.Mbps!=0 ||
           o.VideoBuffer!=0 || o.Codec is not ("h264" or "h265")) return trial;
        if(d.Wireless && o.WifiMode==WifiMode.Standard && o.Fps is 0 or 120)
            return trial with { WifiMode=WifiMode.Competitive };
        if(!d.Wireless && d.UsbCandidate && o.Fps is 0 or 90 or 120)return trial with { UsbFast=true };
        return trial;
    }

    // Undo only the fields changed by the proposal. Reject conflicting edits
    // instead of restoring an entire old profile over the player's later work.
    public static Options? Restore(Options before,Options applied,Options current)
    {
        if((before.SuperSharp!=applied.SuperSharp && current.SuperSharp!=applied.SuperSharp) ||
           (before.ProtectSharp!=applied.ProtectSharp && current.ProtectSharp!=applied.ProtectSharp) ||
           (before.UsbFast!=applied.UsbFast && current.UsbFast!=applied.UsbFast) ||
           (before.WifiMode!=applied.WifiMode && current.WifiMode!=applied.WifiMode))return null;
        return current with {
            SuperSharp=before.SuperSharp!=applied.SuperSharp?before.SuperSharp:current.SuperSharp,
            ProtectSharp=before.ProtectSharp!=applied.ProtectSharp?before.ProtectSharp:current.ProtectSharp,
            UsbFast=before.UsbFast!=applied.UsbFast?before.UsbFast:current.UsbFast,
            WifiMode=before.WifiMode!=applied.WifiMode?before.WifiMode:current.WifiMode
        };
    }

    public static string Changes(Options before,Options after)
    {
        List<string> changes=[];
        if(!before.SuperSharp && after.SuperSharp)changes.Add("bật Super Sharp");
        if(!before.ProtectSharp && after.ProtectSharp)changes.Add("bật bảo vệ FPS");
        if(!before.UsbFast && after.UsbFast)changes.Add("bật USB nhanh");
        if(before.WifiMode!=after.WifiMode)changes.Add("Wi-Fi Thi đấu (1280 px, đệm 0 ms, có thể giảm chi tiết)");
        return changes.Count==0?"Giữ thiết lập chung.":"Khi áp dụng, thay đổi chung trên điện thoại này sẽ gồm "+string.Join(", ",changes)+".";
    }

    public static string MouseReport(Layout map,Phone phone,Plan plan,int display,string texture,
        PlayRun[] usbHistory,DateTimeOffset now,PlayerMode? expectedMode=null)
    {
        int rate=map.Fps.ResolveHz(plan.Fps);
        double aspect=phone.Width>0 && phone.Height>0 ?
            (double)Math.Max(phone.Width,phone.Height)/Math.Min(phone.Width,phone.Height):16d/9;
        var preset=MousePreset.From(map);
        double x=map.SensitivityX*map.Fps.HorizontalFactor(aspect);
        string xy=$"DPI đã nhập {map.Aim.MouseDpi} · X/Y {x:0.###}/{map.SensitivityY:0.###}"+
            $" · khi giữ cả hai {x*CombatCalibration.Gain(preset,AimState.ScopedFire,false):0.###}/{map.SensitivityY*CombatCalibration.Gain(preset,AimState.ScopedFire,true):0.###}.";
        try
        {
            ShooterProfile.Verify(map,aspect);
            var flick=AimTrial.Run(map,aspect,AimPattern.Flick,1000,plan.Fps);
            var micro=AimTrial.Run(map,aspect,AimPattern.Micro,1000,plan.Fps);
            xy+=$"\nMô phỏng chuột 1000 Hz · vẩy và rê chậm ở {rate} Hz · {flick.Resets+micro.Resets} lần đặt lại điểm lia.";
            var turns=AimTrial.Run(map,aspect,AimPattern.Zigzag,1000,plan.Fps);
            var (px,py)=turns.PixelTravel;
            xy+=$" Đảo chéo với {turns.Fingers} điểm chạm · lệch cuối X {px} / Y {py} px trên lưới cao 1080 px.";
            if(turns.Fingers==4 && plan.Fps>=90)
            {
                string At(int hz)
                {
                    var test=AimTrial.Run(map,aspect,AimPattern.Zigzag,1000,plan.Fps,hz,12.7,true);
                    var (dx,dy)=test.PixelTravel;
                    return $"{hz} Hz · X {dx} / Y {dy} px · {test.Resets} lần đặt lại · {test.Clipped} lần chạm giới hạn";
                }
                xy+=$"\nMô phỏng ở mức 12,7 mm khi đã ngắm và bắn ổn định · {At(120)}\n{At(240)}. Đo khi chơi trước khi đổi nhịp.";
            }
            if(flick.Clipped+micro.Clipped+turns.Clipped>0)xy+=" Nên mở rộng vùng lia.";
            else if(Math.Abs(px)>1 || Math.Abs(py)>1)xy+=" Xem lại đường lia trong FPS Competitive.";
        }
        catch(System.IO.InvalidDataException){return xy+" Mở FPS Competitive để kiểm tra bốn điểm chạm.";}
        if(usbHistory.Length==0)return xy+"\nChưa có số đo chuột thật khớp. Dùng F1 khi chơi để xem nhịp thực.";
        var setup=MouseSetup.From(map);
        var previous=usbHistory.Where(r=>r.Matches(phone,display) && r.Texture==texture &&
            r.Video==plan && (expectedMode==null || r.Mode==expectedMode) &&
            r.Ended<=now && r.Ended>=now.AddDays(-30) && MousePolicy.Valid(r.Mouse) && r.Mouse!.Setup==setup && r.Mouse.Rate==rate)
            .OrderByDescending(r=>r.Ended).FirstOrDefault();
        if(previous?.Mouse is not { RawToWrite: { } time } m)return xy+"\nChưa có mẫu USB khớp bộ phím và video trong 30 ngày.";
        return xy+$"\nUSB đã chơi · {m.PacketHz} gói/s · chuột tới ghi socket PC p95 {time.P95:0.##} ms. "+
            (m.ClippedSweeps>0?"Kiểm tra biên vùng lia.":time.P95>1000d/rate?"Kiểm tra nhịp và hàng đợi.":"Giữ nhịp đang dùng.");
    }

    public static bool UnsteadyTail(RenderReport? a,RenderReport? b,RenderReport? c,int cap)=>
        cap>=60 && a is {Count:>=100,P99:>0} first && b is {Count:>=100} middle && c is {Count:>=100,P99:>0} last &&
        middle.P99>Math.Max(first.P99,last.P99)+500000d/cap && middle.P99>2000000d/cap;

    public static string Snapshot(VideoReading reading,RenderReport? timing,int? us,Options settings,
        int rate,string transport)
    {
        if(!reading.Usable || timing is not {Count:>=100} frame || us is not >0)
            return "Chưa đủ mẫu để tổng hợp lượt có lọc.";
        var v=reading.Video;
        double loss=100d*v.Skipped/(v.MeanFps!.Value*v.Samples+v.Skipped);
        double cost=us.Value/1000d;
        return $"{transport} · {v.Texture} · {v.Codec.ToUpperInvariant()} · {v.Environment!.RequestedMbps} Mbps · đệm {reading.Trial.Buffer} ms"+
            $"\n{v.MeanFps:0.#}/{v.Cap} FPS · p10 {v.P10Fps} · bỏ {loss:0.00}% · p99 dựng {frame.P99/1000d:0.##} ms"+
            $"\nRTT p95 {v.Transport!.P95:0.##} ms · GPU p95 {cost:0.000} ms ({cost*v.Cap/10:0.#}% thời gian khung)"+
            $"\n{(settings.SharpLite?"Lite":"NIS")} {settings.SharpLevel}% · nhịp lia đặt {rate} Hz · chưa đo độ trễ đầu cuối.";
    }

    // A small change can cross the 120 FPS target without tripping the
    // general two-FPS loss rule. Require BOTH original passes to clear it.
    public static bool Meets120(VideoReading reading, RenderReport? timing, int monitor, int phoneHz)
    {
        if (monitor < 120 || phoneHz < 120 || !reading.Usable ||
            timing is not { Count: >=100, P99: >0 and <=16667 }) return false;
        var v = reading.Video;
        return v.Cap == 120 && v.MeanFps >= 115 && v.P10Fps >= 110 &&
            100d*v.Skipped < v.Skipped + v.Samples*v.MeanFps;
    }

    public static bool PreferOriginal(IReadOnlyList<VideoReading> rows, IReadOnlyList<RenderReport?> timing,
        int monitor, int phoneHz)
    {
        if (rows.Count != 3 || timing.Count != 3 || timing[1] is not { Count: >=100, P99: >0 } ||
            !VideoReading.Comparable(rows[0],rows[1],rows[2])) return false;
        return Meets120(rows[0],timing[0],monitor,phoneHz) &&
            Meets120(rows[2],timing[2],monitor,phoneHz) &&
            !Meets120(rows[1],timing[1],monitor,phoneHz);
    }

    public static string Assess(VideoReading reading, RenderReport? timing,int? us,int monitor,int phoneHz)
    {
        if(!reading.Usable || timing is not { Count:>=100, P99:>0 } report)
            return "Chưa đủ dữ liệu chuyển động và nhịp dựng để đánh giá.";
        var v=reading.Video;
        double loss=100d*v.Skipped/(v.Skipped+v.Samples*v.MeanFps!.Value);
        string verdict= v.Cap!=120 ? $"Đang thử trần {v.Cap} FPS." :
            monitor is >0 and <120 || phoneHz is >0 and <120 ? "Có màn hình đang báo dưới 120 Hz." :
            monitor<=0 || phoneHz<=0 ? "Chưa biết đủ tần số hai màn hình để xác nhận 120 Hz." :
            Meets120(reading,timing,monitor,phoneHz) ?
                "Đạt ngưỡng cơ bản ở trần 120 FPS." : "Chưa đạt ngưỡng cơ bản ở trần 120 FPS.";
        string advice=v.Pc is { Cpu:>=80 } or { Gpu:>=90 } ? "Tải PC cao. Thử Lite và đóng ứng dụng nặng." :
            us is >0 && us.Value*v.Cap>=96000 ? "Thử Lite hoặc làm nét ở cỡ nguồn." :
            loss>=1 && WifiGuide.Level(v.Transport)>=2 ? "Đối chiếu cùng cảnh qua USB để tách ảnh hưởng mạng." :
            report.P99>2000000d/v.Cap ? "Nhịp khung chưa đều. Thử hạ cạnh dài." :
            "Đối chiếu thêm khi chơi lâu và khi máy nóng.";
        return $"{verdict} Bỏ {loss:0.00}% · nhịp dựng p99 {report.P99/1000d:0.##} ms. {advice}";
    }
}
