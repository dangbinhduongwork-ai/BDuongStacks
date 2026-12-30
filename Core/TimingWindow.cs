namespace BDuong;

// Monotonic age is only used for recovery. Session statistics retain the
// original 256-sample window, including activity before an idle period.
public sealed class TimingWindow
{
    readonly double[] times = new double[256];
    readonly long[] at = new long[256];
    readonly Func<long> clock;
    public TimingWindow() : this(() => Environment.TickCount64) { }
    internal TimingWindow(Func<long> clock) => this.clock=clock;
    readonly System.Threading.Lock gate = new();
    int next, count;
    long total;
    long recentTotal;
    Latency? previous;
    bool changed;
    public void Reset()
    {
        lock (gate)
        {
            count = next = 0;
            total = recentTotal = 0;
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
            at[next] = clock();
            next = (next + 1) % times.Length;
            if (count < times.Length) count++;
            changed = true;
        }
    }

    public Latency? Recent(out double? ageSeconds) => Recent(out ageSeconds,out _);
    public Latency? Recent(out double? ageSeconds,out bool advanced)
    {
        Span<double> sample = stackalloc double[256];
        int fresh=0;
        lock (gate)
        {
            long now=clock();
            advanced=total!=recentTotal;
            recentTotal=total;
            ageSeconds = count==0 ? null : (now-at[(next+255)%256])/1000d;
            for (int i=0;i<count;i++)
                if (now-at[i] is >=0 and <=30000) sample[fresh++]=times[i];
        }
        if (fresh==0) return null;
        sample=sample[..fresh];
        sample.Sort();
        return Latency.FromSorted(sample);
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
