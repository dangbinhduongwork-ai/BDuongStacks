namespace BDuong;

// Immutable per session. Never deserialize an edition from a profile or an imported map.
public sealed class Entitlements
{
    public static Entitlements Free { get; } = new(false);
    public static Entitlements ProPreview { get; } = new(true);
    Entitlements(bool pro) => Pro = pro;
    public bool Pro { get; }
    public int MaxFps => Pro ? 240 : 60;
    public int MaxSize => Pro ? 3840 : 1280;
    public int MaxMaps => Pro ? 128 : 2;
    public int MaxNodes => Pro ? 64 : 15;
    public int MaxPointsPerKey => Pro ? 10 : 2;

    // Keep Auto adaptive on slow devices and retain lower manual settings. These
    // limits apply to the session copy and cannot be restored from saved JSON.
    public Options Video(Options requested)
    {
        if (Pro) return requested;
        return requested with
        {
            Fps = requested.Fps switch { 0 or 30 or 45 => requested.Fps, _ => MaxFps },
            AutoCeiling = MaxFps,
            Size = requested.Size == 960 ? 960 : MaxSize,
            Preset = VideoPreset.Auto, SmartFps = false, UseHistory = false, Suggestion = null
        };
    }

    public void RequireSpace(int count, int adding)
    {
        if (count < 0 || adding < 0 || count > MaxMaps - adding)
            throw new InvalidDataException($"Mỗi hồ sơ có tối đa {MaxMaps} bộ phím. Hãy sao lưu trước khi dọn bớt.");
    }

    public string? Restriction(Layout map)
    {
        if (map.Nodes.Count > MaxNodes) return $"Tối đa {MaxNodes} nút mỗi bộ phím.";
        if (Pro) return null; // Layout.Validate enforces the engine limits.
        if (map.Nodes.Where(n => !n.Disabled).GroupBy(n => (n.Layer, n.Key)).Any(g => g.Count() > MaxPointsPerKey))
            return $"Free cho phép {MaxPointsPerKey} điểm chạm cùng phím trong mỗi lớp.";
        if (map.Fps.Vertical != null || map.Fps.MatchAspect || map.Fps.LearnRate || map.Fps.LearnWorker ||
            map.Fps.RightScale != 1 || map.Fps.FireScale != 1 || map.Fps.ScopedFireScale != 1 || map.Fps.AdsMs != 0)
            return "Hệ số ngắm, bắn, bù X và học nhịp chuột cần Pro. Free vẫn chỉnh được X và Y cơ bản.";
        return null;
    }

    public void RequireLayout(Layout map)
    {
        if (Restriction(map) is { } reason) throw new InvalidDataException(reason);
    }

    public void RequireImport(SchemeFile source)
    {
        if (!Pro && source.IsBlueStacks)
            throw new InvalidDataException("Nhập CFG BlueStacks cần Pro. Bạn có thể nhập JSON BDuongStacks.");
    }

    public void AddCopies(Preferences prefs, IReadOnlyList<(string Name, Layout Map, bool Selected)> chosen)
    {
        RequireSpace(prefs.Maps.Count, chosen.Count);
        foreach (var item in chosen) RequireLayout(item.Map);
        SchemeFile.AddCopies(prefs, chosen);
    }
}
