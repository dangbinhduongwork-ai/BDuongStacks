namespace BDuong;

public sealed record LateIntervals(int LongestRun, double MaxExcessMs)
{
    public static LateIntervals Measure(IEnumerable<double> intervals, double median)
    {
        int longest = 0, run = 0;
        double max = 0, extra = 0;
        foreach (var dt in intervals)
        {
            if (dt <= median * 1.5) { run = 0; extra = 0; continue; }
            longest = Math.Max(longest, ++run);
            extra += dt - median;
            max = Math.Max(max, extra);
        }
        return new(longest, max);
    }
    public string Summary() => LongestRun == 0 ? "" :
        $" · chuỗi trên 1,5× trung vị dài nhất {LongestRun} khoảng · chênh lệch tích lũy lớn nhất trong một chuỗi {MaxExcessMs:0.#} ms";
}

// Timestamps belong to the Windows capture stream, not application or GPU present events.
public record WindowCadence(Latency Interval, double MaxMs, int LongGaps, double Seconds)
{
    public LateIntervals? Slow { get; init; }
    public string Summary() => $"Nhịp lấy mẫu Windows (có thể lặp khung) · {Seconds:0.0} giây · {Interval} · dài nhất {MaxMs:0.00} ms · {LongGaps} khoảng trên 2× trung vị" + Slow?.Summary();
}

public sealed class WindowTicks
{
    readonly System.Threading.Lock gate = new();
    readonly List<double> intervals = new(2400);
    long first, previous;
    bool invalid;
    public void Observe(long ticks)
    {
        lock (gate)
        {
            if (ticks <= 0 || ticks == previous) return;
            if (ticks < previous || intervals.Count >= 8192) { invalid = true; return; }
            if (first == 0) first = ticks;
            if (previous != 0) intervals.Add((ticks - previous) / (double)TimeSpan.TicksPerMillisecond);
            previous = ticks;
        }
    }
    public WindowCadence? Finish()
    {
        lock (gate)
        {
            if (invalid || intervals.Count < 30 || previous - first < TimeSpan.TicksPerSecond) return null;
            var stats = Latency.Measure(intervals)!;
            return new(stats, intervals.Max(), intervals.Count(x => x > 2 * stats.Median),
                (previous - first) / (double)TimeSpan.TicksPerSecond)
            { Slow = LateIntervals.Measure(intervals, stats.Median) };
        }
    }
}
