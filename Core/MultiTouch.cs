namespace BDuong;

public partial record Layout
{
    // Existing single-button layouts keep free pointing until the user binds LMB explicitly.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public bool? LeftWhileUnlocked { get; set; }
    public bool MapsFreeLeft() => LeftWhileUnlocked ?? (!Has("Look") || Nodes.Any(n => n.Key == "Mouse1" && n.Together));

    public void CheckTrigger(string key)
    {
        if (string.IsNullOrEmpty(key) || key.Length > 18 || !key.All(char.IsAsciiLetterOrDigit))
            throw new InvalidDataException("Phím không hợp lệ.");
        if (Shortcuts?.Assigned(key)==true)
            throw new InvalidDataException($"{key} đang dùng để đổi chế độ chơi hoặc tạm thả chuột. Chọn phím khác trong Ngắm & lia.");
        if (key is "WASD" or "Look" || Blocked(key))
            throw new InvalidDataException($"{key} là phím điều khiển cửa sổ hoặc hệ thống.");
        if (Fps.Takes(key)) throw new InvalidDataException($"{key} đang dùng để đi bộ, chạy nhanh hoặc đổi DPI.");
        if (Modifier(key)) throw new InvalidDataException($"{key} đang dùng để giữ lớp. Đổi phím giữ lớp trước.");
        if (SwitchKey == key) throw new InvalidDataException($"{key} đang dùng để chuyển chế độ gõ chữ.");
        if (Has("WASD") && Pad.Contains(key))
            throw new InvalidDataException($"{key} đang điều khiển D-pad. Đổi phím hướng trước.");
    }

    // A new point and a reassigned point follow the same grouping rules. All validation
    // precedes mutation, so a failed assignment never leaves a placeholder in the layout.
    public int PlaceTouch(string key, double x, double y, int layer = 0)
    {
        if (Nodes.Count >= 64) throw new InvalidDataException("Bộ phím đã đủ 64 nút.");
        if (x is not (>= 0 and <= 1) || y is not (>= 0 and <= 1))
            throw new InvalidDataException("Chọn vị trí trong khung hình.");
        if (layer is < 0 or > 2 || layer > 0 && Layers[layer - 1] == "")
            throw new InvalidDataException("Lớp này chưa có phím giữ.");
        CheckTrigger(key);
        if (Nodes.Any(n => !n.Disabled && n.Key == key && n.Layer == layer &&
            Math.Abs(n.X - x) < .001 && Math.Abs(n.Y - y) < .001))
            throw new InvalidDataException("Điểm này đã có trong nhóm.");
        AssignPoint(Nodes.Count, new Binding(key, x, y) { Layer = layer }, key);
        return Nodes.Count - 1;
    }

    void AssignPoint(int index, Binding node, string key)
    {
        var peers = Enumerable.Range(0, Nodes.Count).Where(i => i != index && !Nodes[i].Disabled &&
            Nodes[i].Key == key && Nodes[i].Layer == node.Layer).ToArray();
        bool group = peers.Length > 0;
        if (group && (node.Tool != "Tap" || peers.Any(i => Nodes[i].Tool != "Tap")))
            throw new InvalidDataException("Chỉ ghép được các Điểm chạm. Đổi phím của công cụ khác trước.");
        if (peers.Length >= 10) throw new InvalidDataException("Phím này đã đủ 10 điểm chạm trong cùng lớp.");
        foreach (int i in peers) Nodes[i] = Nodes[i] with { Together = true, Pulse = false };
        var bound = node with { Key = key, Disabled = false, Together = group, Pulse = !group && node.Pulse };
        if (index == Nodes.Count) Nodes.Add(bound);
        else Nodes[index] = bound;
        if (key == "Mouse1") LeftWhileUnlocked = true;
        UngroupSingletons();
    }

    // Inactive points retained from CFG require an explicit choice, never implicit activation.
    public int AvailableTouches(Binding point) => Nodes.Count(n =>
        n.Tool == "Tap" && n.Key == point.Key && n.Layer == point.Layer);

    public void JoinAllTouches(int index)
    {
        var point = Nodes[index];
        CheckTrigger(point.Key);
        if (point.Tool != "Tap" || Nodes.Any(n => !n.Disabled && n.Key == point.Key && n.Layer == point.Layer && n.Tool != "Tap"))
            throw new InvalidDataException("Chỉ ghép được các Điểm chạm cùng lớp.");
        if (AvailableTouches(point) is < 2 or > 10)
            throw new InvalidDataException("Chọn từ 2 đến 10 điểm chạm cùng phím.");
        for (int i = 0; i < Nodes.Count; i++)
        {
            var n = Nodes[i];
            if (n.Key == point.Key && n.Layer == point.Layer && n.Tool == "Tap")
                Nodes[i] = n with { Disabled = false, Together = true, Pulse = false };
        }
        if (point.Key == "Mouse1") LeftWhileUnlocked = true;
    }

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
        return PlaceTouch(anchor.Key, x, y, anchor.Layer);
    }

    public void UngroupSingletons()
    {
        for (int i = 0; i < Nodes.Count; i++)
            if (Nodes[i] is { Together: true } point && TouchCount(point) == 1)
                Nodes[i] = point with { Together = false };
    }
}
