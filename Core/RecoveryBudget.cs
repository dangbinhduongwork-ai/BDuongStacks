namespace BDuong;

// Bounded recovery from repeated losses. A long stable stretch earns the
// attempts back, so one bad minute cannot end an otherwise healthy evening.
public sealed class RecoveryBudget(int limit, long stableMs)
{
    long openedAt;
    public int Used { get; private set; }
    public int Limit => limit;
    public void Opened(long now) => openedAt = now;
    public bool Spend(long now)
    {
        if (now - openedAt >= stableMs) Used = 0;
        if (Used >= limit) return false;
        Used++;
        return true;
    }
}
