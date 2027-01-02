using System.Text.RegularExpressions;
namespace BDuong;

public record Options
{
    public int Fps { get; init; } // 0 = adaptive
    public bool UsbFast { get; init; }
    public WifiMode WifiMode { get; init; }
    public bool WifiAimAuto { get; init; }
    internal bool WifiActive { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UsesWifiProfile => WifiActive && Wireless;
    public bool FastCable(Device? device) => UsbFast && device is { Online:true, UsbCandidate:true, Wireless:false }
        && !Record && UseOverlay && FpsGame && Preset==VideoPreset.Auto &&
        (Suggestion==null || Suggestion.FromFastCable);
    public Options ForPlayback(Device? device) => ForPlay(device).ForSharpPlayback();
    // Apply only to a throwaway playback copy. Explicit resolution, codec,
    // FPS and bitrate remain authoritative, including native resolution (-1).
    public Options ForPlay(Device? device)
    {
        var session = ForTransport(device);
        if (this.UseWifiMode(device)) return session.ProjectWifi();
        return !FastCable(device) ? session : session with
        {
            Integrated=true, Hardware=true, Competition=true, VideoBuffer=0, Preset=VideoPreset.FpsPerformance
        };
    }
    internal bool Wireless { get; init; }
    public WifiMemory[]? WifiHistory { get; init; }
    // Learned in saved profiles is a USB ceiling. Clear it only on the
    // throwaway wireless copy, before the session applies its own caps.
    public Options ForTransport(Device? device) => device?.Wireless==true
        ? this with { Wireless=true, Learned=0 }
        : this with { Wireless=false };
    public bool UseHistory { get; init; } = true;
    public bool WifiPlayHistory { get; init; }
    public bool GpuPlayHistory { get; init; }
    public bool AllowJournal(bool wifi,bool sharp) => !Record && (wifi ? WifiPlayHistory : UseHistory) &&
        (!sharp || GpuPlayHistory);
    public bool SmartFps { get; init; }
    public bool LimitDisplay { get; init; }
    public VideoPreset Preset { get; init; }
    public bool Integrated { get; init; }
    public bool SuperSharp { get; init; }
    public string? SharpAdapter { get; init; }
    public SharpColor ColorGrade { get; init; }
    // Override only the launch copy. Stored decoder and window preferences remain the baseline.
    public Options ForSharpPlayback() => SuperSharp && UseOverlay && !Record
        ? this with { Integrated = true, Hardware = true } : this;
    public bool ProtectSharp { get; init; } = true;
    public bool SharpLite { get; init; }
    public bool CleanEdges { get; init; }
    public bool SharpUpscale { get; init; } = true;
    public int SharpStrength { get; init; } = 20;
    public Options ResetSharp() => this with
    {
        SuperSharp = false, SharpAdapter = null, SharpStrength = 20, ColorGrade = default, ProtectSharp = true,
        SharpUpscale = true, SharpLite=false, CleanEdges=false
    };
    [System.Text.Json.Serialization.JsonIgnore]
    public int SharpLevel => Math.Clamp(SharpStrength, 1, 100);
    public int VideoBuffer { get; init; }
    public bool MinimalHud { get; init; }
    public bool Competition { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int MonitorHz { get; init; }
    public bool FpsGame { get; init; } = true;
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
    public bool PhoneCursor { get; init; } = true;
    [System.Text.Json.Serialization.JsonIgnore]
    public bool UseOverlay => Mapped && !Uhid;
    [System.Text.Json.Serialization.JsonIgnore]
    public Suggestion? Suggestion { get; init; }
    public int Learned { get; init; }
    public Options ForgetPerformance(bool wifi) =>
        wifi ? this with { WifiHistory=null } : this with { Learned=0 };
}

public record Plan(int Fps, int Size, int Mbps, string Codec, bool Audio, bool Hardware)
{
    public static Plan Pick(Phone p, Options o)
    {
        bool limited = p.RamMb is > 0 and < 3600 || p.Api is > 0 and < 29;
        static int Tier(int hz) => DisplayRate.Nominal(hz) switch { >= 120 => 120, >= 90 => 90, >= 60 => 60, >= 45 => 45, _ => 30 };
        var fps = p.AutoHz == 0 ? 120 : Tier(p.AutoHz);
        if (o.LimitDisplay && o.MonitorHz > 0)
            fps = Math.Min(fps, Tier(o.MonitorHz));
        if (limited || o.Preset == VideoPreset.Light) fps = Math.Min(fps, 60);
        if (o.Preset is VideoPreset.Quality or VideoPreset.FpsBalanced) fps = Math.Min(fps, 90);
        if (p.BatteryC >= 43) fps = Math.Min(fps, 60);
        if (o.Suggestion != null) fps = Math.Min(fps, o.Suggestion.Fps);
        if (o.Learned is 30 or 45 or 60 or 90) fps = Math.Min(fps, o.Learned);
        if (o.Fps is 30 or 45 or 60 or 90 or 120 or 144 or 165 or 240) fps = o.Fps;
        bool highRate = o.FpsGame && fps >= 90;
        int wanted = o.Size == 0 && o.Suggestion != null ? o.Suggestion.Size : o.Size;
        int bound = VideoPolicy.Size(o.Preset);
        if (o.Size == 0 && bound > 0)
        {
            if (limited) bound = Math.Min(bound, 1280);
            wanted = wanted > 0 ? Math.Min(wanted, bound) : bound;
        }
        int size = wanted switch { -1 => 0, 960 or 1280 or 1600 or 1920 or 2560 or 3840 => wanted, _ => limited ? 1280 : highRate ? 1600 : 1920 };
        int rate = fps switch { <= 45 => 10, <= 60 => 18, <= 90 => 25, _ => 40 };
        if (highRate && size == 1600) rate = fps <= 90 ? 20 : 30;
        if (size is > 0 and <= 1280) rate /= 2;
        if (size >= 2560 || size == 0 && Math.Max(p.Width, p.Height) >= 2560) rate *= 2;
        if (o.Size == 0 && o.Preset != VideoPreset.Auto) rate = VideoPolicy.Bitrate(o.Preset, size, fps, rate);
        if (o.Suggestion is { } tuned && (!VideoPolicy.FpsProfile(o.Preset) || tuned.FromFastCable) &&
            (o.Size == 0 || o.Size == tuned.Size) && (bound == 0 || size == tuned.Size) && fps <= tuned.Fps)
            rate = Math.Max(5, tuned.Mbps * fps / tuned.Fps);
        // Reduce network demand before sacrificing FPS. Never replace a measured
        // profile, chosen bitrate, recording target or explicit resolution.
        if (o.Wireless && highRate && !o.Record && o is { Preset: VideoPreset.Auto, Size: 0, Mbps: 0, Suggestion: null })
            rate = Math.Min(rate, fps <= 90 ? 16 : 20);
        return WifiProfiles.Start(new(fps, size, o.Mbps is >= 3 and <= 150 ? o.Mbps : rate,
            o.Codec is "h265" or "av1" ? o.Codec : "h264", o.Audio && p.Api >= 30, o.Hardware), o, limited || p.BatteryC >= 43);
    }

    // Retry the software path within the active plan, including learned and manual limits.
    // A zero size on Plan means native, so the retry still needs a maximum dimension.
    public Plan StartupFallback() => new(Math.Min(Fps, 60), Size == 0 ? 1280 : Math.Min(Size, 1280),
        Math.Min(Mbps, 10), "h264", false, false);

    // Change only one video tier at a time. The caller owns the restart and the learned cap.
    public Plan UnderLoad(Phone phone, Options o, bool heat)
    {
        var reduced = Reduce(phone, o, heat);
        // A lower resolution must never increase transport or change the active decoder path.
        return reduced with
        {
            Mbps = o.Mbps == 0 ? Math.Min(Mbps, reduced.Mbps) : reduced.Mbps,
            Codec = Codec, Hardware = Hardware
        };
    }

    Plan Reduce(Phone phone, Options o, bool heat)
    {
        if (o.Fps != 0 || o.Record) return this;
        if (heat && o.UsesWifiProfile && WifiGuide.Eligible(o))
        {
            var safe = WifiProfiles.Cool(this, o);
            if (safe != this) return safe;
        }
        if ((o.FpsGame || VideoPolicy.FpsProfile(o.Preset)) && Fps > 60)
        {
            if (heat) return Pick(phone, o with { Fps = 60, Size = o.Size == 0 ? (Size == 960 ? 960 : 1280) : o.Size });
            bool protectRate = VideoPolicy.LowDelay(o.Preset) || o is { FpsGame: true, SmartFps: true, Preset: VideoPreset.Auto };
            if (protectRate && o.Size == 0 && Size == 1280 && Math.Max(phone.Width, phone.Height) > 960)
                return Pick(phone, o with { Fps = Fps, Size = 960, Mbps = o.Mbps > 0 ? o.Mbps : Math.Max(5, Mbps * 3 / 4) });
            if (o.Size == 0 && Size > 1280 && Math.Max(phone.Width, phone.Height) > 1280 && VideoPolicy.FpsProfile(o.Preset))
            {
                int width = Size > 1600 && Math.Max(phone.Width, phone.Height) > 1600 ? 1600 : 1280;
                return this with { Size = width, Mbps = o.Mbps > 0 ? o.Mbps : Math.Max(8, Mbps * width / Size) };
            }
            if (o.Size == 0 && Size > 1280 && Math.Max(phone.Width, phone.Height) > 1280)
                return Pick(phone, o with { Fps = Fps, Size = 1280 });
        }
        return Lower(o);
    }

    public Plan Recover(Phone phone, Options o)
    {
        var next = Increase(phone, o);
        if (next.Fps <= Fps) return this;
        // When recovering a high-rate plan, avoid jumping from a reduced stream
        // straight back to its initial bitrate at the same pixel count.
        int limit = (int)Math.Ceiling((double)Mbps * next.Fps / Fps);
        return next with
        {
            Codec = Codec, Hardware = Hardware,
            Mbps = o.Mbps == 0 && (o.SmartFps || VideoPolicy.LowDelay(o.Preset))
                ? Math.Min(next.Mbps, limit) : next.Mbps
        };
    }

    Plan Increase(Phone phone, Options o)
    {
        if (o.Fps != 0 || o.Record) return this;
        int upper = Pick(phone, o with { Learned = 0 }).Fps;
        if (upper <= Fps) return this;
        int higher = Fps switch { 30 => 45, 45 => 60, 60 => 90, _ => 120 };
        if (VideoPolicy.FpsProfile(o.Preset) && o.Size == 0)
        {
            int fps = Math.Min(higher, upper);
            var candidate = Pick(phone, o with { Fps = fps });
            int width = Math.Min(candidate.Size, Size);
            return candidate with { Size = width, Mbps = o.Mbps > 0 ? o.Mbps : Math.Max(8, candidate.Mbps * width / candidate.Size) };
        }
        int size = o.FpsGame && o.Size == 0 && Size is 960 or 1280 ? Size : o.Size;
        return Pick(phone, o with { Fps = Math.Min(higher, upper), Size = size });
    }

    public Options ForTrial(Options settings, int cap) =>
        settings with { Fps = cap, Size = Size == 0 ? -1 : Size, Mbps = Mbps };

    public Plan Lower(Options o) => this with
    {
        Fps = Fps switch { > 90 => 90, > 60 => 60, > 45 => 45, _ => 30 },
        Size = o.Size == 0 && Fps <= 90 && Size != 960 ? 1280 : Size,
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
    // A missed reading must not silently keep an old cool battery eligible
    // for upgrades. Never let expiry mask a previously observed heat risk.
    public static double CurrentTemperature(double last,double at,double now) =>
        last is >0 and <100 && now-at is >=0 and <=20 ? last : 0;
    int bad, hot, stable, strained;
    readonly StreamWindow pressure = new();
    TimeSpan lastSample;
    TimeSpan stableSince;
    public bool CanRecover => stable >= 90 && lastSample - stableSince >= TimeSpan.FromSeconds(89);
    public bool ThermalLimit => hot >= 15;
    public bool DeferRestart(bool game, bool busy, int cap) =>
        game && busy && !(ThermalLimit && cap > 60);
    TimeSpan pauseUntil;
    // Keep short gaps between shots in the same engagement. Still require a fresh reason
    // to change video after the grace period. High temperature bypasses the delay.
    public bool DeferRestart(bool game, bool busy, int cap, TimeSpan elapsed)
    {
        if (game && busy) pauseUntil = elapsed + TimeSpan.FromSeconds(3);
        return DeferRestart(game, busy || elapsed < pauseUntil, cap);
    }
    public void Reset()
    {
        hot = 0;
        ResetMotion();
    }
    void ResetMotion()
    {
        bad = stable = strained = 0;
        pressure.Reset();
    }
    public string? Observe(Sample sample, double temp, TimeSpan elapsed, int cap, bool probing = false, bool lowDelay = false, PcLoad? load = null,
        double? temperatureAt = null)
    {
        // Static content produces few frames. Low FPS by itself is never evidence of overload.
        // Silence between reports breaks a streak, even if the last visible frame was overloaded.
        var interval = elapsed - lastSample;
        if (interval < TimeSpan.Zero || interval > TimeSpan.FromSeconds(5)) Reset();
        // scrcpy reports once per second. When the UI drains a queue, only the
        // latest sample starts a new performance streak. Keep heat protection.
        else if (interval < TimeSpan.FromMilliseconds(500)) ResetMotion();
        lastSample = elapsed;
        int total = sample.Rendered + sample.Skipped;
        bad = !probing && total >= 20 && sample.Skipped >= total * .10 ? bad + 1 : 0;
        strained = lowDelay && !probing && total >= 20 && sample.Skipped >= total * .05 &&
            load is { Cpu: >= 80 } or { Gpu: >= 90 } ? strained + 1 : 0;
        hot = temp >= 44 ? hot + 1 : 0;
        // Sustained motion only. Static scenes, measurement overhead and timestamp gaps
        // invalidate the window. Never downgrade on an isolated dip in rendered FPS.
        if (probing || !lowDelay || total < Math.Max(20, cap * .6)) pressure.Reset();
        var recent = !probing && lowDelay && total >= Math.Max(20, cap * .6)
            ? pressure.Add(elapsed.TotalSeconds, sample, load) : null;
        // Require a new stretch of stable motion for each recovery step.
        if (stable == 0) stableSince = elapsed;
        if (temperatureAt.HasValue) temp=CurrentTemperature(temp,temperatureAt.Value,elapsed.TotalSeconds);
        stable = !probing && load is not ({ Cpu: >= 80 } or { Gpu: >= 90 }) &&
            sample.Rendered >= cap * .85 && sample.Skipped <= total * .02 && temp is > 0 and < 40 ? stable + 1 : 0;
        if (elapsed.TotalSeconds < 30 || cap <= 30) return null;
        if (ThermalLimit && cap > 60) return "Nhiệt độ pin cao";
        if (strained >= 12) return "Tải PC cao và bỏ từ 5% khung liên tiếp";
        if (bad >= 8) return "Bỏ khung hình kéo dài";
        if (recent is { Samples: >= 20, LongestBurst: >= 2, BusySamples: >= 6, Loss: >= 3 } &&
            recent.P10 < cap * .85 && sample.Skipped >= total * .05 && load is { Cpu: >= 80 } or { Gpu: >= 90 })
            return "Khung hình sụt theo đợt khi PC tải cao";
        return null;
    }
}
