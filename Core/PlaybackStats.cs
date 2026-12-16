namespace BDuong;

public record PcLoad(double Cpu, double? Gpu, int Samples)
{
    public static PcLoad? Mean(IEnumerable<PcLoad> source)
    {
        var rows = source.Where(r => r.Cpu is >= 0 and <= 100).ToArray();
        return rows.Length == 0 ? null : new(rows.Average(r => r.Cpu),
            rows.Where(r => r.Gpu is >= 0 and <= 100).Average(r => r.Gpu), rows.Length);
    }

    public string Summary() => $"CPU {Cpu:0.#}% · GPU {(Gpu is double gpu ? $"{gpu:0.#}%" : "—")}";
}

// The source is Android HWUI frame completions, never the video FPS counter.
public record FramePacing(int Intervals, double MedianMs, double P95Ms, double WorstMs, double? LowFps)
{
    public static FramePacing? From(IEnumerable<long> completed)
    {
        List<double> intervals = [];
        long previous = 0;
        foreach (long now in completed)
        {
            if (previous > 0 && now > previous) intervals.Add((now - previous) / 1_000_000d);
            previous = now;
        }
        if (intervals.Count < 2) return null;
        intervals.Sort();
        var latency = Latency.Measure(intervals)!;
        int n = intervals.Count;
        double? low = n < 100 ? null : 1000 / intervals.TakeLast((n + 99) / 100).Average();
        return new(n, latency.Median, latency.P95, intervals[^1], low);
    }
    public string Summary() => $"Nhịp hoàn tất HWUI · {Intervals} khoảng · trung vị {MedianMs:0.00} ms · p95 {P95Ms:0.00} ms · dài nhất {WorstMs:0.00} ms\n" +
        (LowFps is double f ? $"1% Low của HWUI · {f:0.#} FPS" : "1% Low của HWUI cần ít nhất 100 khoảng.");
}

public record PlaybackStats(int Count, double MeanFps, int? P10Fps, long Skipped, double? LossPercent, double? DeltaC)
{
    public static PlaybackStats? Calculate(IEnumerable<Sample> samples, double? first, double? last)
    {
        var rows = samples.ToArray();
        if (rows.Length == 0) return null;
        long skipped = rows.Sum(v => (long)v.Skipped);
        long rendered = rows.Sum(v => (long)v.Rendered);
        int? p10 = rows.Length < 10 ? null : rows.Select(v => v.Rendered).Order().ElementAt((rows.Length - 1) / 10);
        return new(rows.Length, (double)rendered / rows.Length, p10, skipped,
            rendered + skipped == 0 ? null : skipped * 100d / (rendered + skipped),
            first is > 0 && last is > 0 ? last - first : null);
    }
}
