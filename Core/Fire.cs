namespace BDuong;

public partial record Layout
{
    // Pan's linked shoot point survives CFG import as a tap with the same source ID.
    [System.Text.Json.Serialization.JsonIgnore]
    public string FireButton => Nodes.Exists(n => n is { Key: "Mouse1", Fire: true, Disabled: false, Layer: 0 }) &&
        !Nodes.Exists(n => n is { Key: "Mouse2", Fire: true, Disabled: false, Layer: 0 }) ? "Mouse1" : "Mouse2";

    public void PairMouse(bool rightFire)
    {
        CheckTrigger("Mouse1");
        CheckTrigger("Mouse2");
        var pair = Nodes.Where(n => !n.Disabled && n.Layer == 0 && n.Key is "Mouse1" or "Mouse2").ToArray();
        if (pair.Length != 2 || pair[0].Key == pair[1].Key || pair.Any(n => !HeldPoint(n) || n.Together))
            throw new InvalidDataException("Cần một điểm giữ đơn cho mỗi nút chuột ở lớp chính.");
        var fire = pair.FirstOrDefault(n => n.Fire) ?? pair.First(n => n.Key == "Mouse1");
        var aim = pair.First(n => n.Key != fire.Key);
        if (fire.X == aim.X && fire.Y == aim.Y)
        {
            var scope = Nodes.Find(n => n.Disabled && n.Key == "Mouse2" && n.Layer == 0 && n.SourceId > 0 &&
                (n.X != fire.X || n.Y != fire.Y));
            aim = aim with { X = scope?.X ?? .88, Y = scope?.Y ?? .42 };
            if (aim.X == fire.X && aim.Y == fire.Y) aim = aim with { Y = .6 };
        }
        int i = Nodes.IndexOf(fire), j = Nodes.IndexOf(pair.First(n => n.Key != fire.Key));
        Nodes[i] = fire with { Key = rightFire ? "Mouse2" : "Mouse1", Fire = true };
        Nodes[j] = aim with { Key = rightFire ? "Mouse1" : "Mouse2", Fire = false, OneThumb = null };
        LeftWhileUnlocked = true;
        Fps = Fps with { PairedMouse = true, FireLock = true };
    }

    [System.Text.Json.Serialization.JsonIgnore]
    public Binding? SuggestedFire => Nodes.Find(n => n is { Disabled: false, Fire: true, Key: "Mouse2", Layer: 0 })
        ?? Nodes.Find(n => !n.Disabled && n is { Tool: "Tap", Key: "Mouse1", Layer: 0, SourceId: > 0 } &&
            Items[n.SourceId - 1].Type == "Pan")
        ?? Nodes.Find(n => n is { Disabled: false, Key: "Mouse2", Layer: 0, Tool: "Tap" });

    // A single undoable edit, including the camera anchor for a new, empty layout.
    public int PlaceFire(double x, double y)
    {
        string key = FireButton;
        CheckTrigger(key);
        if (x is not (>= 0 and <= 1) || y is not (>= 0 and <= 1))
            throw new InvalidDataException("Đặt nút bắn trong khung hình.");
        int index = Nodes.FindIndex(n => n.Key == key && n is { Layer: 0, Disabled: false, Fire: true });
        if (index < 0)
        {
            index = Nodes.FindIndex(n => n.Key == key && n is { Layer: 0, Disabled: false });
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

    // Layout preview: take deltas from the captured pointer, never its absolute position.
    // F1 uses the normal raw stream exclusively and leaves Look down after firing.
    public bool HoldingFire(string key) => latched.ContainsKey(key) && IsFire(key) &&
        (sharedOwners.ContainsKey(key) || groups.ContainsKey(key));
    public bool Steering => active.ContainsKey("WASD");
    public bool Looking => active.ContainsKey("Look");
    public bool Combat => Steering && Turning && (HoldingFire("Mouse2") || HoldingFire("Mouse1"));
    // Count a real fourth contact only. A modifier or a shared fire slot alone
    // must not move the shot into the scoped histogram.
    public bool ScopedCombat => adsButtons != 0 && Combat &&
        ((adsButtons & 1) != 0 && active.ContainsKey("Mouse1") ||
         (adsButtons & 2) != 0 && active.ContainsKey("Mouse2"));
    public bool LocksAim(string key) => key is "Mouse1" or "Mouse2" &&
        (HoldingFire(key) || layout.Fps.PairedMouse && latched.ContainsKey(key) && !IsFire(key));

    public void BeginFireDrag(string key, double x, double y)
    {
        if (dragFire != null || !HoldingFire(key) || Match("Look", 0) == null) return;
        dragFire = key;
        dragX = x;
        dragY = y;
    }
}
