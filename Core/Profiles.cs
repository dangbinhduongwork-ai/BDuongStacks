using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BDuong;

public sealed class Profiles(string folder)
{
    public static string Key(string serial) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(serial)))[..20];
    string PathFor(string serial) => Path.Combine(folder, Key(serial) + ".json");
    public bool Exists(string id) => File.Exists(PathFor(id));
    public Preferences Load(string serial)
    {
        var path = PathFor(serial);
        if (!File.Exists(path)) return new();
        try
        {
            var data = JsonSerializer.Deserialize<Preferences>(File.ReadAllText(path)) ?? throw new JsonException();
            if (data.Options == null || data.Maps == null || data.Maps.Count == 0 || data.Maps.Values.Any(l => l == null)) throw new JsonException();
            foreach (var map in data.Maps.Values) Layout.Read(map.Export());
            if (!data.Maps.ContainsKey(data.Selected)) data.Selected = data.Maps.Keys.First();
            return data;
        }
        catch (Exception e) when (e is JsonException or InvalidDataException or ArgumentException)
        {
            File.Copy(path, path + "." + DateTime.UtcNow.Ticks + ".bak");
            return new();
        }
    }
    public void Save(string serial, Preferences data)
    {
        Directory.CreateDirectory(folder);
        string target = PathFor(serial);
        string tmp = target + "." + Guid.NewGuid() + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(data));
        File.Move(tmp, target, true);
    }
}

public sealed class Preferences
{
    public Options Options { get; set; } = new();
    public string Selected { get; set; } = "Mặc định";
    public Dictionary<string, Layout> Maps { get; set; } = new() { ["Mặc định"] = new() };
    [System.Text.Json.Serialization.JsonIgnore]
    public Layout Active => Maps[Selected];
}

