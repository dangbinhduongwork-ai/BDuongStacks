namespace BDuong;

// Timestamps belong to the Windows capture stream, not application or GPU present events.
public record WindowCadence(Latency Interval, double MaxMs, int LongGaps, double Seconds)
{
    public string Summary() => $"Nhịp lấy mẫu Windows (có thể lặp khung) · {Seconds:0.0} giây · {Interval} · dài nhất {MaxMs:0.00} ms · {LongGaps} khoảng trên 2× trung vị.";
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
                (previous - first) / (double)TimeSpan.TicksPerSecond);
        }
    }
}
