using System.Text.RegularExpressions;

namespace BDuong;

public record Device(string Serial, string Model, string State)
{
    public bool Online => State == "device";
    public bool Emulator => Serial.StartsWith("emulator-", StringComparison.OrdinalIgnoreCase);
    public bool UsbCandidate => !Emulator && !Serial.Contains(':') &&
        !Serial.Contains("_adb-tls-connect", StringComparison.OrdinalIgnoreCase);
    public bool Wireless => !Emulator && !UsbCandidate;
    public string Hint => State switch
    {
        "device" => Emulator ? "Giả lập" : UsbCandidate ? "USB · ADB" : "Wi-Fi · ADB",
        "unauthorized" when Wireless => "Chưa cấp quyền · ghép đôi lại qua Wi-Fi",
        "offline" when Wireless => "Wi-Fi ngoại tuyến · kiểm tra cổng gỡ lỗi",
        "unauthorized" => "Mở khóa điện thoại và cho phép gỡ lỗi USB",
        "offline" => "Ngoại tuyến · kiểm tra cáp và quyền USB",
        _ => State
    };
    public override string ToString() => $"{(Model == Serial ? Emulator ? "Giả lập" : "Android" : Model)}  ·  {Hint}";

    public static List<Device> Parse(string text)
    {
        var devices = new List<Device>();
        foreach (string line in text.Split('\n'))
        {
            var parts = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2 || parts[1] is not ("device" or "offline" or "unauthorized" or "recovery" or "bootloader")) continue;
            var model = parts.FirstOrDefault(s => s.StartsWith("model:"))?[6..].Replace('_', ' ');
            devices.Add(new(parts[0], model ?? parts[0], parts[1]));
        }
        return devices.OrderByDescending(d => d.Online).ToList();
    }
}

public record Phone(int Api, int Width, int Height, int Hz, int RamMb, double BatteryC)
{
    public int CurrentHz { get; init; }
    // Only when Android draws a picture of another size than the panel itself.
    [System.Text.Json.Serialization.JsonIgnore]
    public (int Width, int Height)? Panel { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public DisplayRate Display => new(CurrentHz,Hz);
    [System.Text.Json.Serialization.JsonIgnore]
    public int AutoHz => CurrentHz is >=24 and <=360 ? Hz>0 ? Math.Min(Hz,CurrentHz) : CurrentHz : Hz;
    public static double Temperature(string text) =>
        int.TryParse(Regex.Match(text, @"(?m)^\s*temperature:\s*(-?\d+)").Groups[1].Value, out var t)
        && t is > 0 and < 900 ? t / 10d : 0;

    public static Phone Parse(string sdk, string size, string display, string memory, string battery)
    {
        int.TryParse(sdk.Trim(), out var api);
        // Physical first, then Override when there is one.
        var sizes = Regex.Matches(size, @"(?i)(?:Physical|Override) size:\s*(\d+)x(\d+)")
            .Select(m => (Width: int.Parse(m.Groups[1].Value), Height: int.Parse(m.Groups[2].Value))).ToArray();
        var (w, h) = sizes.LastOrDefault();
        var rates = DisplayRate.Parse(display);
        int.TryParse(Regex.Match(memory, @"MemTotal:\s*(\d+)").Groups[1].Value, out var kb);
        return new(api, w, h, rates.Maximum, kb / 1024, Temperature(battery))
        {
            CurrentHz = rates.Current,
            Panel = sizes.FirstOrDefault() is { Width: > 0, Height: > 0 } panel && panel != (w, h) ? panel : null
        };
    }

    public (int W, int H) Oriented(int textureW, int textureH)
    {
        if (Width <= 0 || Height <= 0) return (0, 0);
        return (textureW > textureH) != (Width > Height) ? (Height, Width) : (Width, Height);
    }
}
