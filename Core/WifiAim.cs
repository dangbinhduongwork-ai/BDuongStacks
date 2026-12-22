namespace BDuong;

// Local counters only. Decisions take effect at the next mouse lock, never
// while a shot is held. A rejected trial stays at 120 for the rest of the game.
public sealed class WifiAim
{
    MouseSetup? owner;
    long lastFrames;
    Latency? previous;
    int current, windows;
    double reference;
    bool trial, approved, rejected;
    public void Reset()
    {
        lastFrames=windows=current=0;
        owner=null;
        previous=null;
        reference=0;
        trial=approved=rejected=false;
    }

    public int Select(MouseSetup setup, int baseline, int video)
    {
        if (owner!=setup || baseline!=120 || video<120) Reset();
        if (baseline!=120 || video<120) return baseline;
        owner=setup;
        int rate=!rejected && (trial || approved) ? 240 : baseline;
        if (rate!=current) { lastFrames=windows=0; current=rate; previous=null; }
        return rate;
    }

    public bool Observe(InputHealth h, Sample video, double temp, Latency? queue, bool pressure)
    {
        if (owner==null || h.Setup!=owner || h.Rate!=current || rejected) return false;
        if (h.Frames<lastFrames) { lastFrames=windows=0; previous=null; }
        if (h.Frames-lastFrames<120 || h.RawToWrite==null || ReferenceEquals(previous,h.RawToWrite)) return false;
        previous=h.RawToWrite;
        lastFrames=h.Frames;
        bool fine=MousePolicy.Valid(h) && h.PacketHz>=500 && h.DispatchHz>=current*.88 &&
            h.Ui!.P95<=1000d/current && h.RawToWrite.P99<=1000d/current+5 &&
            h.LateFrames<=h.Frames*.02 && h.ClippedSweeps==0 && h.Write!.P95<=2 &&
            queue is { Count:>=60, P95:>=0 and <=1 } && !pressure &&
            temp is >0 and <41 && video.Rendered>=114 && video.Skipped<=1;
        if (current==120)
        {
            if(!fine){ windows=0; trial=false; return false; }
            if (trial) return false;
            var tail=h.RawToWrite!.P95;
            if(tail is <4.5 or >10){ windows=0; return false; }
            reference=windows==0 ? tail : Math.Min(tail,reference);
            if (++windows>=3) trial=true;
            return false;
        }
        // Require lower PC input latency in every measured trial window.
        if (!fine || h.RawToWrite!.P95>reference-.5 || h.RawToWrite.P99>reference+2)
        {
            rejected=true;
            return true;
        }
        if (++windows>=3) { approved=true; trial=false; }
        return false;
    }
}
