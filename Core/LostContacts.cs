namespace BDuong;

// Fingers the phone may still consider down when a control socket dies. A write
// into the local ADB socket does not prove delivery, so recent lifts also count.
public sealed class LostContacts
{
    const long GraceMs = 3000;
    readonly System.Threading.Lock gate = new();
    readonly Dictionary<long, (Contact Point, long? LiftedAt)> seen = [];
    public int Width { get; private set; }
    public int Height { get; private set; }

    // Call before the write. An edge that fails halfway may have arrived.
    public void Track(ReadOnlySpan<Contact> points, int width, int height, long now)
    {
        lock (gate)
        {
            (Width, Height) = (width, height);
            foreach (var c in points)
            {
                if (c.Action == 0) seen[c.Id] = (c, null);
                else if (c.Action == 1 && seen.TryGetValue(c.Id, out var down)) seen[c.Id] = (down.Point, now);
            }
            if (seen.Count <= 32) return;
            foreach (var id in seen.Where(x => now - x.Value.LiftedAt > GraceMs).Select(x => x.Key).ToArray())
                seen.Remove(id);
        }
    }

    // Lifts only. Never replay a press or a movement on the next channel.
    public Contact[] Lifts(long failedAt)
    {
        lock (gate)
            return [.. seen.Values.Where(x => x.LiftedAt is not { } at || failedAt - at <= GraceMs)
                .Select(x => x.Point with { Action = 1 })];
    }
}
