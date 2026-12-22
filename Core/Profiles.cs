using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BDuong;

public sealed class Profiles(string folder)
{
    public static string Key(string serial) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serial)))[..20];
    string PathFor(string serial) => Path.Combine(folder, Key(serial) + ".json");
    public string? Warning { get; private set; }
    public bool Exists(string id) => File.Exists(PathFor(id)) || File.Exists(PathFor(id) + ".previous");

    static bool BadData(Exception e) => e is JsonException or InvalidDataException or ArgumentException or InvalidOperationException;

    // Keep a broken entry isolated. A damaged layout must never discard its siblings.
    static Preferences Parse(string text, List<string> issues, Preferences? previous = null)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (!root.TryGetProperty("Maps", out var maps) || maps.ValueKind != JsonValueKind.Object)
            throw new JsonException();
        var data = new Preferences { Maps = [] };
        foreach (var entry in maps.EnumerateObject())
        {
            try { data.Maps[entry.Name] = Layout.Read(entry.Value.GetRawText()); }
            catch (Exception e) when (BadData(e))
            {
                if (previous?.Maps.TryGetValue(entry.Name, out var old) == true)
                {
                    data.Maps[entry.Name] = old;
                    issues.Add("Đã phục hồi “" + entry.Name + "” từ bản trước.");
                }
                else issues.Add("Không đọc được bộ “" + entry.Name + "”.");
            }
        }
        if (data.Maps.Count == 0) throw new JsonException();
        if (root.TryGetProperty("Options", out var options))
        {
            try { data.Options = options.Deserialize<Options>() ?? new(); }
            catch (JsonException) { issues.Add("Đã đặt lại tùy chọn video bị lỗi."); }
        }
        if (root.TryGetProperty("BeforeShooter", out var backup))
        {
            try
            {
                if (backup.Deserialize<ShooterBackup>() is { Selected: not null, Options: not null } prior &&
                    data.Maps.ContainsKey(prior.Selected)) data.BeforeShooter = prior;
            }
            catch (JsonException) { issues.Add("Không đọc được mốc hoàn tác FPS."); }
        }
        if (root.TryGetProperty("GameLooks", out var looks) && looks.ValueKind == JsonValueKind.Object)
            foreach (var link in looks.EnumerateObject())
            {
                if (!ForegroundApp.Valid(link.Name) || data.GameLooks.Count >= 128) continue;
                try
                {
                    var look = link.Value.Deserialize<SharpLook>();
                    if (look.Strength > 0) data.GameLooks[link.Name] = look.Limited();
                }
                catch (JsonException) { issues.Add("Đã bỏ qua cấu hình màu bị lỗi."); }
            }
        if (root.TryGetProperty("AppMaps", out var links) && links.ValueKind == JsonValueKind.Object)
            foreach (var link in links.EnumerateObject())
                if (ForegroundApp.Valid(link.Name) && link.Value.ValueKind == JsonValueKind.String &&
                    link.Value.GetString() is string name && data.Maps.ContainsKey(name)) data.AppMaps[link.Name] = name;
        data.Selected = root.TryGetProperty("Selected", out var active) && active.ValueKind == JsonValueKind.String &&
            active.GetString() is string selected && data.Maps.ContainsKey(selected) ? selected : data.Maps.Keys.First();
        return data;
    }

    static void Archive(string path, string text)
    {
        string backup = path + "." + Key(text) + ".bak";
        if (!File.Exists(backup)) File.Copy(path, backup);
    }
    public Preferences? Previous(string serial)
    {
        string path = PathFor(serial) + ".previous";
        if (!File.Exists(path)) return null;
        try { return Parse(File.ReadAllText(path), []); }
        catch (Exception e) when (BadData(e)) { return null; }
    }

    public Preferences Load(string serial)
    {
        Warning = null;
        var path = PathFor(serial);
        var previous = Previous(serial);
        if (!File.Exists(path)) return previous ?? new();
        var text = File.ReadAllText(path);
        var issues = new List<string>();
        Preferences data;
        try { data = Parse(text, issues, previous); }
        catch (Exception e) when (BadData(e))
        {
            issues.Add(previous == null ? "Hồ sơ hỏng. Đang dùng mặc định." : "Hồ sơ hỏng. Đã dùng bản trước.");
            data = previous ?? new();
        }
        if (issues.Count > 0)
        {
            Warning = string.Join(" ", issues);
            try { Archive(path, text); Warning += " Đã giữ tệp lỗi dưới dạng .bak."; }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            { Warning += " Chưa thể sao lưu tệp lỗi."; }
        }
        return data;
    }

    public void Save(string serial, Preferences data)
    {
        if (data.Maps.Count == 0 || !data.Maps.ContainsKey(data.Selected))
            throw new InvalidDataException("Chọn một bộ phím hợp lệ.");
        foreach (var layout in data.Maps.Values) Layout.Validate(layout);
        string text = JsonSerializer.Serialize(data);
        Directory.CreateDirectory(folder);
        string target = PathFor(serial);
        bool rotate = false;
        if (File.Exists(target))
        {
            var old = File.ReadAllText(target);
            if (old == text) return;
            var issues = new List<string>();
            try
            {
                var saved = Parse(old, issues);
                rotate = issues.Count == 0 && (saved.Maps.Count != data.Maps.Count ||
                    saved.Maps.Any(p => !data.Maps.TryGetValue(p.Key, out var map) || map.Export() != p.Value.Export()) ||
                    saved.AppMaps.Count != data.AppMaps.Count || saved.AppMaps.Any(p => data.AppMaps.GetValueOrDefault(p.Key) != p.Value));
                if (issues.Count > 0) Archive(target, old);
            }
            catch (Exception e) when (BadData(e)) { Archive(target, old); }
        }
        string tmp = target + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(tmp, text);
            if (rotate) File.Replace(tmp, target, target + ".previous");
            else File.Move(tmp, target, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}

public sealed class Preferences
{
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Pinned { get; init; }
    public ShooterBackup? BeforeShooter { get; set; }
    public Options Options { get; set; } = new();
    public Dictionary<string, string> AppMaps { get; set; } = new();
    public Dictionary<string, SharpLook> GameLooks { get; set; } = new();
    public Options LookFor(string? package, bool wireless = false, GameFilter? tested = null)
    {
        if (package == null || !GameLooks.TryGetValue(package, out var look)) return Options;
        var settings = look.Apply(Options);
        return ((wireless ? tested : null) ?? look.Mode(wireless)) switch
        {
            GameFilter.Native => settings with { SharpUpscale = false },
            GameFilter.Upscale => settings with { SharpUpscale = true },
            GameFilter.Original => settings with { SuperSharp = false },
            _ => settings
        };
    }
    public void UpdateLinks(string name, string? replacement)
    {
        if (BeforeShooter?.Selected == name)
            BeforeShooter = replacement == null ? null : BeforeShooter with { Selected = replacement };
        foreach (string package in AppMaps.Where(p => p.Value == name).Select(p => p.Key).ToList())
        {
            if (replacement == null) AppMaps.Remove(package);
            else AppMaps[package] = replacement;
        }
    }
    public string Selected { get; set; } = "Mặc định";
    public Dictionary<string, Layout> Maps { get; set; } = new() { ["Mặc định"] = new() };
    [System.Text.Json.Serialization.JsonIgnore]
    public Layout Active => Maps[Selected];
}
