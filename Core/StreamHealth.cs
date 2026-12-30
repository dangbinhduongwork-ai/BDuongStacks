namespace BDuong;

// Short-term stability from scrcpy per-second samples. Never derive a frame
// percentile or 1% Low from these aggregates.
public sealed record StreamHealth(int Samples, int P10, int Worst, int LongestBurst, double Loss, int BusySamples)
{
    // Veto an optional upgrade only. No downgrade based on static scenes,
    // missing probes or CPU load alone.
    public bool RoomToRaise(int cap, Latency? queue, Latency? writer) =>
        cap is >=30 and <=240 && Samples>=30 && P10>=.9*cap && LongestBurst<2 && Loss is >=0 and <1 &&
        BusySamples==0 && (queue is not {Count:>=30} || queue.P95<500d/cap) &&
        (writer is not {Count:>=30} || writer.P95<250d/cap);
    public string? RecoveryHint { get; init; }
    public string Summary() => $"{Samples} mẫu scrcpy gần nhất · p10 {P10} FPS · thấp nhất {Worst} · bỏ {Loss:0.##}%" +
        $" · chuỗi bỏ ≥5% dài nhất {LongestBurst} mẫu" +
        (BusySamples > 0 ? $" · tải PC cao trùng {BusySamples} mẫu sụt" : "") +
        (RecoveryHint == null ? "" : $" · {RecoveryHint}");
    public string Csv() => FormattableString.Invariant($"{Samples},{P10},{Worst},{LongestBurst},{Loss:F3},{BusySamples}");
}

public sealed class StreamWindow
{
    readonly (int Rendered, int Skipped, bool Busy)[] data = new (int, int, bool)[30];
    int count, head;
    double last;
    public void Reset() { count = head = 0; }
    public StreamHealth? Add(double seconds, Sample sample, PcLoad? pc)
    {
        if (seconds <= last || seconds - last > 5) Reset();
        last = seconds;
        data[head] = (sample.Rendered, sample.Skipped, pc is { Cpu: >= 80 } or { Gpu: >= 90 });
        head = (head + 1) % data.Length;
        count = Math.Min(data.Length, count + 1);
        if (count < 10) return null;
        Span<int> frames = stackalloc int[count];
        long total = 0, lost = 0;
        int run = 0, peak = 0, busy = 0;
        for (int i = 0; i < count; i++)
        {
            var sampleAt = data[(head - count + i + data.Length) % data.Length];
            frames[i] = sampleAt.Rendered;
            long volume = (long)sampleAt.Rendered + sampleAt.Skipped;
            total += volume; lost += sampleAt.Skipped;
            if (volume >= 20 && 20L * sampleAt.Skipped >= volume)
            {
                peak = Math.Max(peak, ++run);
                if (sampleAt.Busy) busy++;
            }
            else run = 0;
        }
        frames.Sort();
        return new(count, frames[(count - 1) / 10], frames[0], peak, total > 0 ? 100d * lost / total : 0, busy);
    }
}
