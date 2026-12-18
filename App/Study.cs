using BDuong;
using System.IO;
using System.Text.Json;

namespace BDuongStacks;

public partial class MainWindow
{
    static string StudyPreference => Path.Combine(DataDirectory, "extended-study.txt");
    bool Extended => ProductBuild.Access.Pro && ExtendedStudy.IsChecked == true;

    void LoadStudy()
    {
        StudyResult.Text = "";
        if (!Extended) return;
        string file = Path.Combine(DataDirectory, "last-study.json");
        if (!File.Exists(file)) return;
        try
        {
            if (JsonSerializer.Deserialize<PerformanceStudy>(File.ReadAllText(file)) is { Completed: true } previous)
                StudyResult.Text = $"{File.GetLastWriteTime(file):dd/MM HH:mm} · {previous.Summary()}";
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException or NullReferenceException or ArgumentException)
        { StudyResult.Text = "Chưa đọc được đợt đo chuyên sâu gần nhất."; }
    }

    static async Task<double> Battery(Device d, CancellationToken token)
    {
        try { return Phone.Temperature(await Android.Adb(token, "-s", d.Serial, "shell", "dumpsys", "battery")); }
        catch (Exception e) when (e is IOException or TimeoutException) { return 0; }
    }

    // Compare each cap at the same requested bitrate. Never change saved preferences.
    async Task RunStudy(Device d, Phone info, Options settings, EffectsReport? first, string? package, Guid runId, CancellationToken token)
    {
        int[] caps = PerformanceStudy.Levels(info, settings);
        if (caps.Length == 0)
        {
            StudyResult.Text = "Bỏ qua đo thêm. Cần biết tần số màn hình, trần từ 60 FPS và nhiệt độ pin dưới 43 °C.";
            return;
        }
        var plan = Plan.Pick(info, settings);
        List<EffectsReport> effects = first == null ? [] : [first];
        List<TierRun> runs = [];
        double temp = info.BatteryC;
        PerformanceStudy Snapshot() => new(info.Api, info.Hz, plan.Mbps, caps, [.. effects], [.. runs], info.BatteryC, temp) { RunId = runId };
        async Task<bool> Ready()
        {
            token.ThrowIfCancellationRequested();
            temp = await Battery(d, token);
            StoreResult("attempt-study.json", Snapshot());
            if (PerformanceStudy.Cool(temp))
            {
                if (await GameTuning.Focus(d, token) == package) return true;
                StudyResult.Text = "Ứng dụng trên Android đã thay đổi hoặc mất tiêu điểm. Đã giữ cấu hình cũ.";
                return false;
            }
            StudyResult.Text = "Đã dừng đo thêm. Pin từ 43 °C hoặc chưa đọc được nhiệt độ.";
            return false;
        }
        if (first != null)
        {
            for (int pass = 2; pass <= 3; pass++)
            {
                if (!await Ready()) return;
                StudyResult.Text = $"So sánh chuyển động lần {pass}/3 · Giữ nguyên cảnh và để cửa sổ đo ở trước.";
                var next = await EffectsProbe.Run(d, info, settings, token);
                effects.Add(next with { RunId = runId, PhysicalUsb = true });
                if (!next.Completed || next.Texture != first.Texture)
                {
                    StoreResult("attempt-study.json", Snapshot());
                    StudyResult.Text = next.Completed ? "Đã dừng vì kích thước hình thay đổi." : next.Assessment();
                    return;
                }
            }
        }
        foreach (int cap in caps)
        {
            if (!await Ready()) return;
            StudyResult.Text = $"Đo trần {cap} FPS · {runs.Count + 1}/{caps.Length} · {temp:0.#} °C · Giữ cùng một cảnh chuyển động.";
            var video = await Diagnostics.Run(d, info, plan.ForTrial(settings, cap), token);
            token.ThrowIfCancellationRequested();
            runs.Add(new(video with { RunId = runId, PhysicalUsb = true }, temp));
            if (!PerformanceStudy.Moving(video) || video.Texture != runs[0].Video.Texture ||
                first != null && video.Texture != first.Texture)
            {
                StoreResult("attempt-study.json", Snapshot());
                StudyResult.Text = "Đã dừng đo thêm do thiếu mẫu, ít chuyển động hoặc thay đổi chiều ảnh.\n" + video.Summary();
                return;
            }
        }
        if (!await Ready()) return;
        var study = Snapshot();
        if (study.Completed) StoreResult("last-study.json", study);
        StudyResult.Text = study.Summary();
        if (!study.Completed) return;

        var reference = TuneReport.Reference(study.Runs);
        StudyResult.Text = study.Summary() + "\nĐang đọc danh sách bộ mã hóa…";
        var advertised = await Diagnostics.Encoders(d, token);
        var options = plan.ForTrial(settings, reference.Cap);
        int smaller = PerformanceStudy.SmallerSize(reference.Texture);
        if (smaller > 0 && settings.Size == 0)
        {
            if (!await Ready()) return;
            double start = temp;
            StudyResult.Text = $"Thử cạnh dài {smaller} px ở cùng trần {reference.Cap} FPS và {plan.Mbps} Mbps. Giữ nguyên cảnh.";
            var reduced = await Diagnostics.Run(d, info, options with { Size = smaller }, token);
            if (!await Ready()) return;
            study = study with { EndC = temp, SmallerFrame = new(reduced with { RunId = runId, PhysicalUsb = true }, start) };
            StoreResult("last-study.json", study);
        }
        List<CodecTry> alternatives = [];
        DecodeTrial? decode = null;
        bool motionCost = study.MotionCost(plan, reference);
        TuneReport Report() => new(DateTimeOffset.UtcNow, info, plan with { Audio = false }, study.Runs, [.. alternatives])
        { RunId = runId, Advertised = advertised, EndC = temp, Decode = decode, MotionCost = motionCost };
        foreach (var codec in Codecs.Where(c => c != reference.Codec && (advertised.Length == 0 || advertised.Contains(c))))
        {
            if (!await Ready()) return;
            StudyResult.Text = study.Summary() + $"\nThử {codec.ToUpperInvariant()} · trần {reference.Cap} FPS · {temp:0.#} °C · 15 giây";
            Benchmark? sample = null;
            try { sample = await Diagnostics.Run(d, info, options with { Codec = codec }, token); }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            catch (Exception ex) when (ex is IOException or TimeoutException) { }
            token.ThrowIfCancellationRequested();
            if (sample != null) sample = sample with { RunId = runId, PhysicalUsb = true };
            alternatives.Add(new(codec, sample, temp));
            StoreResult("attempt-tuning.json", Report());
        }
        if (!await Ready()) return;
        token.ThrowIfCancellationRequested();
        StudyResult.Text = study.Summary() + $"\nĐối chiếu giải mã {(settings.Hardware ? "CPU" : "GPU tự chọn")} · {reference.Cap} FPS · 15 giây.";
        Benchmark? other = null;
        double beforeDecode = temp;
        try { other = await Diagnostics.Run(d, info, options with { Hardware = !settings.Hardware }, token); }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        catch (Exception ex) when (ex is IOException or TimeoutException) { }
        token.ThrowIfCancellationRequested();
        decode = new(other == null ? null : other with { RunId = runId, PhysicalUsb = true }, beforeDecode);
        if (!await Ready()) return;
        var result = Report();
        StudyResult.Text = study.Summary();
        if (!result.Matches(info))
        {
            StudyResult.Text += "\nChưa đủ dữ liệu màn hình để lưu gợi ý.";
            return;
        }
        StoreResult("last-tuning.json", result);
        var old = GameTuning.Store.Resolve(d.Serial, package, info);
        var suggested = result.Propose(old, package != null);
        // Never displace working settings with an inconclusive or interrupted measurement.
        if (TuneReport.Stable(result.Baseline)) GameTuning.Store.Save(d.Serial, package, suggested);
        else StudyResult.Text += "\nChưa có mức ổn định với codec hiện tại. Giữ nguyên cấu hình đã lưu.";
        PresentTuning(package, suggested);
    }
}
