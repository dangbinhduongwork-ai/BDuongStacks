namespace BDuong;

// A slow round trip alone can come from ADB or the host. Require persistent
// transport pressure AND lost video frames before changing the playback plan.
public sealed class WifiPacing
{
    double measured, lastFrame;
    int stressed, loss, good;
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
        if (now - lastFrame is < .5 or > 2.5) loss = 0;
        lastFrame = now;
        int total = frame.Rendered + frame.Skipped;
        bool dropped = total >= Math.Max(20, cap * .5) && frame.Skipped >= total * .05;
        loss = dropped && host is not ({ Cpu: >= 80 } or { Gpu: >= 90 }) ? loss + 1 : 0;
        // A fresh bad probe, independent pressure on the PC writer AND ongoing
        // frame loss can justify an earlier bitrate step. Never lower FPS here.
        return loss >= 5 && (Persistent(now) || writePressure && stressed == 1 && Age(now) <= 20);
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
