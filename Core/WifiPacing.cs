namespace BDuong;

// A slow round trip alone can come from ADB or the host. Require persistent
// transport pressure AND lost video frames before changing the playback plan.
public sealed class WifiPacing
{
    double measured, lastFrame;
    int stressed, loss, good;
    int recentLoss, observed;
    public bool Recurring { get; private set; }
    public bool ReadyToRecover(double now) => good >= 2 && Age(now) is >= 0 and <= 40;
    public Latency? Last { get; private set; }
    public double? Age(double now) => Last == null ? null : Math.Max(0, now - measured);
    public bool Persistent(double now) => stressed >= 2 && Age(now) <= 45;
    // Allow the second 31-sample probe to finish before the generic 30 s
    // video guard lowers resolution. One spike cannot suppress it indefinitely.
    public bool Confirming(double now, PcLoad? load) =>
        stressed == 1 && loss >= 5 && Age(now) is >= 0 and <= 40 &&
        load is not ({ Cpu: >= 80 } or { Gpu: >= 90 });
    public void Reset()
    {
        Last = null;
        stressed = loss = good = 0;
        recentLoss=observed=0;
        Recurring=false;
    }
    public void Record(Latency? probe, double now)
    {
        if (probe is not { ValidProbe: true }) { Reset(); return; }
        if (Last == null || now - measured is < 30 or > 55) stressed = good = 0;
        good = WifiGuide.Level(probe) is <= 1 ? good + 1 : 0;
        Last = probe;
        measured = now;
        stressed = probe.P95 >= 35 || probe.P95 - probe.Median >= 12 ? stressed + 1 : 0;
    }

    public bool Observe(Sample frame, int cap, PcLoad? host, double now, bool writePressure = false)
    {
        if (now - lastFrame is < .5 or > 2.5) loss = recentLoss = observed = 0;
        lastFrame = now;
        int total = frame.Rendered + frame.Skipped;
        bool busy = host is { Cpu: >= 80 } or { Gpu: >= 90 };
        bool moving = cap>0 && total>=Math.Max(20,cap*.5) && frame.Rendered>=0 && frame.Skipped>=0;
        bool dropped = moving && !busy && frame.Skipped >= total * .05;
        loss = dropped ? loss + 1 : 0;
        // Interrupted bursts can evade a consecutive-loss counter indefinitely.
        // Require two independent RTT probes and current loss, not just old bits.
        if(!moving || busy) recentLoss=observed=0;
        else
        {
            recentLoss=((recentLoss<<1) | (dropped?1:0)) & 1023;
            observed=Math.Min(observed+1,10);
        }
        Recurring=loss<5 && dropped && observed==10 && Persistent(now) &&
            System.Numerics.BitOperations.PopCount((uint)recentLoss)>=6;
        // A fresh bad probe, independent pressure on the PC writer AND ongoing
        // frame loss can justify an earlier bitrate step. Never lower FPS here.
        return Recurring || loss >= 5 && (Persistent(now) || writePressure && stressed == 1 && Age(now) <= 20);
    }

    // Intermittent loss gets only one-axis transport relief. Do not change
    // resolution, user-selected fields or frame cap for this weaker signal.
    public Plan? Relief(Plan p,Options o)
    {
        if(!Recurring) return Reduce(p,o,allowFixed120:true);
        if(!WifiGuide.Eligible(o) || p.Fps!=120) return null;
        int floor=o.UsesWifiProfile?12:14;
        return p.Mbps>floor ? p with { Mbps=Math.Max(floor,p.Mbps*4/5) } : null;
    }

    public static Plan? Reduce(Plan current, Options options, bool allowFixed120 = false)
    {
        if (options.UsesWifiProfile) return WifiProfiles.Lighter(current,options,allowFixed120);
        if (allowFixed120 && current is { Fps: 120, Mbps: > 14 } && options is
            { Wireless: true, Record: false, Preset: VideoPreset.Auto, Suggestion: null, Fps: 120, Mbps: 0 })
            return current with { Mbps = Math.Max(14, current.Mbps * 3 / 4) };
        if (options is not { Wireless: true, Record: false, Preset: VideoPreset.Auto, Suggestion: null,
            Fps: 0, Size: 0, Mbps: 0 } || current.Size == 0) return null;
        int floor = current.Fps >= 90 ? 14 : 10;
        if (current.Mbps > floor) return current with { Mbps = Math.Max(floor, current.Mbps * 3 / 4) };
        if (current.Fps == 120 && current.Size > 1600)
            return current with { Size = 1600, Mbps = Math.Min(current.Mbps, 14) };
        if (current.Size > 1280) return current with { Size = 1280, Mbps = Math.Min(current.Mbps, 12) };
        if (current.Fps > 90) return current with { Fps = 90, Mbps = Math.Min(current.Mbps, 10) };
        if (current.Fps > 60) return current with { Fps = 60, Size = Math.Min(current.Size, 960), Mbps = Math.Min(current.Mbps, 8) };
        return null;
    }

    // Unknown or silent video is not evidence of Wi-Fi loss. Show a single
    // diagnostic while input is active, without restarting the stream.
    public static bool Silent(double sinceFrame, bool recentMotion, bool visible, bool excluded) =>
        visible && recentMotion && !excluded && sinceFrame >= 4;
}
