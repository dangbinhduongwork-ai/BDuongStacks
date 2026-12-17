namespace BDuong;

public partial record Layout
{
    // Pan's linked shoot point survives CFG import as a tap with the same source ID.
    [System.Text.Json.Serialization.JsonIgnore]
    public Binding? SuggestedFire => Nodes.Find(n => n is { Disabled: false, Fire: true, Key: "Mouse2", Layer: 0 })
        ?? Nodes.Find(n => !n.Disabled && n is { Tool: "Tap", Key: "Mouse1", Layer: 0, SourceId: > 0 } &&
            Items[n.SourceId - 1].Type == "Pan")
        ?? Nodes.Find(n => n is { Disabled: false, Key: "Mouse2", Layer: 0, Tool: "Tap" });

    // A single undoable edit, including the camera anchor for a new, empty layout.
    public int PlaceFire(double x, double y)
    {
        const string key = "Mouse2";
        CheckTrigger(key);
        if (x is not (>= 0 and <= 1) || y is not (>= 0 and <= 1))
            throw new InvalidDataException("Đặt nút bắn trong khung hình.");
        int index = Nodes.FindIndex(n => n is { Key: key, Layer: 0, Disabled: false, Fire: true });
        if (index < 0)
        {
            index = Nodes.FindIndex(n => n is { Key: key, Layer: 0, Disabled: false });
            if (index >= 0 && Nodes[index] is not { Tool: "Tap", Pulse: false, Together: false, When: TapMode.Press, ContactMs: 0 })
                throw new InvalidDataException("Chuột phải đã có nhóm hoặc cử chỉ riêng. Chọn một điểm giữ để bật Nút bắn hoặc gán lại cử chỉ trước.");
        }
        bool addLook = !Has("Look");
        if (Nodes.Count + (addLook ? 1 : 0) + (index < 0 ? 1 : 0) > 64)
            throw new InvalidDataException("Không đủ chỗ cho nút bắn và vùng lia. Tối đa 64 nút.");
        if (addLook) Nodes.Add(new("Look", Nodes.Exists(n => n.Key == "WASD" && n.X > .5) ? .38 : .62, .44));
        if (index < 0)
        {
            index = Nodes.Count;
            Nodes.Add(new(key, x, y) { Fire = true });
        }
        else Nodes[index] = Nodes[index] with { Fire = true, X = x, Y = y };
        return index;
    }
}

public sealed partial class TouchEngine
{
    string? dragFire;
    double dragX, dragY;

    bool IsFire(string key)
    {
        var binding = BindingFor(key);
        if (binding == null) return false;
        if (binding.Fire) return true;
        if (!binding.Together) return false;
        if (playback != null) return Array.Exists(playback.Layers[binding.Layer][key], static b => b.Fire);
        foreach (var n in layout.Nodes)
            if (n.Fire && !n.Disabled && n.Key == key && n.Layer == binding.Layer) return true;
        return false;
    }

    // Unlocked: take deltas from the captured pointer, never its absolute position.
    // F1 uses the normal raw stream exclusively and leaves Look down after firing.
    public bool HoldingFire(string key) => latched.ContainsKey(key) && IsFire(key) &&
        (sharedOwners.ContainsKey(key) || groups.ContainsKey(key));
    public bool Steering => active.ContainsKey("WASD");
    public bool Looking => active.ContainsKey("Look");
    public bool Combat => Steering && Looking && HoldingFire("Mouse2");

    public void BeginFireDrag(string key, double x, double y)
    {
        if (dragFire != null || !HoldingFire(key) || Match("Look", 0) == null) return;
        dragFire = key;
        dragX = x;
        dragY = y;
    }
}
