namespace BDuong;

// A slow round trip alone can come from ADB or the host. Require persistent
// transport pressure AND lost video frames before changing the playback plan.
public sealed class WifiPacing
{
    double measured, lastFrame;
    bool extended;
    int stressed, loss, good, fullLoss;
    int recentLoss, observed;
    int lightLoss, mildHistory, mildCount;
    int smallHistory, smallCount, cleanFrames;
    public bool CleanRecovery(int cap) => cap!=120 || cleanFrames>=12;
    public bool SmallLoss { get; private set; }
    public bool Intermittent { get; private set; }
    public bool Sustained { get; private set; }
    public bool Recurring { get; private set; }
    public bool ReadyToRecover(double now) => good>=2 && now>=measured && now-measured<=(extended ? 10 : 40);
    public string? RecoveryWait(double now,int cap) =>
        !ReadyToRecover(now) ? good==0 ? "chờ hai lượt RTT Wi-Fi tốt lúc nghỉ" : "chờ xác nhận RTT Wi-Fi mới" :
        !CleanRecovery(cap) ? $"chờ hình ổn định {cleanFrames}/12 mẫu" : null;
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
        extended=false;
        stressed = loss = good = fullLoss = 0;
        recentLoss=observed=lightLoss=mildHistory=mildCount=0;
        Intermittent=false;
        SmallLoss=false;
        smallHistory=smallCount=cleanFrames=0;
        Sustained=Recurring=false;
        lastFrame=0;
    }
    public void Record(Latency? probe, double now)
    {
        if (probe is not { ValidProbe: true }) { Reset(); return; }
        if (!double.IsFinite(now)) { Reset(); return; }
        double gap=now-measured;
        bool clean=WifiGuide.Level(probe) is <=1;
        // A short fight can delay the second idle probe. Accept the pair
        // briefly after a clean confirmation. Never extend loss evidence.
        bool delayed=Last!=null && clean && good>0 && gap is >55 and <=75;
        if (Last==null || gap<30 || gap>55 && !delayed) Reset();
        extended=delayed;
        good=clean ? Math.Min(good+1,2) : 0;
        Last = probe;
        measured = now;
        stressed = probe.P95 >= 35 || probe.P95 - probe.Median >= 12 ? stressed + 1 : 0;
    }

    public bool Observe(Sample frame, int cap, PcLoad? host, double now, bool writePressure = false, bool filterBusy = false)
    {
        if(!double.IsFinite(now) || Last!=null && now<measured){Reset();return false;}
        if (now - lastFrame is < .5 or > 2.5)
            fullLoss = loss = recentLoss = observed = lightLoss = mildHistory = mildCount = smallHistory = smallCount = cleanFrames = 0;
        lastFrame = now;
        int total = frame.Rendered + frame.Skipped;
        bool busy = filterBusy || host is { Cpu: >= 80 } or { Gpu: >= 90 };
        bool moving = cap>0 && total>=Math.Max(20,cap*.5) && frame.Rendered>=0 && frame.Skipped>=0;
        bool dropped = moving && !busy && frame.Skipped >= total * .05;
        // Low but sustained loss at high refresh can miss both 5% guards.
        // Count only after two independent bad RTT probes and with spare PC capacity.
        bool mild=cap==120 && moving && total>=100 && host!=null && !busy &&
            frame.Skipped>=total*.02 && frame.Skipped<total*.05 && Persistent(now);
        lightLoss=mild ? Math.Min(lightLoss+1,12) : 0;
        Sustained=lightLoss==12;
        // Two missing frames per second at 120 Hz slip under the 2% guard.
        // Require loss in both halves, fresh RTT pressure, and spare PC/GPU.
        // Keep continuity when loss straddles 2%. Alternating two and
        // three drops must not reset both counters indefinitely.
        bool small = frame.Skipped >= 2 && frame.Skipped < total*.05;
        cleanFrames = cap==120 && !busy && !writePressure && frame.Rendered is >=112 and <=125 &&
            frame.Skipped==0 && host is { Cpu: >=0 and <75, Gpu: >=0 and <85, Samples:>0 }
            ? Math.Min(12,cleanFrames+1) : 0;
        if (cap != 120 || !moving || total < 110 || total > 125 || busy ||
            host is not { Cpu: >=0 and <80, Gpu: >=0 and <90, Samples: >0 } ||
            !Persistent(now) || frame.Skipped >= total*.05)
            smallHistory = smallCount = 0;
        else
        {
            smallHistory = ((smallHistory << 1) | (small ? 1 : 0)) & 0xfffff;
            smallCount = Math.Min(smallCount+1,20);
        }
        SmallLoss = small && smallCount == 20 &&
            System.Numerics.BitOperations.PopCount((uint)(smallHistory & 1023)) >= 8 &&
            System.Numerics.BitOperations.PopCount((uint)(smallHistory >> 10)) >= 8;
        // Catch brief repeats missed by both the continuous 2% and burst 5%
        // tests. A second active interval must confirm the first one.
        if (cap!=120 || !moving || total<100 || host==null || busy || !Persistent(now) || dropped)
            mildCount=mildHistory=0;
        else
        {
            mildHistory=((mildHistory<<1) | (mild?1:0)) & 0xffff;
            mildCount=Math.Min(16,mildCount+1);
        }
        Intermittent = !Sustained && mild && mildCount==16 &&
            System.Numerics.BitOperations.PopCount((uint)(mildHistory & 255))>=4 &&
            System.Numerics.BitOperations.PopCount((uint)(mildHistory >> 8))>=4;
        if (Sustained || Intermittent) SmallLoss=false;
        loss = dropped ? loss + 1 : 0;
        fullLoss = dropped && cap==120 && total is >=100 and <=130 && Persistent(now) &&
            host is { Cpu:>=0 and <80, Gpu:>=0 and <90, Samples:>0 }
            ? Math.Min(5, fullLoss+1) : 0;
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
        return SmallLoss || Intermittent || Sustained || Recurring || loss >= 5 && (Persistent(now) || writePressure && stressed == 1 && Age(now) <= 20);
    }

    static bool CompetitiveStep(Plan p, Options o) =>
        p is { Fps:120, Size:1280, Mbps:12 } && o.UsesWifiProfile && o.Fps==0 && WifiGuide.Eligible(o) &&
        o.WifiMode is WifiMode.Competitive or WifiMode.CompetitiveHd;

    // A loss streak can predate the second RTT probe. Complete the fresh
    // five-sample window before allowing either downgrade path to cut FPS.
    public bool Confirming120(Plan p, Options o) =>
        fullLoss is >0 and <5 && Persistent(lastFrame) && CompetitiveStep(p,o);

    // Intermittent loss gets only one-axis transport relief. Do not change
    // resolution, user-selected fields or frame cap for this weaker signal.
    public Plan? Relief(Plan p,Options o)
    {
        if(Confirming120(p,o)) return null;
        if(!Recurring && !Sustained && !Intermittent && !SmallLoss)
        {
            if(o.UsesWifiProfile && WifiGuide.Eligible(o) && p.Fps==120)
            {
                int target=p.Size>1600?20:p.Size>1280?16:12;
                if(p.Mbps>target)return p with {Mbps=target};
                // Trade the last resolution tier for frame rate only after two
                // high RTT probes and five fresh, busy video samples on Auto.
                if(fullLoss==5 && Persistent(lastFrame) && CompetitiveStep(p,o))
                    return p with { Size=960, Mbps=10 };
            }
            return Reduce(p,o,allowFixed120:true);
        }
        if(!WifiGuide.Eligible(o) || p.Fps!=120) return null;
        int floor=o.UsesWifiProfile ? (o.WifiMode==WifiMode.Light ? 8 : 12) : 14;
        if (SmallLoss) return p.Mbps > floor ? p with { Mbps=p.Mbps-1 } : null;
        return p.Mbps>floor ? p with { Mbps=Math.Max(floor,Sustained || Intermittent ? p.Mbps-Math.Max(1,p.Mbps/10):p.Mbps*4/5) } : null;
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
