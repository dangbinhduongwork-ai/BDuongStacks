namespace BDuong;

// Keep the time base independent of dispatcher jitter. Never replay a backlog.
public sealed class FrameCadence(int fps, long frequency)
{
    public long Interval { get; } = Math.Max(1, (long)Math.Round(frequency / (double)Math.Clamp(fps, 60, 240)));
    long next;
    public long Delay(long now) => Math.Max(0, next - now);

    // The raw receiver and timer are serialized by InputGate. Only the first
    // arrival at a deadline may consume the current frame.
    public bool TryTick(long now)
    {
        if (now < next) return false;
        OnTick(now);
        return true;
    }

    public void OnTick(long now)
    {
        // Correct small delays gradually. Rebase after idle or a long stall.
        long slip = now - next;
        next = slip < 0 || slip > Interval / 4 ? now + Interval : next + Interval;
    }
}
