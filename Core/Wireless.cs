namespace BDuong;

// The pairing service and the normal TLS transport have separate ports and
// may have different instance names. Only verified local endpoints reach adb.
public sealed record WifiService(string Name, string Endpoint, bool Pairing)
{
    public string Serial => Name + "._adb-tls-connect._tcp";
    public override string ToString() => (Pairing ? "Ghép đôi   ·   " : "Kết nối   ·   ") + Endpoint;

    public static WifiService[] Parse(string text)
    {
        var services = new List<WifiService>();
        foreach (string line in text.Split('\n'))
        {
            var cols = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (cols.Length != 3 || cols[0].Length > 128 ||
                !cols[0].All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ||
                !LocalEndpoint.TryParse(cols[2], out var endpoint)) continue;
            string type = cols[1].TrimEnd('.');
            if (type is not ("_adb-tls-pairing._tcp" or "_adb-tls-connect._tcp")) continue;
            var row = new WifiService(cols[0], endpoint, type == "_adb-tls-pairing._tcp");
            if (!services.Contains(row)) services.Add(row);
            if (services.Count == 64) break;
        }
        return services.OrderByDescending(s => s.Pairing).ThenBy(s => s.Endpoint, StringComparer.Ordinal).ToArray();
    }

    public static bool ValidCode(string code) => code.Length == 6 && code.All(char.IsAsciiDigit);

    public static WifiService? Remembered(IEnumerable<WifiService> rows, string? fingerprint)
    {
        if (fingerprint == null) return null;
        var matches = rows.Where(s => !s.Pairing && Profiles.Key(s.Name) == fingerprint).Distinct().Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    public static WifiService? Partner(IEnumerable<WifiService> rows, string pairing)
    {
        if (!LocalEndpoint.TryParse(pairing, out var endpoint)) return null;
        string prefix = endpoint[..(endpoint.IndexOf(':') + 1)];
        var matches = rows.Where(s => !s.Pairing && s.Endpoint != endpoint &&
            s.Endpoint.StartsWith(prefix, StringComparison.Ordinal)).Take(2).ToArray();
        return matches.Length == 1 ? matches[0] : null;
    }

    public static Device? Online(IEnumerable<Device> devices, string endpoint, WifiService? service)
    {
        if (!LocalEndpoint.TryParse(endpoint, out var address)) return null;
        var direct = devices.FirstOrDefault(d => d.Online && d.Serial == address);
        if (direct != null || service is not { Pairing: false } || service.Endpoint != address) return direct;
        return devices.FirstOrDefault(d => d.Online && d.Serial.TrimEnd('.') == service.Serial);
    }
}
