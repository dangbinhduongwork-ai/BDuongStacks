using System.Globalization;

namespace BDuong;

// Manual frame counts from constant-cadence external footage only. No camera,
// video, per-device settings or input hook is involved.
public sealed record CameraDelay(int Rate, Latency Time)
{
    public double FrameMs => 1000d/Rate;

    public static CameraDelay? FromFrames(string rate, string pairs) => FromFrames(rate,pairs,out _);

    public static CameraDelay? FromFrames(string rate, string pairs, out bool duplicate)
    {
        duplicate=false;
        if (rate is not { Length: >=1 and <=5 } || pairs is not { Length: >=1 and <=4096 } ||
            !int.TryParse(rate.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out int hz) ||
            hz is <30 or >2000) return null;
        List<double> delays=[];
        HashSet<int> presses=[];
        HashSet<int> responses=[];
        foreach (string clip in pairs.Split('|'))
        {
            presses.Clear();
            responses.Clear();
            string[] rows=clip.Split([' ', '\n', '\r', '\t', ',', ';'],StringSplitOptions.RemoveEmptyEntries);
            if(rows.Length<1 || delays.Count+rows.Length>200) return null;
            foreach(string row in rows)
            {
                var fields=row.Split('-');
                if(fields.Length!=2 ||
                    !int.TryParse(fields[0],NumberStyles.None,CultureInfo.InvariantCulture,out int press) ||
                    !int.TryParse(fields[1],NumberStyles.None,CultureInfo.InvariantCulture,out int response) ||
                    response<press || response-press>hz*10) return null;
                if (!presses.Add(press) || !responses.Add(response)) { duplicate=true; return null; }
                delays.Add((response-press)*1000d/hz);
            }
        }
        return new(hz,Latency.Measure(delays)!);
    }

    public string Summary(bool includeResolution=true)
    {
        string median=Time.Count==1 ? $"≈ {Time.Median:0.##} ms" : $"p50 ≈ {Time.Median:0.##} ms";
        string tail=Time.Count>=30 ? $" · p95 ≈ {Time.P95:0.##} ms" : " · cần 30 mẫu để xem p95";
        if (Time.P99 is double p99) tail+=$" · p99 ≈ {p99:0.##} ms";
        string resolution=includeResolution ? $"\nMột khung quay ≈ {FrameMs:0.##} ms. Sai số còn phụ thuộc góc quay và cách chọn mốc." : "";
        return $"{Time.Count} mẫu · {median}{tail}{resolution}";
    }

    // Independent clips. Do not pair individual presses or add transport
    // timings to a measurement that already includes the displayed frame.
    public static string Compare(CameraDelay? a, CameraDelay? b, bool sameConditions)
    {
        if (a==null || b==null) return "Cần hai lượt hợp lệ. Kiểm tra FPS quay và các cặp khung của A và B.";
        if (a.Rate!=b.Rate) return "FPS quay khác nhau. Dùng cùng tốc độ quay gốc cố định cho cả hai lượt.";
        if (a.Time.Count<30 || b.Time.Count<30)
            return $"Cần ít nhất 30 lần bấm mỗi bên để so sánh · A {a.Time.Count} · B {b.Time.Count}.";
        if (!sameConditions) return "Xác nhận cùng cảnh, thao tác và thiết lập trước khi so sánh.";
        double middle=b.Time.Median-a.Time.Median, tail=b.Time.P95-a.Time.P95;
        double band=2*a.FrameMs;
        // Each clip can quantize the two endpoints by up to one frame in total.
        // This is a resolution guard, not statistical significance.
        bool small=Math.Abs(middle)<band-1e-9;
        string result=small ? "Chênh lệch p50 dưới hai khung quay. Hãy đo lại trước khi kết luận." :
            $"Trong hai lượt này, p50 của {(middle>0?"BDuongStacks":"BlueStacks")} thấp hơn {Math.Abs(middle):0.##} ms.";
        if (!small && Math.Sign(middle)!=Math.Sign(tail) && Math.Abs(tail)>=band-1e-9)
            result+=" p95 nghiêng về phía còn lại.";
        static string Delta(double value)=>value.ToString("+0.##;-0.##;0",CultureInfo.CurrentCulture);
        string p99=a.Time.Count>=100 && b.Time.Count>=100 && a.Time.P99 is double x && b.Time.P99 is double y
            ? $" · p99 {Delta(y-x)} ms" : " · cần 100 mẫu mỗi bên cho p99";
        return $"{result}\nB trừ A · p50 {Delta(middle)} ms · p95 {Delta(tail)} ms{p99}";
    }
}
