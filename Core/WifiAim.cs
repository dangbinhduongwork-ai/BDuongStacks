namespace BDuong;

// Local counters only. Decisions take effect at the next mouse lock, never
// while a shot is held. A rejected trial stays at 120 for the rest of the game.
public sealed class WifiAim
{
    MouseSetup? owner;
    long lastFrames, lastScoped;
    int missing;
    Latency? previous;
    int current, windows;
    double reference, tail99, scoped95, scoped99;
    bool trial, approved, rejected;
    public void Reset()
    {
        lastFrames=lastScoped=missing=windows=current=0;
        owner=null;
        previous=null;
        reference=tail99=scoped95=scoped99=0;
        trial=approved=rejected=false;
    }

    public int Select(MouseSetup setup, int baseline, int video)
    {
        if (owner!=setup || baseline!=120 || video<120) Reset();
        if (baseline!=120 || video<120) return baseline;
        owner=setup;
        int rate=!rejected && (trial || approved) ? 240 : baseline;
        if (rate!=current) { lastFrames=lastScoped=missing=windows=0; current=rate; previous=null; }
        return rate;
    }

    public bool Observe(InputHealth h, Sample video, double temp, Latency? queue, bool pressure)
    {
        if (owner==null || h.Setup!=owner || h.Rate!=current || rejected) return false;
        if (pressure || temp>=41 || h.Frames<lastFrames || h.ScopedSamples<lastScoped)
            return StopTrial(h);
        if (h.Frames-lastFrames<120 || h.RawToWrite==null || ReferenceEquals(previous,h.RawToWrite)) return false;
        previous=h.RawToWrite;
        lastFrames=h.Frames;
        bool fine=MousePolicy.Valid(h) && h.PacketHz>=500 && h.DispatchHz>=current*.88 &&
            h.Ui!.P95<=1000d/current && h.RawToWrite.P99<=1000d/current+5 &&
            h.LateFrames<=h.Frames*.02 && h.ClippedSweeps==0 && h.Write!.P95<=2 &&
            queue is { Count:>=60, P95:>=0 and <=1 } &&
            temp is >0 and <41 && video.Rendered>=115 && video.Skipped==0;
        if (!fine) return StopTrial(h);

        // After promotion, ordinary motion must remain better even when ADS
        // stops. Scoped evidence is still mandatory for promotion and approval.
        if (current==240 && (h.RawToWrite.P95>reference-.5 ||
            h.RawToWrite.P99>Math.Min(tail99,reference+2))) return StopTrial(h);
        if (h.ScopedSamples-lastScoped<100 ||
            h.ScopedWindow is not { Count:>=100, Median:>=0, P95:>=0, P99:>=0 and <1000 } scoped ||
            !(scoped.P95>=scoped.Median && scoped.P99>=scoped.P95))
        {
            if (current==240 && !approved && ++missing>=3) return StopTrial(h);
            return false;
        }
        lastScoped=h.ScopedSamples;
        missing=0;
        if (current==120)
        {
            if (trial) return false;
            var tail=h.RawToWrite.P95;
            if(tail is <4.5 or >10){ windows=0; return false; }
            reference=windows==0 ? tail : Math.Min(tail,reference);
            tail99=windows==0 ? h.RawToWrite.P99!.Value : Math.Min(h.RawToWrite.P99!.Value,tail99);
            scoped95=windows==0 ? scoped.P95 : Math.Min(scoped.P95,scoped95);
            scoped99=windows==0 ? scoped.P99.Value : Math.Min(scoped.P99.Value,scoped99);
            if (++windows>=3) trial=true;
            return false;
        }
        if (scoped.P95>scoped95 || scoped.P99>scoped99) return StopTrial(h);
        if (++windows>=3) { approved=true; trial=false; }
        return false;
    }

    bool StopTrial(InputHealth h)
    {
        // Pressure between active reports also cancels a pending promotion.
        lastFrames=h.Frames;
        lastScoped=h.ScopedSamples;
        trial=false;
        windows=0;
        rejected=current==240;
        return rejected;
    }
}
