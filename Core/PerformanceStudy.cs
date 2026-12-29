namespace BDuong;

public record TierRun(Benchmark Video, double BatteryC);

public record PerformanceStudy(int Api, int Hz, int Mbps, int[] Targets, EffectsReport[] Effects, TierRun[] Runs,
    double StartC, double EndC)
{
    public TierRun? SmallerFrame { get; init; }
    static (int Width, int Height) Dimensions(string texture)
    {
        var dimensions = texture.Split('x');
        if (dimensions.Length != 2 || !int.TryParse(dimensions[0], out int width) ||
            !int.TryParse(dimensions[1], out int height) || Math.Min(width, height) <= 0) return default;
        return (width, height);
    }

    public static int SmallerSize(string texture)
    {
        var (width, height) = Dimensions(texture);
        return new[] { 1920, 1600, 1280, 960 }.FirstOrDefault(size => size < Math.Max(width, height));
    }

    string SizeComparison()
    {
        if (SmallerFrame is not { } row) return "";
        var baseline = TuneReport.Reference(Runs);
        var sample = row.Video;
        var original = Runs.First(r => r.Video == baseline);
        var (width, height) = Dimensions(sample.Texture);
        var (oldWidth, oldHeight) = Dimensions(baseline.Texture);
        if (!Moving(sample) || !sample.PhysicalUsb || !baseline.PhysicalUsb || RunId == Guid.Empty ||
            sample.RunId != RunId || baseline.RunId != RunId || sample.Cap != baseline.Cap ||
            sample.Model != baseline.Model || sample.Codec != baseline.Codec || string.IsNullOrWhiteSpace(sample.Decoder) ||
            sample.Decoder != baseline.Decoder || SmallerSize(baseline.Texture) <= 0 ||
            Math.Max(width, height) != SmallerSize(baseline.Texture) || Math.Min(width, height) <= 0 ||
            (width > height) != (oldWidth > oldHeight) || sample.Environment?.RequestedMbps != Mbps ||
            baseline.Environment?.RequestedMbps != Mbps ||
            sample.Texture == baseline.Texture || Math.Abs(row.BatteryC - original.BatteryC) > 3 ||
            !Cool(row.BatteryC) || Math.Abs(sample.Seconds - baseline.Seconds) > 2 ||
            Math.Abs(sample.Samples - baseline.Samples) > 2 || sample.P10Fps == null || baseline.P10Fps == null)
            return "\nLượt giảm độ phân giải chưa đủ điều kiện so sánh.";
        return $"\nCùng trần {sample.Cap} FPS · {baseline.Texture} → {sample.Texture} · p10 {baseline.P10Fps} → {sample.P10Fps} FPS · bỏ {baseline.Skipped} → {sample.Skipped} khung.";
    }

    public Guid RunId { get; init; }
    public static int[] Levels(Phone phone, Options options)
    {
        if (phone.Hz < 59 || !Cool(phone.BatteryC)) return [];
        int max = Plan.Pick(phone, options with { Fps = 0 }).Fps;
        if (options.Fps > 0) max = Math.Min(max, options.Fps);
        return [.. new[] { 60, 90, 120 }.Where(f => f <= max)];
    }
    public static bool Cool(double c) => c is > 0 and < 43;
    public static bool Moving(Benchmark video) => video.Completed && video.MeanFps is double fps &&
        fps + (double)video.Skipped / video.Samples >= Math.Max(10, video.Cap * .35) && !video.Texture.Contains('/');
    public bool Completed => Cool(StartC) && Cool(EndC) && Targets.Length > 0 &&
        Targets.SequenceEqual(Runs.Select(r => r.Video.Cap)) &&
        Runs.All(r => Cool(r.BatteryC) && Moving(r.Video) && r.Video.Texture == Runs[0].Video.Texture &&
            r.Video.Model == Runs[0].Video.Model && r.Video.Codec == Runs[0].Video.Codec) &&
        (Effects.Length == 0 || Effects.Length == 3 && Effects.All(e => e.Completed && e.Cap == Effects[0].Cap &&
            e.Texture == Runs[0].Video.Texture && e.Model == Runs[0].Video.Model && e.Codec == Runs[0].Video.Codec));

    // Store only the outcome alongside the matching profile. An isolated bad pair,
    // different source cadence or unstable USB echo cannot disable motion.
    public bool MotionCost(Plan plan, Benchmark reference)
    {
        if (!Completed || Effects.Length != 3 || RunId == Guid.Empty || reference.RunId != RunId ||
            !reference.PhysicalUsb || string.IsNullOrWhiteSpace(reference.Decoder) || reference.Cap != plan.Fps ||
            reference.Codec != plan.Codec || plan.Mbps != Mbps || !TuneReport.Stable(reference)) return false;
        return Effects.All(e =>
        {
            if (!e.PhysicalUsb || e.RunId != RunId || e.Cap != plan.Fps || e.Decoder != reference.Decoder ||
                e.Texture != reference.Texture || e.Model != reference.Model || e.Codec != reference.Codec ||
                e.Environment is not { } env || env.Api != Api || env.DisplayHz != Hz || env.RequestedMbps != Mbps ||
                !Cool(env.StartBatteryC) || e.Periods.Any(p => PlayPolicy.Unsteady(p.Rtt))) return false;
            double min = Math.Max(2, .03 * e.Mean(false));
            return e.P10Off - e.P10On > min && e.Periods[0].Fps - e.Periods[1].Fps > min &&
                e.Periods[3].Fps - e.Periods[2].Fps > min &&
                e.Periods.Max(p => p.InputRate) - e.Periods.Min(p => p.InputRate) < min;
        });
    }

    public string Summary()
    {
        if (!Completed) return "Đợt đo chuyên sâu chưa đủ dữ liệu cùng cấu hình.";
        var rows = Runs.Select(r => $"Trần {r.Video.Cap} · {r.Video.MeanFps:0.#} FPS · p10 {r.Video.P10Fps} · {r.Video.Texture} · {r.BatteryC:0.#} °C · bỏ {r.Video.Skipped} · " +
            $"ADB {r.Video.Transport!.Median:0.00} ms · p95 {r.Video.Transport.P95:0.00} ms");
        string delta = Effects.Length == 3 ? "\nBật trừ tắt qua 3 lần (FPS) · " +
            string.Join("  /  ", Effects.Select(e => (e.Mean(true) - e.Mean(false)).ToString("+0.0;-0.0;0.0"))) : "";
        return $"Đo chuyên sâu · {Runs[0].Video.Model} · {new DisplayRate(Runs[0].Video.Environment?.CurrentHz??0,Hz).Label} · {Mbps} Mbps · pin {StartC:0.#} → {EndC:0.#} °C\n" +
            string.Join("\n", rows) + delta + SizeComparison();
    }
}
