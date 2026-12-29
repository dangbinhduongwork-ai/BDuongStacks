namespace BDuong;

// Only durations enter this bounded window. Sorting happens on publication, outside the writer lock.
public sealed class TimingWindow
{
    readonly double[] times = new double[256];
    readonly System.Threading.Lock gate = new();
    int next, count;
    long total;
    Latency? previous;
    bool changed;
    public void Reset()
    {
        lock (gate)
        {
            count = next = 0;
            total = 0;
            previous = null;
            changed = false;
        }
    }

    public void Observe(double milliseconds)
    {
        if (!double.IsFinite(milliseconds) || milliseconds < 0) return;
        lock (gate)
        {
            total++;
            times[next] = milliseconds;
            next = (next + 1) % times.Length;
            if (count < times.Length) count++;
            changed = true;
        }
    }

    // One consumer (session statistics), potentially multiple producers.
    public Latency? Snapshot() => Snapshot(out _);
    public Latency? Snapshot(out long observed)
    {
        Span<double> sample = stackalloc double[256];
        lock (gate)
        {
            observed = total;
            if (!changed) return previous;
            sample = sample[..count];
            times.AsSpan(0, count).CopyTo(sample);
            changed = false;
        }
        sample.Sort();
        return previous = Latency.FromSorted(sample);
    }
}
