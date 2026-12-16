using System.Text.Json.Serialization;

namespace BDuong;

public enum TuneMode { Off, Auto, Competitive, Balanced, Quality, Light }

public record CodecTry(string Codec, Benchmark? Video, double BatteryC);
public record Suggestion(int Fps, int Size, int Mbps);

public record TuneReport(DateTimeOffset Captured, Phone Device, Plan Tested, TierRun[] Levels, CodecTry[] Alternatives)
{
    public Guid RunId { get; init; }
    public string[] Advertised { get; init; } = [];
    public DecodeTrial? Decode { get; init; }
    public double EndC { get; init; }

    public static bool Stable(Benchmark b) =>
        PerformanceStudy.Moving(b) && b.P10Fps >= .80 * b.Cap && b.MeanFps >= .90 * b.Cap &&
        b.Skipped >= 0 && b.Skipped <= .02 * (b.MeanFps * b.Samples + b.Skipped);

    // Only compare encoders at one fixed cap. If no tier was steady, retry at the lowest tier.
    public static Benchmark Reference(TierRun[] levels) =>
        levels.Select(l => l.Video).Where(Stable).MaxBy(v => v.Cap) ?? levels[0].Video;
    [JsonIgnore] public Benchmark Baseline => Reference(Levels);
    public bool Comparable(CodecTry t) =>
        t.Video is { } v && v.RunId == RunId && v.Codec == t.Codec && t.Codec is "h264" or "h265" or "av1" &&
        v.Model == Baseline.Model && v.Texture == Baseline.Texture && v.Cap == Baseline.Cap &&
        PerformanceStudy.Cool(t.BatteryC) && PerformanceStudy.Moving(v);

    // Prefer the known working encoder on ties. ADB echo does not measure decode or touch latency.
    [JsonIgnore]
    public Benchmark? Best
    {
        get
        {
            var first = Baseline;
            var alt = Alternatives.Where(Comparable).Select(a => a.Video!).Where(Stable)
                .OrderByDescending(v => v.P10Fps).ThenBy(v => v.Skipped).ThenByDescending(v => v.MeanFps).FirstOrDefault();
            if (!Stable(first)) return alt;
            return alt != null && alt.P10Fps >= first.P10Fps + 4 && alt.MeanFps >= first.MeanFps && alt.Skipped <= first.Skipped
                ? alt : first;
        }
    }

    public bool Matches(Phone p)
    {
        if (Device == null || Tested == null || p.Width <= 0 || p.Height <= 0 ||
            !PerformanceStudy.Cool(Device.BatteryC) || !PerformanceStudy.Cool(EndC) ||
            p.Api != Device.Api || p.Width != Device.Width || p.Height != Device.Height || p.Hz != Device.Hz ||
            Tested.Codec is not ("h264" or "h265" or "av1") ||
            Tested.Size is not (0 or 960 or 1280 or 1600 or 1920 or 2560 or 3840) || Tested.Mbps is < 3 or > 150 ||
            Levels is not { Length: >= 1 and <= 3 } || Alternatives is not { Length: <= 2 } ||
            Alternatives.Any(t => t == null || t.Codec is not ("h264" or "h265" or "av1")) ||
            Levels.Any(t => t?.Video == null || t.Video.RunId != RunId || t.Video.Codec != Tested.Codec || t.Video.Cap is not (60 or 90 or 120) ||
                !PerformanceStudy.Cool(t.BatteryC) || !PerformanceStudy.Moving(t.Video) ||
                t.Video.Texture != Levels[0].Video.Texture || t.Video.Model != Levels[0].Video.Model)) return false;
        return true;
    }

    public string Summary()
    {
        var b = Baseline;
        static string Row(Benchmark v) =>
            $"{v.Codec.ToUpperInvariant()} · {v.Decoder ?? "chưa rõ giải mã"} · {v.MeanFps:0.#} FPS · p10 {v.P10Fps} · bỏ {v.Skipped} · ADB p95 {v.Transport!.P95:0.00} ms" + (v.Pc == null ? "" : $" · {v.Pc.Summary()}");
        var rows = Alternatives.Select(t => Comparable(t) ? Row(t.Video!) : $"{t.Codec.ToUpperInvariant()} · chưa đủ mẫu cùng cấu hình");
        string result = $"{Captured.LocalDateTime:dd/MM HH:mm} · {b.Model} · {Device.Hz} Hz · {b.Texture} · {Tested.Mbps} Mbps · trần {b.Cap} FPS";
        if (EndC > 0) result += $" · pin {Device.BatteryC:0.#} → {EndC:0.#} °C";
        result += "\n" + string.Join("\n", new[] { Row(b) }.Concat(rows));
        if (Decode != null) result += "\n" + Decode.Compare(b, Tested.Hardware);
        if (b.Transport!.P95 - b.Transport.Median > 5)
            result += "\nKhứ hồi ADB dao động trên 5 ms giữa trung vị và p95. Thử đo lại qua cổng USB trực tiếp.";
        return result;
    }

    public TuningProfile Propose(TuningProfile? prior, bool knownApp)
    {
        var mode = prior?.Mode ?? (knownApp ? TuneMode.Auto : TuneMode.Off);
        bool same = prior?.UseCodec == true && prior.Report.Best?.Codec == Best?.Codec && Best != null;
        return new(this, mode, same);
    }

    public Suggestion? Suggest(TuneMode mode, bool switchCodec)
    {
        if (mode == TuneMode.Off) return null;
        var source = switchCodec ? Best : Stable(Baseline) ? Baseline : null;
        if (source == null && mode != TuneMode.Light) return null;
        var fps = source?.Cap ?? 45;
        int panel = Math.Max(Device.Width, Device.Height);
        int Size(int target) => new[] { 2560, 1920, 1600, 1280, 960 }.FirstOrDefault(s => s <= target && s <= panel, 960);
        return mode switch
        {
            TuneMode.Auto => new(fps, Tested.Size == 0 ? -1 : Tested.Size, Tested.Mbps),
            TuneMode.Competitive => new(fps, Size(fps >= 90 ? 1600 : 1280), fps >= 120 ? 30 : fps >= 90 ? 20 : 18),
            TuneMode.Balanced => new(fps, Size(fps >= 120 ? 1600 : 1920), fps >= 120 ? 35 : fps >= 90 ? 30 : 25),
            TuneMode.Quality => new(fps, Size(2560), fps >= 120 ? 60 : fps >= 90 ? 50 : 35),
            TuneMode.Light => new(Math.Min(60, fps), Size(fps <= 45 ? 960 : 1280), fps <= 45 ? 8 : 10),
            _ => null
        };
    }
}

public record TuningProfile(TuneReport Report, TuneMode Mode, bool UseCodec = false)
{
    public Options Apply(Phone phone, Options current)
    {
        if (Mode == TuneMode.Off || current.Record || !Report.Matches(phone) ||
            current.Codec != Report.Tested.Codec || current.Hardware != Report.Tested.Hardware ||
            Report.Suggest(Mode, UseCodec) is not { } proposal) return current;
        return current with
        {
            Suggestion = proposal,
            Codec = UseCodec && Report.Best is { } winner ? winner.Codec : current.Codec
        };
    }
}
