namespace BDuong;

public record Latency(int Count, double Median, double P95)
{
    public double? P99 { get; init; }
    [System.Text.Json.Serialization.JsonIgnore]
    public bool ValidProbe => Count == 31 && double.IsFinite(Median) && Median >= 0 && double.IsFinite(P95) && P95 >= Median;
    public static Latency? Measure(IEnumerable<double> times)
    {
        var values = times.Where(x => double.IsFinite(x) && x >= 0).Order().ToArray();
        return FromSorted(values);
    }
    internal static Latency? FromSorted(ReadOnlySpan<double> values)
    {
        int n = values.Length;
        return n == 0 ? null : new(n, (values[(n - 1) / 2] + values[n / 2]) / 2, values[(int)Math.Ceiling(n * .95) - 1])
        { P99 = n >= 100 ? values[(int)Math.Ceiling(n * .99) - 1] : null };
    }
    public override string ToString() => $"p50 {Median:0.00} ms · p95 {P95:0.00} ms" +
        (P99 is double tail ? $" · p99 {tail:0.00} ms" : "") + $" · {Count} mẫu";
}

public sealed record MeasurementContext(int Api, int DisplayHz, double StartBatteryC, int RequestedMbps)
{
    public int CurrentHz { get; init; }
    public string? Connection { get; init; }
    public int? BufferMs { get; init; }
    public static MeasurementContext From(Phone phone, Plan plan, Device device, int bufferMs) =>
        From(phone,plan) with
        {
            Connection=device.Wireless ? "Wi-Fi" : device.Emulator ? "Giả lập" : "USB",
            BufferMs=bufferMs
        };
    public static MeasurementContext From(Phone phone, Plan plan) =>
        new(phone.Api, phone.Hz, phone.BatteryC, plan.Mbps) { CurrentHz=phone.CurrentHz };
    public string Detail => (Connection is { } link ? $"{link} · " : "") +
        (BufferMs is int buffer ? $"đệm {buffer} ms · " : "") + $"API {Api} · {new DisplayRate(CurrentHz,DisplayHz).Label} · yêu cầu {RequestedMbps} Mbps" +
        (StartBatteryC > 0 ? $" · pin lúc đầu {StartBatteryC:0.#} °C" : "");
}

public record Benchmark(string Model, string Texture, string Codec, int Cap, double Seconds,
    int Samples, double? MeanFps, int Skipped, Latency? Transport, bool? Finished = null)
{
    public Guid RunId { get; init; }
    public bool PhysicalUsb { get; init; }
    public MeasurementContext? Environment { get; init; }
    public FramePacing? Pacing { get; init; }
    public Latency? Hwui { get; init; }
    public PcLoad? Pc { get; init; }
    public int? P10Fps { get; init; }
    public string? Decoder { get; init; }
    public bool EnoughFrames => Seconds >= 13 && Samples >= 10 && MeanFps is >= 0 && !string.IsNullOrEmpty(Texture) && Texture != "—";
    public bool EnoughEchoes => Transport?.ValidProbe == true;
    public bool Completed => Finished != false && EnoughFrames && EnoughEchoes;
    public static string[] Encoders(string text) =>
        [.. System.Text.RegularExpressions.Regex.Matches(text, @"--video-codec=(h264|h265|av1)(?=\s|$)")
            .Select(m => m.Groups[1].Value).Distinct()];

    public static Benchmark From(Device device, Plan plan, string texture, TimeSpan duration,
        IEnumerable<Sample> frames, Latency? transport, bool complete)
    {
        var values = frames.ToArray();
        return new(device.Model == device.Serial ? "Android" : device.Model, texture, plan.Codec, plan.Fps, duration.TotalSeconds,
            values.Length, values.Length == 0 ? null : values.Average(v => v.Rendered),
            values.Sum(v => v.Skipped), transport, complete)
        {
            // Lower tenth percentile of scrcpy's per-second samples, not per-frame timings.
            P10Fps = values.Length < 10 ? null : values.Select(v => v.Rendered).Order().ElementAt((values.Length - 1) / 10)
        };
    }

    public string Summary()
    {
        string fps = MeanFps.HasValue ? $"{MeanFps:0.#} FPS · bỏ {Skipped} khung" : "Chưa đo được FPS";
        if (P10Fps != null) fps += $" · p10 {P10Fps} FPS";
        if (!string.IsNullOrEmpty(Decoder)) fps += " · " + Decoder;
        if (Environment != null) fps += "\n" + Environment.Detail;
        if (Pc != null) fps += "\n" + Pc.Summary();
        string latency = Transport?.ToString() ?? "không có dữ liệu";
        string state = Completed ? "" : !EnoughFrames ? "Chưa đủ mẫu FPS · " : !EnoughEchoes ? "Thiếu mẫu khứ hồi ADB · " : "Đã ngắt · ";
        return $"{state}{Model} · {Seconds:0.#} giây · {Texture} · {Codec.ToUpperInvariant()} · trần {Cap} FPS\n" +
            $"{fps} · {Samples} mẫu\nKhứ hồi ADB · {latency}";
    }
}
