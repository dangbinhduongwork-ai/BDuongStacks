namespace BDuong;

public enum ProbeState { Settling, Ready, Waiting, Changed, Unstable, Timeout }

// Times a single user-selected pixel. Discard moving baselines and one-frame noise.
public sealed class VisualResponse
{
    public ProbeState State { get; private set; }
    public double? Milliseconds { get; private set; }
    uint? baseline;
    double since, pressed;
    public double? SamplingGapMs { get; private set; }
    double? candidate;
    double lastUnchanged, gap;
    int samples;

    static int Difference(uint a, uint b)
    {
        int diff = 0;
        for (int shift = 0; shift <= 16; shift += 8)
            diff = Math.Max(diff, Math.Abs((int)(a >> shift & 255) - (int)(b >> shift & 255)));
        return diff;
    }

    public void Press(double now)
    {
        if (State != ProbeState.Ready) { State = ProbeState.Unstable; return; }
        pressed = lastUnchanged = now;
        State = ProbeState.Waiting;
    }

    public ProbeState Sample(double now, uint color)
    {
        if (State is ProbeState.Settling or ProbeState.Ready)
        {
            if (baseline == null) { baseline = color; since = now; }
            if (Difference(color, baseline.Value) > 10) return State = ProbeState.Unstable;
            if (++samples >= 5 && now - since >= 250) State = ProbeState.Ready;
            if (now - since > 10000) State = ProbeState.Timeout;
        }
        else if (State == ProbeState.Waiting)
        {
            if (now - pressed > 1000) return State = ProbeState.Timeout;
            if (!double.IsFinite(now) || now < lastUnchanged) return State = ProbeState.Unstable;
            if (Difference(color, baseline!.Value) < 32)
            {
                lastUnchanged = now;
                candidate = null;
            }
            else if (candidate == null)
            {
                gap = now - lastUnchanged;
                candidate = now - pressed;
            }
            else
            {
                if (now - pressed <= candidate || gap > 34 || now - pressed - candidate > 34)
                    return State = ProbeState.Unstable;
                SamplingGapMs = gap;
                Milliseconds = candidate;
                State = ProbeState.Changed;
            }
        }
        return State;
    }
}
