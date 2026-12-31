namespace BDuong;

// Monotonic age bounds recovery and Wi-Fi pressure. Session statistics retain the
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
    long total, retired;
    long recentTotal;
    Latency? previous;
    bool changed;
    public void Reset()
    {
        lock (gate)
        {
            count = next = 0;
            retired+=total;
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
    public Latency? Recent(out double? ageSeconds,out bool advanced) =>
        Recent(out ageSeconds,out advanced,out _,false);

    // Only the video report consumer advances the cursor. Keep the 30 s
    // recovery window, but never count the same write in two Wi-Fi intervals.
    public Latency? Recent(out double? ageSeconds,out bool advanced,out Latency? interval,bool capture=true)
    {
        Span<double> sample = stackalloc double[256];
        int fresh=0, added=0;
        lock (gate)
        {
            long now=clock();
            advanced=total!=recentTotal;
            int incoming=(int)Math.Min(total-recentTotal,count);
            recentTotal=total;
            ageSeconds = count==0 ? null : (now-at[(next+255)%256])/1000d;
            for (int offset=0;offset<count;offset++)
            {
                int i=(next+255-offset)%256;
                if (now-at[i] is <0 or >30000) continue;
                sample[fresh++]=times[i];
                if (offset<incoming) added++;
            }
        }
        interval=null;
        if (fresh==0) return null;
        if (capture && added>=30 && added<fresh)
        {
            sample[..added].Sort();
            interval=Latency.FromSorted(sample[..added]);
        }
        sample=sample[..fresh];
        sample.Sort();
        var recent=Latency.FromSorted(sample);
        if (capture && added==fresh && added>=30) interval=recent;
        return recent;
    }

    // Independent reader for a history segment. A reset can retire samples
    // but must never rewind a cursor or advance the Wi-Fi consumer.
    public long Mark() { lock(gate) return retired+total; }
    public Latency? Since(long mark,int minimum=100)
    {
        Span<double> fresh=stackalloc double[256];
        lock (gate)
        {
            if (mark<0 || mark>retired+total) return null;
            int length=(int)Math.Min(count,retired+total-mark);
            if (length<Math.Max(1,minimum)) return null;
            fresh=fresh[..length];
            int start=(next+times.Length-length)%times.Length;
            int first=Math.Min(length,times.Length-start);
            times.AsSpan(start,first).CopyTo(fresh);
            times.AsSpan(0,length-first).CopyTo(fresh[first..]);
        }
        fresh.Sort();
        return Latency.FromSorted(fresh);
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
