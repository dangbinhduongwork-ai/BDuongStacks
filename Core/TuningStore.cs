using System.Text.Json;

namespace BDuong;

// Keep both identifiers out of the saved report and the directory listing.
public sealed class TuningStore(string root)
{
    string Folder(string serial) => Path.Combine(root, Profiles.Key(serial));
    string PathFor(string serial, string? package) =>
        Path.Combine(Folder(serial), package == null ? "device.json" : Profiles.Key(package) + ".json");

    public bool HasDevice(string serial) => Directory.Exists(Folder(serial));

    public TuningProfile? Read(string serial, string? package, Phone phone)
    {
        if (package != null && !ForegroundApp.Valid(package)) return null;
        string file = PathFor(serial, package);
        try
        {
            if (!File.Exists(file) || new FileInfo(file).Length > 65536) return null;
            var profile = JsonSerializer.Deserialize<TuningProfile>(File.ReadAllText(file));
            if (profile?.Report == null || !Enum.IsDefined(profile.Mode) ||
                !profile.Report.Matches(phone)) return null;
            return profile;
        }
        catch (Exception e) when (e is IOException or JsonException or UnauthorizedAccessException) { return null; }
    }

    public TuningProfile? Resolve(string serial, string? package, Phone phone) =>
        (package == null ? null : Read(serial, package, phone)) ?? Read(serial, null, phone);

    public void Save(string serial, string? package, TuningProfile profile)
    {
        if (package != null && !ForegroundApp.Valid(package)) throw new ArgumentException(nameof(package));
        if (!Enum.IsDefined(profile.Mode) || !profile.Report.Matches(profile.Report.Device))
            throw new InvalidDataException("Cấu hình đo chưa hợp lệ.");
        Directory.CreateDirectory(Folder(serial));
        string file = PathFor(serial, package), temp = file + "." + Guid.NewGuid() + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(profile));
            File.Move(temp, file, true);
        }
        finally { File.Delete(temp); }
    }
}
