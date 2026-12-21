namespace BDuong;

// Sample the shader itself. Quiet scenes and slow Wi-Fi must never by themselves disable sharpening.
public sealed class SharpGuard
{
    double start, last = double.NegativeInfinity;
    int count, sequence;
    public void Reset() { count = 0; last = double.NegativeInfinity; }

    public bool Observe(int serial, int microseconds, double seconds, int cap, bool recentSkips)
    {
        if (serial == sequence) return false;
        sequence = serial;
        if (serial <= 0 || microseconds <= 0 || microseconds >= 1_000_000 || !double.IsFinite(seconds))
        {
            Reset();
            return false;
        }
        double frameBudget = 1_000_000d / Math.Clamp(cap, 30, 240);
        if (microseconds < frameBudget * (recentSkips ? .10 : .20))
        {
            Reset();
            return false;
        }
        if (seconds <= last || seconds - last > .8) count = 0;
        last = seconds;
        if (count++ == 0) start = seconds;
        if (count < 5 || seconds - start < 1.5) return false;
        Reset();
        return true;
    }
}
