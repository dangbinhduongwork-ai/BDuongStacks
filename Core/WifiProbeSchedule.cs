namespace BDuong;

// One schedule per session, including stream restarts. Use monotonic time.
// Discard interrupted measurements without rewarding a cancellation with more traffic.
public sealed class WifiProbeSchedule
{
    long? quietSince;
    long next;
    long activity;
    bool running;
    public int Starts { get; private set; }
    public int Interrupted { get; private set; }

    public bool CanStart(long nowMs, bool idle, long input)
    {
        if (!idle || input != activity)
        {
            activity = input;
            quietSince = null;
        }
        if (!idle || running) return false;
        quietSince ??= nowMs;
        return nowMs >= next && nowMs - quietSince.Value >= 3000;
    }

    public void Begin()
    {
        if (running) throw new InvalidOperationException("Overlapping Wi-Fi probes");
        running = true;
        Starts++;
    }

    public void Finish(long nowMs, bool interrupted)
    {
        if (!running) return;
        running = false;
        if (interrupted) Interrupted++;
        next = nowMs + 30000;
        quietSince = null;
    }
}
