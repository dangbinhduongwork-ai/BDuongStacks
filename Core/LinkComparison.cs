namespace BDuong;

// Only used in memory to compare user-selected snapshots. The three grade
// words preserve all six controls without hashing or string formatting.
public readonly record struct FilterState(string? Adapter, string? Decoder, int Status, int Viewport,
    int Strength, bool Lite, bool Clean, bool NativeSize, long Grade1, long Grade2, long Grade3, int Split)
{
    public bool Ready => Split == 0 && (Strength == 0 ? Status == 3 : Status is 1 or 2);
    // Renderer status 1 = native, 2 = scaled, 3 = bypass. The requested
    // size switch alone does not mean the renderer changed the image.
    public FilterState Effective() => Status==3
        ? new(Adapter,Decoder,3,Viewport,0,false,false,false,0,0,0,Split)
        : this with { NativeSize=Status==1 };
}

// One user-selected snapshot per link. Match is an in-memory device + app key.
// No raw identifiers, input events or game content are part of the summary.
public sealed record LinkComparison(string Match, bool Wireless, Plan Plan, string Size, PlayerMode Mode,
    string Decoder, string Renderer, int DisplayHz, PlaybackStats Stats, double Temp,
    Latency? Echo, MouseSetup? Setup, TailStats? Scoped, PcLoad? Host, int Rate = 0)
{
    public int AndroidHz { get; init; }
    public nint Monitor { get; init; }
    public FilterState? Filter { get; init; }
    public DateTimeOffset Captured { get; init; }
    public string? InputNote { get; init; }

    // One boundary before the first sample and one for each report. These
    // are receipt times, not Android presentation timestamps.
    public static bool TimedWindow(ReadOnlySpan<long> boundaries)
    {
        if (boundaries.Length!=61 || boundaries[0]<=0) return false;
        for (int i=1;i<boundaries.Length;i++)
            if (System.Diagnostics.Stopwatch.GetElapsedTime(boundaries[i-1],boundaries[i]).TotalSeconds is <.5 or >1.5)
                return false;
        return System.Diagnostics.Stopwatch.GetElapsedTime(boundaries[0],boundaries[^1]).TotalSeconds is >=57 and <=63;
    }

    public static PlaybackStats? Video(IReadOnlyList<Sample> frames, double start, double end, ReadOnlySpan<long> boundaries)
    {
        if (!TimedWindow(boundaries) || frames.Count != 60 || frames.Any(s => s.Rendered < 0 || s.Skipped < 0) ||
            frames.Count(s => s.Rendered >= 20) < 48) return null;
        return PlaybackStats.Calculate(frames, start, end);
    }

    public static Latency? Fresh(Latency? probe, double? age) =>
        probe is { ValidProbe: true } && age is >= 0 and <= 45 ? probe : null;

    public string Summary()
    {
        string rtt = Echo == null ? "" : $" · ADB p95 {Echo.P95:0.##} ms";
        string aim = Scoped is { Count: >= 30 } ? $" · lia 4 ngón đến ghi PC {Scoped}" : "";
        if (InputNote!=null) aim+=" · "+InputNote;
        string gpu = Filter is { Strength:>0 } f ? $" · {(f.Lite ? "Lite" : "Sharp")} {f.Strength}" : " · gốc";
        string hz = AndroidHz > 0 ? $"Android {AndroidHz} Hz" : "Chưa rõ Hz Android";
        return $"{(Wireless ? "Wi-Fi" : "USB")} · {Size} · {Plan.Codec} · {Plan.Mbps} Mbps · trần {Plan.Fps} FPS · {hz}\n" +
            $"TB {Stats.MeanFps:0.#} FPS · p10 {Stats.P10Fps} · bỏ {Stats.LossPercent:0.##}%" +
            gpu + (Temp > 0 ? $" · pin {Temp:0.#} °C" : "") + rtt + aim + (Host == null ? "" : " · " + Host.Summary());
    }

    public static string Compare(LinkComparison a, LinkComparison b)
    {
        bool gpu = a.Wireless == b.Wireless;
        if (gpu && (!a.Mode.Sharp || a.Filter is not { Ready:true } first || b.Filter is not { Ready:true } second ||
            first.Effective() == second.Effective() || first.Adapter == null ||
            first.Adapter != second.Adapter || first.Decoder != second.Decoder || first.Viewport != second.Viewport))
            return "Hai lượt cùng đường truyền cần hai mức lọc khác nhau trên cùng GPU và cùng kích thước cửa sổ.";
        if (a.Match.Length == 0 || a.Match != b.Match) return "Cần cùng điện thoại và game.";
        if (a.AndroidHz is <24 or >360 || a.AndroidHz != b.AndroidHz)
            return "Cần hai lượt có cùng tần số Android đã xác nhận.";
        if (a.Captured == default || b.Captured == default || (a.Captured-b.Captured).Duration()>TimeSpan.FromMinutes(20))
            return "Hãy lấy lại hai lượt cách nhau tối đa 20 phút.";
        if (a.Monitor != b.Monitor || !gpu && a.Filter?.Effective() != b.Filter?.Effective() ||
            a.Mode.Sharp && a.Filter is not { Ready:true })
            return "Khác màn hình, GPU hoặc mức lọc. Tắt chia đôi và giữ cùng thiết lập khi đo.";
        if (a.Plan != b.Plan || a.Size != b.Size || a.Mode != b.Mode || a.Decoder != b.Decoder ||
            a.Renderer != b.Renderer || a.DisplayHz != b.DisplayHz)
            return "Khác cấu hình chiếu. Đặt cùng trần FPS, kích thước, bitrate, codec, âm thanh, bộ đệm, bộ giải mã và màn hình rồi đo lại.";
        if (a.Temp >= 43 || b.Temp >= 43 || a.Temp > 0 && b.Temp > 0 && Math.Abs(a.Temp - b.Temp) > 3)
            return "Nhiệt độ pin cao hoặc chênh quá 3 °C. Hãy để máy nguội và đo lại.";
        string echo = a.Echo != null && b.Echo != null ? $" · ADB p95 {b.Echo.P95 - a.Echo.P95:+0.00;-0.00;0} ms" : "";
        string aim = a.Setup != null && a.Setup == b.Setup && a.Rate > 0 && a.Rate == b.Rate &&
            a.Scoped is { Count: >= 30 } x && b.Scoped is { Count: >= 30 } y
            ? $" · lia 4 ngón đến ghi PC p95 {y.P95 - x.P95:+0.00;-0.00;0} ms" +
              (x.P99 is double p && y.P99 is double q && x.Count>=100 && y.Count>=100
                  ? $" · p99 {q-p:+0.00;-0.00;0} ms" : "") : "";
        return (gpu ? "Bộ lọc GPU · " : "") + $"B trừ A · TB {b.Stats.MeanFps - a.Stats.MeanFps:+0.0;-0.0;0} FPS · p10 {b.Stats.P10Fps - a.Stats.P10Fps:+0;-0;0}" +
            $" · bỏ {b.Stats.LossPercent - a.Stats.LossPercent:+0.00;-0.00;0} điểm %" + echo + aim +
            (a.Temp <= 0 || b.Temp <= 0 ? " · thiếu nhiệt độ pin" : "");
    }
}
