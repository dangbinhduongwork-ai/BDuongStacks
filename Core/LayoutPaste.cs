namespace BDuong;

public partial record Layout
{
    // Paste into a validated clone first. Never attach a copy to an existing shortcut.
    public int[] Paste(Binding[] items, double? x = null, double? y = null)
    {
        if (items.Length == 0 || items.Length + Nodes.Count > 64 ||
            items.Any(b => b.Disabled || b.Tool is "WASD" or "Look"))
            throw new InvalidDataException("Chọn các nút đang bật, trừ F1 và D-pad. Giới hạn 64 nút.");
        Layout copy = Read(Export());
        double dx = Math.Clamp(x - items[0].X ?? .04, -items.Min(b => b.X), 1 - items.Max(b => b.X));
        double dy = Math.Clamp(y - items[0].Y ?? .04, -items.Min(b => b.Y), 1 - items.Max(b => b.Y));
        var free = "QERTYUIOPFGHJKLZXCVBNMWASD".Select(c => c.ToString())
            .Concat(Enumerable.Range(0, 10).Select(i => "D" + i))
            .Where(k => !Uses(k)).ToArray();
        var keys = items.Select(b => b.Key).Distinct().ToArray();
        if (free.Length < keys.Length) throw new InvalidDataException("Thiếu phím trống để dán nhóm.");
        int first = copy.Nodes.Count;
        foreach (var b in items)
        {
            var targets = b.Targets?.Select(t => t with { X = Math.Clamp(t.X + dx, 0, 1), Y = Math.Clamp(t.Y + dy, 0, 1) }).ToArray();
            copy.Nodes.Add(b with { X = b.X + dx, Y = b.Y + dy, Key = free[Array.IndexOf(keys, b.Key)], SourceId = 0, Targets = targets });
        }
        copy.UngroupSingletons();
        Validate(copy);
        Nodes = copy.Nodes;
        return Enumerable.Range(first, items.Length).ToArray();
    }
}
