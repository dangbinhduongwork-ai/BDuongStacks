namespace BDuong;

public sealed record WifiMemory(string Key, DateTimeOffset At, int Level, int Fps, int Size, int Mbps);

// Only take non-overlapping intervals from TimingWindow. Leave the rolling
// 30 s percentiles to recovery. This path sends no network traffic.
public sealed class WifiWatch
{
    Latency? previous, previousQueue;
    double at;
    int streak;
    public bool Add(Latency? write, Latency? queue, Sample? sample, PcLoad? load, double now)
    {
        bool fresh = write is { Count:>=30, P95:>2 } && !ReferenceEquals(write,previous) ||
            queue is { Count:>=30, P95:>1 } && !ReferenceEquals(queue,previousQueue);
        previous = write;
        previousQueue = queue;
        if (now - at is < .5 or > 2.5) streak = 0;
        at = now;
        if (!fresh || sample == null || load is { Cpu: >= 80 } or { Gpu: >= 90 } ||
            sample.Rendered + sample.Skipped < 20 || sample.Skipped * 20L < sample.Rendered + sample.Skipped)
        {
            streak = 0;
            return false;
        }
        return ++streak >= 3;
    }
}

public static class WifiGuide
{
    // Echo is a round trip, not a bandwidth test. Require video evidence
    // before trying the highest throughput tier.
    public static int? Level(Latency? probe)
    {
        if (probe is not { ValidProbe: true }) return null;
        double delta = probe.P95 - probe.Median;
        return (probe.P95, delta) switch
        {
            (<= 6, <= 2) => 0,
            (<= 15, <= 5) => 1,
            (<= 28, <= 10) => 2,
            (<= 45, <= 18) => 3,
            _ => 4
        };
    }

    public static bool Eligible(Options o) => o is { Wireless: true, Preset: VideoPreset.Auto,
        Record: false, Suggestion: null, Size: 0, Mbps: 0, Fps: 0 or 120, FpsGame: true };

    public static int? Choose(Latency? first, Latency? second, WifiMemory[]? memory, string? key, DateTimeOffset now)
    {
        if (Level(first) is not int a || Level(second) is not int b) return null;
        int level = Math.Max(a, b);
        var good = key == null ? null : memory?.FirstOrDefault(m => m is { Level: >= 0 and <= 4 } && m.Key == key &&
            m.At <= now && now - m.At <= TimeSpan.FromDays(14));
        if (good == null) return Math.Max(1, level);
        // Advance at most one tier after a stable session. A stale or weak
        // recommendation must never override worse current measurements.
        return Math.Max(level, good.Level - 1);
    }

    public static Plan Start(Plan baseline, Options o, int level, Phone phone)
    {
        if (!Eligible(o) || level is < 0 or > 4 || baseline.Size == 0) return baseline;
        var (maxFps, size, rate) = level switch
        {
            0 => (120, 1920, 26),
            1 => (120, 1600, 20),
            2 => (120, 1280, 14),
            3 => (90, 1280, 10),
            _ => (60, 960, 7)
        };
        if (o.Fps == 120) return baseline with { Mbps = Math.Min(baseline.Mbps, Math.Max(14, rate)) };
        bool allowTop = !o.UsesWifiProfile && level == 0 && baseline.Fps == 120 && baseline.Size >= 1600 &&
            Math.Max(phone.Width, phone.Height) >= 1920 && phone.BatteryC is > 0 and < 40;
        return baseline with { Fps = Math.Min(baseline.Fps, maxFps),
            Size = allowTop ? size : Math.Min(baseline.Size, size),
            Mbps = allowTop ? rate : Math.Min(baseline.Mbps, rate) };
    }

    public static int Tier(Plan p) => p is { Size:960,Fps:120,Mbps:10 } ? 2 : p.Size <= 960 || p.Mbps <= 8 ? 4 :
        p.Mbps <= 11 ? 3 : p.Size <= 1280 || p.Mbps <= 15 ? 2 : p.Size <= 1600 ? 1 : 0;

    public static WifiMemory[] Remember(WifiMemory[]? history, string key, Plan p, DateTimeOffset now) =>
        [new(key, now, Tier(p), p.Fps, p.Size, p.Mbps), .. (history ?? []).Where(m => m != null && m.Key != key &&
            m.At <= now && now - m.At <= TimeSpan.FromDays(14)).Take(3)];

    // One recovery attempt, one axis. Do not raise the cap while recovering image quality.
    public static Plan? StepUp(Plan p, Plan ceiling, Options o)
    {
        if (!Eligible(o) || p.Size<=0 || p.Size > ceiling.Size || p.Fps > ceiling.Fps ||
            p.Mbps>ceiling.Mbps || p.Fps is not (30 or 45 or 60 or 90 or 120)) return null;
        if (o.Fps == 0 && p.Fps < ceiling.Fps)
        {
            int next=p.Fps switch { 30=>45,45=>60,60=>90,_=>120 };
            return next>p.Fps ? p with { Fps = Math.Min(ceiling.Fps,next) } : null;
        }
        if (p.Mbps < ceiling.Mbps)
            return p with { Mbps = Math.Min(ceiling.Mbps, p.Mbps + 4) };
        if (o.Fps == 0 && p.Size < ceiling.Size)
            return p with { Size = Math.Min(ceiling.Size, p.Size < 1280 ? 1280 : p.Size < 1600 ? 1600 : 1920) };
        return null;
    }
}
