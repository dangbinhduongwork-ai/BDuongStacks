namespace BDuong;

public record Latency(int Count, double Median, double P95)
{
    public static Latency? Measure(IEnumerable<double> times)
    {
        var values = times.Where(x => double.IsFinite(x) && x >= 0).Order().ToArray();
        int n = values.Length;
        return n == 0 ? null : new(n, (values[(n - 1) / 2] + values[n / 2]) / 2, values[(int)Math.Ceiling(n * .95) - 1]);
    }
    public override string ToString() => $"{Median:0.00} ms trung vị · p95 {P95:0.00} ms · {Count} mẫu";
}

public record Benchmark(string Model, string Texture, string Codec, int Cap, double Seconds,
    int Samples, double? MeanFps, int Skipped, Latency? Transport, bool Completed)
{
    public static Benchmark From(Device device, Plan plan, string texture, TimeSpan duration,
        IEnumerable<Sample> frames, Latency? transport, bool complete)
    {
        var values = frames.ToArray();
        return new(device.Model == device.Serial ? "Android" : device.Model, texture, plan.Codec, plan.Fps, duration.TotalSeconds,
            values.Length, values.Length == 0 ? null : values.Average(v => v.Rendered),
            values.Sum(v => v.Skipped), transport, complete && duration.TotalSeconds >= 13 && values.Length >= 10);
    }

    public string Summary()
    {
        string fps = MeanFps.HasValue ? $"{MeanFps:0.#} FPS · bỏ {Skipped} khung" : "Chưa đo được FPS";
        string latency = Transport?.ToString() ?? "không có dữ liệu";
        string state = Completed ? "" : "Chưa đủ mẫu · ";
        return $"{state}{Model} · {Seconds:0.#} giây · {Texture} · {Codec.ToUpperInvariant()} · trần {Cap} FPS\n" +
            $"{fps} · {Samples} mẫu\nKhứ hồi ADB · {latency}";
    }
}
