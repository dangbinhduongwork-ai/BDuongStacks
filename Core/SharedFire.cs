namespace BDuong;

public partial record Layout
{
    internal static bool HeldPoint(Binding b) => b is
        { Tool: "Tap", Disabled: false, When: TapMode.Press, Pulse: false, ContactMs: 0 };

    public bool SharesFire(Binding b) => HeldPoint(b) && Nodes.Exists(other =>
        other.Key != b.Key && HeldPoint(other) && (b.Fire || other.Fire) && b.X == other.X && b.Y == other.Y);
}

public sealed partial class TouchEngine
{
    // A slot is independent of which key arrived first. Never share timed taps,
    // moving gestures or a nearby point merely because it rounds to the same pixel.
    readonly Dictionary<string, string> sharedOwners = [];
    readonly HashSet<string> pendingSlots = [];

    string? SharedSlot(Binding b)
    {
        if (!Layout.HeldPoint(b)) return null;
        if (playback != null) return playback.FireSlots.GetValueOrDefault((b.X, b.Y));
        for (int i = 0; i < layout.Nodes.Count; i++)
        {
            var other = layout.Nodes[i];
            if (other.Fire && !other.Disabled && other.X == b.X && other.Y == b.Y) return "#fire" + i;
        }
        return null;
    }

    int GroupSlots(Binding node, Binding[]? members)
    {
        pendingSlots.Clear();
        int slots = 0;
        void CountPoint(Binding b)
        {
            var slot = SharedSlot(b);
            if (slot == null || !active.ContainsKey(slot) && pendingSlots.Add(slot)) slots++;
        }
        if (members != null)
            foreach (var b in members) CountPoint(b);
        else foreach (var b in layout.Nodes)
            if (!b.Disabled && b.Key == node.Key && b.Layer == node.Layer && b.Tool == "Tap") CountPoint(b);
        return slots;
    }

    bool Hold(Binding b, string name)
    {
        var slot = SharedSlot(b);
        if (slot != null && active.ContainsKey(slot)) { sharedOwners[name] = slot; return true; }
        if (!HasSlots(b.Key, 1)) return false;
        if (slot != null) sharedOwners[name] = slot;
        Move(slot ?? name, b.X, b.Y);
        return true;
    }
}
