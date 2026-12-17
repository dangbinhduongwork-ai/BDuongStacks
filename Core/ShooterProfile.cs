namespace BDuong;

public static class ShooterProfile
{
    // Work entirely on a copy. Never overwrite the source layout or its game links.
    public static Layout Create(Layout source)
    {
        var map = Layout.Read(source.Export());
        if (!map.Has("WASD"))
            throw new InvalidDataException("Thêm D-pad cho cần di chuyển trong Bộ phím trước khi tối ưu.");
        var fire = map.Nodes.Find(b => b is { Fire: true, Disabled: false, Layer: 0, Key: "Mouse2" });
        if (fire == null)
        {
            var point = map.Nodes.Find(b => b is { Fire: true, Disabled: false, Layer: 0 }) ?? map.SuggestedFire
                ?? map.Nodes.Find(b => b is { Key: "Mouse1", Layer: 0, Together: false } && Layout.HeldPoint(b));
            if (point == null)
                throw new InvalidDataException("Chưa biết vị trí bắn. Trong Bộ phím, đặt Nút bắn lên nút trong game.");
            int conflict = map.Nodes.FindIndex(b => b is { Key: "Mouse2", Disabled: false, Layer: 0 } &&
                (b.X != point.X || b.Y != point.Y));
            if (conflict >= 0)
            {
                // An imported single tap may be a scope. Preserve it as an inactive
                // CFG point on this new copy only. Never replace a user-defined gesture.
                var other = map.Nodes[conflict];
                if (other is not { SourceId: > 0, Together: false } || !Layout.HeldPoint(other) ||
                    point.SourceId <= 0 || map.Items[point.SourceId - 1].Type != "Pan")
                    throw new InvalidDataException("Chuột phải đã gán vị trí khác. Chọn đúng điểm và bật Nút bắn trong Bộ phím trước.");
                map.Resolve(conflict, "off");
            }
            map.PlaceFire(point.X, point.Y);
        }
        else if (!map.Has("Look")) map.PlaceFire(fire.X, fire.Y);
        map.Fps = map.Fps.ForShooter();
        map.CheckBindings();
        var engine = new TouchEngine(map, static _ => { });
        if (!engine.CameraArea.Usable)
            throw new InvalidDataException("Vùng lia chồng lên cần hoặc nút bắn. Đặt lại vùng lia trong Bộ phím.");
        return map;
    }

    public static string Apply(Preferences prefs)
    {
        if (prefs.Options.Record) throw new InvalidDataException("Tắt ghi MKV trước khi bật tối ưu FPS.");
        var map = Create(prefs.Active);
        string json = map.Export();
        string? existing = prefs.Maps.FirstOrDefault(pair => pair.Value.Export() == json).Key;
        if (existing == null)
        {
            if (prefs.Maps.Count >= 128) throw new InvalidDataException("Đã đủ 128 bộ phím. Hãy dọn bớt trước khi tạo bản FPS.");
            string name = prefs.Selected + " · FPS";
            existing = name;
            for (int i = 2; prefs.Maps.ContainsKey(existing); i++) existing = name + " " + i;
            prefs.Maps.Add(existing, map);
        }
        prefs.Selected = existing;
        prefs.Options = prefs.Options with
        {
            FpsGame = true, SmartFps = true, UseHistory = true, Uhid = false, Mapped = true,
            Fps = 0, Size = 0, Mbps = 0, VideoBuffer = 0, Preset = VideoPreset.Auto
        };
        return existing;
    }
}
