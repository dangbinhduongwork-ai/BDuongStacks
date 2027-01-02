namespace BDuong;

public sealed record ShooterBackup(string Selected, Options Options)
{
    public bool? AppliedSmartFps { get; init; }
}

public static class ShooterProfile
{
    // Work entirely on a copy. Never overwrite the source layout or its game links.
    public static Layout Create(Layout source)
    {
        var map = Layout.Read(source.Export());
        if (!map.Has("WASD"))
            throw new InvalidDataException("Thêm D-pad cho cần di chuyển trong Bộ phím trước khi tối ưu.");
        var fire = map.Nodes.Find(b => b is { Fire: true, Disabled: false, Layer: 0 } && b.Key == map.FireButton);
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

    public static Layout Prepare(Layout source)
    {
        var map = Create(source);
        bool rightFire = map.FireButton == "Mouse2";
        string scopeKey = rightFire ? "Mouse1" : "Mouse2";
        if (!map.Nodes.Exists(b => !b.Disabled && b.Layer == 0 && b.Key == scopeKey))
        {
            // Let PairMouse recover the imported ADS position, or suggest a movable starting point.
            var shot = map.Nodes.First(b => b.Fire && !b.Disabled && b.Layer == 0 && b.Key == map.FireButton);
            map.PlaceTouch(scopeKey, shot.X, shot.Y);
        }
        map.PairMouse(rightFire);
        // Both temporary and saved FPS profiles start from the same controls.
        // Do not reset a calibrated CFG to the linear Competitive preset.
        if (source.Fps.PairedMouse)
            map.Fps = source.Fps with { FireLock = true, Worker = true };
        else map.Fps = map.Fps with { CompactLook = true };
        map.CheckBindings();
        return map;
    }

    // No socket or UI, and no injection into a live session.
    public static void Verify(Layout map, double aspect)
    {
        var engine = new TouchEngine(map, static _ => { }) { Aspect = aspect };
        engine.PreparePlayback();
        if (!engine.CameraArea.Usable) throw new InvalidDataException("Vùng lia quá hẹp. Tách các điểm bắn, ngắm và cần di chuyển.");
        engine.Key(map.Pad[0], true);
        engine.Key(map.Pad[3], true);
        engine.Key("Mouse2", true);
        engine.Key("Mouse1", true);
        engine.Look(.03, -.015, accelerated: true);
        // A dragged shot needs no camera finger of its own.
        int Fingers(int held) => held + (engine.ThumbOnShot ? 0 : 1);
        if (engine.Count != Fingers(3) || !engine.ScopedCombat)
            throw new InvalidDataException("Kiểm tra lại hai điểm giữ và D-pad trong Bộ phím.");
        engine.Key("Mouse2", false);
        engine.Look(-.04, .01, accelerated: true);
        if (engine.Count != Fingers(2) || !engine.LocksAim("Mouse1"))
            throw new InvalidDataException("Không giữ được camera khi nhả nút phải.");
        engine.Key("Mouse2", true);
        engine.Key(map.Pad[2], true);
        engine.Key(map.Pad[3], false);
        engine.Look(-.015, .02, accelerated: true, compact: map.Fps.CompactLook);
        if (engine.Count != Fingers(3) || !engine.ScopedCombat)
            throw new InvalidDataException("Mất điểm bắn hoặc ngắm khi đổi hướng di chuyển.");
        engine.Key("Mouse1", false);
        // Lifting a dragged shot leaves the camera to the next motion.
        engine.Look(.01, .01, accelerated: true);
        if (engine.Count != Fingers(2) || !engine.LocksAim("Mouse2") || !engine.Steering || !engine.Turning)
            throw new InvalidDataException("Không giữ được camera khi nhả nút trái.");
        engine.Release();
    }

    public static string Apply(Preferences prefs, Layout? draft = null, int cap = 0, double aspect = 16d / 9)
    {
        if (prefs.Options.Record) throw new InvalidDataException("Tắt ghi MKV trước khi bật tối ưu FPS.");
        if (cap is not (0 or 60 or 90 or 120)) throw new InvalidDataException("Trần FPS không hợp lệ.");
        var map = draft == null ? Prepare(prefs.Active) : Layout.Read(draft.Export());
        Verify(map, aspect);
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
        bool smart = cap == 0 && prefs.Options.UseHistory && prefs.Options.SmartFps;
        var backup = prefs.BeforeShooter ?? new ShooterBackup(prefs.Selected, prefs.Options);
        // Carry a manual edit (including the null marker from the UI) into the
        // undo target before another preset, possibly with a fixed cap, hides it.
        if (backup.AppliedSmartFps != prefs.Options.SmartFps)
            backup = backup with { Options = backup.Options with { SmartFps = prefs.Options.SmartFps } };
        prefs.BeforeShooter = backup with { AppliedSmartFps = smart };
        prefs.Selected = existing;
        prefs.Options = prefs.Options with
        {
            FpsGame = true, SmartFps = smart, Competition = true, MinimalHud = true, Uhid = false, Mapped = true,
            Fps = cap, Size = 0, Mbps = 0, VideoBuffer = 0, Preset = VideoPreset.Auto
        };
        return existing;
    }

    public static bool Restore(Preferences prefs)
    {
        if (prefs.BeforeShooter is not { Selected: not null, Options: { } old } saved ||
            !prefs.Maps.ContainsKey(saved.Selected)) return false;
        // History choices belong to the user. Only undo our own automatic FPS change.
        bool smart = saved.AppliedSmartFps == prefs.Options.SmartFps ? old.SmartFps : prefs.Options.SmartFps;
        prefs.Selected = saved.Selected;
        prefs.Options = prefs.Options with
        {
            FpsGame = old.FpsGame, SmartFps = smart && prefs.Options.UseHistory, Competition = old.Competition,
            MinimalHud = old.MinimalHud, Uhid = old.Uhid, Mapped = old.Mapped,
            Fps = old.Fps, Size = old.Size, Mbps = old.Mbps, VideoBuffer = old.VideoBuffer, Preset = old.Preset
        };
        prefs.BeforeShooter = null;
        return true;
    }
}
