namespace BDuong;

public partial record Layout
{
    public int TouchCount(Binding point)
    {
        int count = 0;
        foreach (var n in Nodes)
            if (!n.Disabled && n.Tool == "Tap" && n.Key == point.Key && n.Layer == point.Layer) count++;
        return count;
    }

    // Expand a single hold or a reviewed group. Never merge across layers or attach to a pulse.
    public int AddTouch(int index, double x, double y)
    {
        if ((uint)index >= Nodes.Count || Nodes[index] is not { Tool: "Tap", Disabled: false, Pulse: false } anchor)
            throw new InvalidDataException("Chọn một điểm chạm giữ đang bật.");
        if (x is not (>= 0 and <= 1) || y is not (>= 0 and <= 1))
            throw new InvalidDataException("Chọn vị trí trong khung hình.");
        if (Nodes.Count >= 64 || TouchCount(anchor) >= 10)
            throw new InvalidDataException("Tối đa 10 điểm cho một phím và 64 nút cho một bộ.");
        if (Nodes.Any(n => !n.Disabled && n.Key == anchor.Key && n.Layer == anchor.Layer &&
            Math.Abs(n.X - x) < .001 && Math.Abs(n.Y - y) < .001))
            throw new InvalidDataException("Điểm này đã có trong nhóm.");
        Nodes[index] = anchor with { Together = true };
        Nodes.Add(new(anchor.Key, x, y) { Together = true, Layer = anchor.Layer });
        return Nodes.Count - 1;
    }

    public void UngroupSingletons()
    {
        for (int i = 0; i < Nodes.Count; i++)
            if (Nodes[i] is { Together: true } point && TouchCount(point) == 1)
                Nodes[i] = point with { Together = false };
    }
}
