using System.Text.RegularExpressions;
namespace BDuong;

public record Options
{
    public int Fps { get; init; } // 0 = adaptive
    public int Size { get; init; } // 0 = adaptive, -1 = native
    public int Mbps { get; init; }
    public string Codec { get; init; } = "h264";
    public bool Audio { get; init; } = true;
    public bool Hardware { get; init; } = true;
    public bool ScreenOff { get; init; }
    public bool Record { get; init; }
    public bool Stretch { get; init; }
    public int Glass { get; init; } = 31;
    public bool Mapped { get; init; } = true;
    public bool Uhid { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UseOverlay => Mapped && !Uhid;
    public int Learned { get; init; }
}

public record Plan(int Fps, int Size, int Mbps, string Codec, bool Audio, bool Hardware)
{
    public static Plan Pick(Phone p, Options o)
    {
        bool limited = p.RamMb is > 0 and < 3600 || p.Api is > 0 and < 29;
        var fps = p.Hz switch { 0 => 120, >= 119 => 120, >= 89 => 90, >= 59 => 60, _ => 30 };
        if (limited) fps = Math.Min(fps, 60);
        if (p.BatteryC >= 43) fps = Math.Min(fps, 60);
        if (o.Learned is 30 or 45 or 60 or 90) fps = Math.Min(fps, o.Learned);
        if (o.Fps is 30 or 45 or 60 or 90 or 120 or 144 or 165 or 240) fps = o.Fps;
        int size = o.Size switch { -1 => 0, 960 or 1280 or 1600 or 1920 or 2560 or 3840 => o.Size, _ => limited ? 1280 : 1920 };
        int rate = fps switch { <= 45 => 10, <= 60 => 18, <= 90 => 25, _ => 40 };
        if (size is > 0 and <= 1280) rate /= 2;
        if (size >= 2560 || size == 0 && Math.Max(p.Width, p.Height) >= 2560) rate *= 2;
        return new(fps, size, o.Mbps is >= 3 and <= 150 ? o.Mbps : rate,
            o.Codec is "h265" or "av1" ? o.Codec : "h264", o.Audio && p.Api >= 30, o.Hardware);
    }

    public Plan Lower(Options o) => this with
    {
        Fps = Fps switch { > 90 => 90, > 60 => 60, > 45 => 45, _ => 30 },
        Size = o.Size == 0 && Fps <= 90 ? 1280 : Size,
        Mbps = o.Mbps == 0 ? Math.Max(5, Mbps * 2 / 3) : Mbps
    };

    public string[] Arguments(string serial, Options o, string? record)
    {
        List<string> args = [$"--serial={serial}", "--window-title=BDuongStacks", "--print-fps",
            "--no-clipboard-autosync", $"--max-fps={Fps}", $"--video-codec={Codec}",
            $"--video-bit-rate={Mbps}M", Hardware ? "--hwdec=auto" : "--hwdec=disabled"];
        if (o.Uhid) args.AddRange(["--keyboard=uhid", "--mouse=uhid"]);
        if (Size > 0) args.Add($"--max-size={Size}");
        if (!Audio) args.Add("--no-audio");
        if (o.ScreenOff) args.Add("--turn-screen-off");
        if (o.Stretch) args.AddRange(["--render-fit=stretched", "--no-window-aspect-ratio-lock"]);
        if (record != null) args.Add("--record=" + record);
        return args.ToArray();
    }
}

public record Sample(int Rendered, int Skipped)
{
    public static Sample? Parse(string line)
    {
        var m = Regex.Match(line, @"\b(\d+) fps\b(?: \(\+(\d+) frames skipped\))?");
        return m.Success ? new(int.Parse(m.Groups[1].Value), int.TryParse(m.Groups[2].Value, out int s) ? s : 0) : null;
    }
}

public class MonitorPolicy
{
    int bad, hot, stable;
    public bool CanRecover => stable >= 90;
    public void Reset() => bad = hot = stable = 0;
    public string? Observe(Sample sample, double temp, TimeSpan elapsed, int cap)
    {
        // Static content produces few frames. Low FPS by itself is never evidence of overload.
        int total = sample.Rendered + sample.Skipped;
        bad = total >= 20 && sample.Skipped >= total * .10 ? bad + 1 : 0;
        hot = temp >= 44 ? hot + 1 : 0;
        // Retry at most once per session and only with sustained motion and thermal headroom.
        stable = sample.Rendered >= cap * .85 && sample.Skipped <= total * .02 && temp is > 0 and < 40 ? stable + 1 : 0;
        if (elapsed.TotalSeconds < 30 || cap <= 30) return null;
        if (hot >= 15 && cap > 60) return "Nhiệt độ pin cao";
        return bad >= 8 ? "Bỏ khung hình kéo dài" : null;
    }
}
