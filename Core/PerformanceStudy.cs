namespace BDuong;

public record TierRun(Benchmark Video, double BatteryC);

public record PerformanceStudy(int Api, int Hz, int Mbps, int[] Targets, EffectsReport[] Effects, TierRun[] Runs,
    double StartC, double EndC)
{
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

    public string Summary()
    {
        if (!Completed) return "Đợt đo chuyên sâu chưa đủ dữ liệu cùng cấu hình.";
        var rows = Runs.Select(r => $"Trần {r.Video.Cap} · {r.Video.MeanFps:0.#} FPS · bỏ {r.Video.Skipped} · " +
            $"ADB {r.Video.Transport!.Median:0.00} ms · p95 {r.Video.Transport.P95:0.00} ms");
        string delta = Effects.Length == 3 ? "\nBật trừ tắt qua 3 lần (FPS) · " +
            string.Join("  /  ", Effects.Select(e => (e.Mean(true) - e.Mean(false)).ToString("+0.0;-0.0;0.0"))) : "";
        return $"Đo chuyên sâu · {Runs[0].Video.Model} · {Hz} Hz · {Mbps} Mbps · pin {StartC:0.#} → {EndC:0.#} °C\n" +
            string.Join("\n", rows) + delta;
    }
}
