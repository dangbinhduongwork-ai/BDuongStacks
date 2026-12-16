namespace BDuong;

public record DecodeTrial(Benchmark? Video, double BatteryC)
{
    public string Compare(Benchmark reference, bool hardware)
    {
        var alt = Video;
        if (alt == null || reference.RunId == Guid.Empty || alt.RunId != reference.RunId ||
            alt.Model != reference.Model || alt.Texture != reference.Texture || alt.Codec != reference.Codec ||
            alt.Cap != reference.Cap || !PerformanceStudy.Cool(BatteryC) ||
            !PerformanceStudy.Moving(reference) || !PerformanceStudy.Moving(alt))
            return "Chưa đủ hai lượt giải mã cùng cấu hình và mức chuyển động.";
        string Row(Benchmark b) => $"{b.Decoder ?? "không rõ"} · TB {b.MeanFps:0.#} FPS · p10 {b.P10Fps} · bỏ {b.Skipped}" +
            (b.Pc != null ? $" · {b.Pc.Summary()}" : "");
        var gpu = hardware ? reference : alt;
        var cpu = hardware ? alt : reference;
        string title = gpu.Decoder?.Equals("d3d11va", StringComparison.OrdinalIgnoreCase) == true &&
            !string.IsNullOrWhiteSpace(cpu.Decoder) && !string.Equals(cpu.Decoder, gpu.Decoder, StringComparison.OrdinalIgnoreCase) ?
            "Hai đường giải mã" : "Chưa xác nhận hai bộ giải mã khác nhau";
        return $"{title} · {reference.Codec.ToUpperInvariant()} · trần {reference.Cap} FPS\nGPU tự chọn · {Row(gpu)}\nCPU · {Row(cpu)}";
    }
}
