using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BDuong;

public sealed class Profiles(string folder)
{
    public static string Key(string serial) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serial)))[..20];
    string PathFor(string serial) => Path.Combine(folder, Key(serial) + ".json");
    public string? Warning { get; private set; }
    // File.Exists also returns false for access errors. Only genuine absence permits inheritance.
    static bool Present(string path)
    {
        try { File.GetAttributes(path); return true; }
        catch (Exception e) when (e is FileNotFoundException or DirectoryNotFoundException) { return false; }
    }
    public bool Exists(string id) => Present(PathFor(id)) || Present(PathFor(id) + ".previous") || Present(PathFor(id) + ".settings");
    readonly HashSet<string> unread = new();
    public Preferences Open(string id, string? fallback = null)
    {
        unread.Add(id);
        var source = id == "default" || Exists(id) ? id :
            fallback != null && Exists(fallback) ? fallback : "default";
        var data = Load(source);
        unread.Remove(id);
        return data;
    }

    static bool BadData(Exception e) => e is JsonException or InvalidDataException or ArgumentException or InvalidOperationException;

    // A checkpoint predates the user's last change. It is never proof of consent.
    static void SuspendHistory(Preferences data, List<string> issues)
    {
        data.Options = data.Options with { UseHistory=false, WifiPlayHistory=false, GpuPlayHistory=false, SmartFps=false };
        issues.Add("Không xác minh được lựa chọn mới nhất. Đã tắt lưu lịch sử USB, Wi-Fi, GPU và Smart FPS.");
    }

    // Keep a broken entry isolated. A damaged layout must never discard its siblings.
    static Preferences Parse(string text, List<string> issues, Func<Preferences?>? recover = null)
    {
        using var doc = JsonDocument.Parse(text);
        var root = doc.RootElement;
        if (!root.TryGetProperty("Maps", out var maps) || maps.ValueKind != JsonValueKind.Object)
            throw new JsonException();
        var data = new Preferences { Maps = [] };
        if (root.TryGetProperty(nameof(Preferences.SaveOrder),out var order) &&
            order.ValueKind==JsonValueKind.Number && order.TryGetInt64(out long n) && n>0 && n<=DateTime.MaxValue.Ticks)
            data.SaveOrder=n;
        foreach (var entry in maps.EnumerateObject())
        {
            try { data.Maps[entry.Name] = Layout.Read(entry.Value.GetRawText()); }
            catch (Exception e) when (BadData(e))
            {
                if (recover?.Invoke()?.Maps.TryGetValue(entry.Name, out var old) == true)
                {
                    data.Maps[entry.Name] = old;
                    issues.Add("Đã phục hồi “" + entry.Name + "” từ bản trước.");
                }
                else issues.Add("Không đọc được bộ “" + entry.Name + "”.");
            }
        }
        if (data.Maps.Count == 0) throw new JsonException();
        try
        {
            if (!root.TryGetProperty("Options", out var options) || options.ValueKind != JsonValueKind.Object)
                throw new JsonException();
            data.Options = options.Deserialize<Options>() ?? throw new JsonException();
            // Missing booleans in old profiles must never opt a player in by default.
            if (!options.TryGetProperty(nameof(Options.UseHistory), out _))
                SuspendHistory(data, issues);
        }
        catch (JsonException)
        {
            issues.Add("Đã đặt lại tùy chọn video bị lỗi.");
            SuspendHistory(data, issues);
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
        if (root.TryGetProperty("GameLooks", out var looks) && looks.ValueKind != JsonValueKind.Object)
        {
            // Never re-link deleted games from an older checkpoint on partial damage.
            issues.Add("Không đọc được cấu hình GPU theo game. Hãy kiểm tra lại liên kết.");
        }
        else if (looks.ValueKind == JsonValueKind.Object)
            foreach (var link in looks.EnumerateObject())
            {
                if (!ForegroundApp.Valid(link.Name) || data.GameLooks.Count >= 128) continue;
                try
                {
                    var look = link.Value.Deserialize<SharpLook>();
                    if (look.Strength > 0) data.GameLooks[link.Name] = look.Limited();
                    else issues.Add("Đã bỏ qua cấu hình màu thiếu độ nét.");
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
    public Preferences? Previous(string serial) => Backup(PathFor(serial) + ".previous");
    static Preferences? Backup(string path)
    {
        if (!Present(path)) return null;
        try
        {
            var issues=new List<string>();
            var copy=Parse(File.ReadAllText(path),issues);
            return issues.Count==0 ? copy : null;
        }
        catch (Exception e) when (BadData(e)) { return null; }
    }

    // Undo always uses .previous. Automatic repair needs the newest intact
    // snapshot, including its maps, even if the next edit only changed video.
    static Preferences? Latest(string path)
    {
        Preferences? best=null;
        DateTime bestTime=default;
        Exception? blocked=null;
        foreach (string file in new[] { path+".settings", path+".previous" })
        {
            try
            {
                if (Backup(file) is not { } candidate) continue;
                var time=File.GetLastWriteTimeUtc(file);
                if (best==null || candidate.SaveOrder>best.SaveOrder ||
                    candidate.SaveOrder==best.SaveOrder && time>bestTime)
                {
                    best=candidate;
                    bestTime=time;
                }
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { blocked=e; }
        }
        if (best==null && blocked!=null)
            throw new IOException("Chưa đọc được bản dự phòng. Hãy thử lại.",blocked);
        return best;
    }

    public Preferences Load(string serial)
    {
        Warning = null;
        var path = PathFor(serial);
        var checkpoint = new Lazy<Preferences?>(() => Latest(path));
        if (!Present(path))
        {
            var previous=checkpoint.Value;
            if (previous==null && !Present(path+".settings") && !Present(path+".previous")) return new();
            previous ??= new();
            var missing = new List<string> { "Thiếu hồ sơ chính. Đã dùng bản dự phòng." };
            SuspendHistory(previous, missing);
            Warning = string.Join(" ", missing);
            return previous;
        }
        var text = File.ReadAllText(path);
        var issues = new List<string>();
        Preferences data;
        try { data = Parse(text, issues, () => checkpoint.Value); }
        catch (Exception e) when (BadData(e))
        {
            var previous=checkpoint.Value;
            issues.Add(previous == null ? "Hồ sơ hỏng. Đang dùng mặc định." : "Hồ sơ hỏng. Đã dùng bản trước.");
            data = previous ?? new();
            SuspendHistory(data, issues);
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
        if (unread.Contains(serial)) throw new IOException("Cần đọc lại hồ sơ trước khi lưu.");
        if (data.Maps.Count == 0 || !data.Maps.ContainsKey(data.Selected))
            throw new InvalidDataException("Chọn một bộ phím hợp lệ.");
        foreach (var layout in data.Maps.Values) Layout.Validate(layout);
        long prior=data.SaveOrder;
        Directory.CreateDirectory(folder);
        string target = PathFor(serial);
        bool rotate = false;
        bool optionsChanged = false;
        if (Present(target))
        {
            var old = File.ReadAllText(target);
            if (old == JsonSerializer.Serialize(data)) return;
            var issues = new List<string>();
            try
            {
                var saved = Parse(old, issues);
                prior=Math.Max(prior,saved.SaveOrder);
                rotate = issues.Count == 0 && (saved.Maps.Count != data.Maps.Count ||
                    saved.Maps.Any(p => !data.Maps.TryGetValue(p.Key, out var map) || map.Export() != p.Value.Export()) ||
                    saved.AppMaps.Count != data.AppMaps.Count || saved.AppMaps.Any(p => data.AppMaps.GetValueOrDefault(p.Key) != p.Value));
                // SharpLook contains arrays. Comparing records would rotate the
                // backup on every reload, even if no filter or network changed.
                optionsChanged = issues.Count == 0 && !rotate && (saved.Options != data.Options ||
                    JsonSerializer.Serialize(saved.GameLooks) != JsonSerializer.Serialize(data.GameLooks));
                if (issues.Count > 0) Archive(target, old);
            }
            catch (Exception e) when (BadData(e)) { Archive(target, old); }
        }
        string tmp = target + "." + Guid.NewGuid() + ".tmp";
        try
        {
            data.SaveOrder=Math.Max(DateTime.UtcNow.Ticks,Math.Min(DateTime.MaxValue.Ticks,prior+1));
            File.WriteAllText(tmp, JsonSerializer.Serialize(data));
            if (rotate) File.Replace(tmp, target, target + ".previous");
            else if (optionsChanged) File.Replace(tmp, target, target + ".settings");
            else File.Move(tmp, target, true);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
}

public sealed class Preferences
{
    public long SaveOrder { get; internal set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Pinned { get; init; }
    public ShooterBackup? BeforeShooter { get; set; }
    public Options Options { get; set; } = new();
    public Dictionary<string, string> AppMaps { get; set; } = new();
    public Dictionary<string, SharpLook> GameLooks { get; set; } = new();
    // Keep the current preferences intact until the caller commits the change.
    public Preferences WithMapsFrom(Preferences previous)
    {
        var restored = (Preferences)MemberwiseClone();
        restored.Maps = previous.Maps;
        restored.Selected = previous.Selected;
        restored.AppMaps = previous.AppMaps;
        if (BeforeShooter is { } undo && !restored.Maps.ContainsKey(undo.Selected))
            restored.BeforeShooter = null;
        return restored;
    }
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
