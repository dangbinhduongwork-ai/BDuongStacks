using System.Text.Json.Serialization;

namespace BDuong;

public record EffectPeriod(bool Motion, double Seconds, int Samples, double Fps, int Skipped,
    Latency? Rtt, int Animations, bool Visible)
{
    public PcLoad? Pc { get; init; }
    public static EffectPeriod From(bool motion, double seconds, IEnumerable<Sample> samples, Latency? rtt, int animations, bool visible)
    {
        var values = samples.ToArray();
        return new(motion, seconds, values.Length, values.Length == 0 ? 0 : values.Average(s => s.Rendered),
            values.Sum(s => s.Skipped), rtt, animations, visible);
    }

    [JsonIgnore] public double InputRate => Fps + Skipped / (double)Math.Max(Samples, 1);
    [JsonIgnore]
    public bool Complete => Seconds is >= 7.9 and <= 9 && Samples is >= 5 and <= 7 &&
        double.IsFinite(Fps) && Fps >= 0 && Skipped >= 0 && Rtt?.ValidProbe == true &&
        (Motion ? Animations >= 12 : Animations == 0);
}

public record EffectsReport(string Model, string Texture, string Codec, int Cap, double Seconds, EffectPeriod[] Periods)
{
    public Guid RunId { get; init; }
    public int? BufferMs { get; init; }
    public bool PhysicalUsb { get; init; }
    public MeasurementContext? Environment { get; init; }
    public string? Decoder { get; init; }
    public int? P10On { get; init; }
    public int? P10Off { get; init; }
    public FramePacing? Pacing { get; init; }
    public Latency? Hwui { get; init; }
    public bool SamplesComplete => Periods is [{ Motion: false }, { Motion: true }, { Motion: true }, { Motion: false }] &&
        Periods.All(p => p.Complete) && !string.IsNullOrWhiteSpace(Texture) && Cap > 0;
    public double Mean(bool enabled) => Periods.Where(p => p.Motion == enabled).Average(p => p.Fps);
    public bool Completed => Issue() == null;
    string? Issue()
    {
        if (!SamplesComplete) return "Chưa đủ mẫu FPS, khứ hồi hoặc chuyển động để so sánh.";
        if (Periods.Any(p => !p.Visible)) return "Cửa sổ đo bị che, thu nhỏ hoặc đổi kích thước. Cần đo lại.";
        if (Periods.Any(p => p.InputRate < Math.Max(10, Cap * .35)))
            return "Cảnh ít thay đổi hoặc nguồn có FPS thấp. Chưa thể đánh giá hiệu ứng.";
        double input = Periods.Average(p => p.InputRate);
        if (Periods.Max(p => p.InputRate) - Periods.Min(p => p.InputRate) > Math.Max(3, input * .08))
            return "Tốc độ khung hình đầu vào thay đổi nhiều. Cần đo lại cùng một cảnh.";
        return null;
    }
    public string Assessment()
    {
        if (Issue() is { } reason) return reason;
        double margin = Math.Max(2, Mean(false) * .03);
        double first = Periods[1].Fps - Periods[0].Fps;
        double second = Periods[2].Fps - Periods[3].Fps;
        if (first < -margin && second < -margin)
            return "FPS hiển thị thấp hơn khi bật ở cả hai cặp. Đo lại để xác nhận.";
        return Math.Abs(first) <= margin && Math.Abs(second) <= margin
            ? "Chưa thấy chênh lệch rõ trong lần đo này."
            : "Hai cặp chưa cho thấy mức giảm nhất quán. Nên đo lại.";
    }

    public string Summary()
    {
        if (!SamplesComplete) return Assessment();
        string head = $"{Model} · {Texture} · {Codec.ToUpperInvariant()} · trần {Cap} FPS · {Seconds:0.#} giây";
        if (Environment != null) head += "\n" + Environment.Detail;
        if (BufferMs is int buffer) head += $" · đệm {buffer} ms";
        if (Decoder != null) head += " · " + Decoder;
        if (P10On != null && P10Off != null) head += $"\np10 theo giây · bật {P10On} FPS · tắt {P10Off} FPS";
        var lines = Periods.Select((p, i) => $"{i + 1}. {(p.Motion ? "Bật" : "Tắt")} · {p.Fps:0.#} FPS · bỏ {p.Skipped} · RTT {p.Rtt!.Median:0.00} ms · p95 {p.Rtt.P95:0.00} ms" + (p.Pc == null ? "" : $" · {p.Pc.Summary()}"));
        string delta = Completed ? $"Bật trừ tắt {Mean(true) - Mean(false):+0.0;-0.0;0.0} FPS · " : "";
        return head + "\n" + string.Join("\n", lines) + "\n" + delta + Assessment();
    }
}
