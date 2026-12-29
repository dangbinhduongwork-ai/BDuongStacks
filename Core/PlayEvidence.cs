namespace BDuong;

// The caller keeps the two stores separate. Wireless summaries are
// descriptive only and never select a USB learning rate or vice versa.
public static class PlayEvidence
{
    public static bool Reliable(TailStats? s) => s is { Count:>=100, P95:>=0, P99:>=0 and <1000 }
        && s.P99>=s.P95 && s.Max>=s.P99 && double.IsFinite(s.Max);

    public static string Describe(bool wifi,bool enabled,Layout map,Phone phone,int display,Plan plan,
        PlayerMode mode,string texture,PlayRun[] history,DateTimeOffset now, PlayRun[]? wireless = null)
    {
        if(wifi && (!enabled || wireless == null))return "Wi-Fi · xem p95 và p99 bốn điểm trong F1 khi chơi. Tách riêng lịch sử USB.";
        if(!enabled)return "Lịch sử chơi đang tắt. Không đọc hay lưu số liệu chuột của phiên chơi.";
        int rate=map.Fps.ResolveHz(plan.Fps);
        var setup=MouseSetup.From(map);
        int days = wifi ? 7 : 30;
        string route = wifi ? "Wi-Fi" : "USB";
        var runs=(wifi ? wireless! : history).Where(r=>r.Matches(phone,display) && r.Device.CurrentHz==phone.CurrentHz && r.Video==plan && r.Mode==mode &&
            r.Texture==texture && r.Ended<=now && r.Ended>=now.AddDays(-days) &&
            MousePolicy.Valid(r.Mouse) && r.Mouse!.Setup==setup && Reliable(r.Scoped))
            .OrderByDescending(r=>r.Ended).DistinctBy(r=>r.SessionId).ToArray();
        var current=runs.Where(r=>r.Mouse!.Rate==rate).ToArray();
        if(current.Length==0)return $"Chưa có phiên {route} khớp trong {days} ngày và đủ 100 mẫu. Đo trong lúc chơi với hình gốc, giữ di chuyển, bắn và ngắm khi lia.";
        var last=current[0];
        string text=$"{route} đã chơi {last.Ended.LocalDateTime:dd/MM HH:mm} · hình gốc · {texture} · {plan.Codec.ToUpperInvariant()} · {plan.Mbps} Mbps · {rate} Hz · bốn điểm từ chuột tới ghi socket PC · {last.Scoped}.";
        var longRun=current.FirstOrDefault(r=>r.Seconds>=900 && r.Checkpoints is {Length:>0 and <=3});
        if(longRun!=null && longRun.Checkpoints!.LastOrDefault(c=>c is { Minute:15 or 30 or 60, Video.Count:>=30 } &&
            c.Minute*60<=longRun.Seconds) is { } point)
        {
            text+=$"\nPhiên {longRun.Ended.LocalDateTime:dd/MM HH:mm} · phút {point.Minute} · p10 {point.Video.P10Fps} FPS"+
                $" · bỏ {point.Video.LossPercent:0.##}%"+(point.BatteryC>0?$" · pin {point.BatteryC:0.#} °C":"")+
                (longRun.Stable?".":" · kiểm tra tụt nhịp hoặc nhiệt độ trước khi tăng tải.");
        }
        if(wifi) return text+$"\nCùng mạng · {current.Length} lượt trong 7 ngày · p10 {last.Stats.P10Fps} FPS · bỏ {last.Stats.LossPercent:0.##}%" +
            (last.EchoP95 is >=0 and <10000 ? $" · ADB p95 cao nhất {last.EchoP95:0.#} ms." : ".");
        if(current.Length<2)return text+"\nCần thêm một phiên cùng nhịp để so sánh.";
        var decision=MousePolicy.Decide(rate,setup,phone,display,plan,mode,texture,history,now,false);
        return text+(decision.Learned
            ? $"\nThử {decision.Rate} Hz trong FPS Competitive. Hai phiên mỗi nhịp cho thấy p95 chung giảm, p95/p99 bốn điểm và tỷ lệ bỏ không tăng, p10 video được giữ. Giữ nguyên X/Y."
            : "\nChưa đủ bằng chứng để đổi nhịp lia. Giữ nguyên X/Y.");
    }
}
