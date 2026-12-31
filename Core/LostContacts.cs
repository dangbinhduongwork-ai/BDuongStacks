namespace BDuong;

// Android keeps the fingers of a dead control server down. The next server
// numbers every unknown finger 0, so separate lifts free one finger and leave
// the others stuck. One cancelled gesture frees them all without a tap.
public sealed class LostContacts
{
    readonly System.Threading.Lock gate = new();
    Contact last;
    bool used;
    public int Width { get; private set; }
    public int Height { get; private set; }

    // Call before the write. An edge that fails halfway may have arrived.
    public void Track(ReadOnlySpan<Contact> points, int width, int height)
    {
        lock (gate)
        {
            if (points.Length == 0) return;
            (last, used, Width, Height) = (points[^1], true, width, height);
        }
    }

    // A write into the local ADB socket does not prove delivery, so any channel
    // that touched the phone counts. The lift only clears the new server's own
    // record. Never replay a press or a movement on the next channel.
    public Contact[] Release()
    {
        lock (gate) return used ? [last with { Action = 3 }, last with { Action = 1 }] : [];
    }
}
