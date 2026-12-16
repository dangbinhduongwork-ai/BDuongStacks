using BDuong;
using System.IO;
using System.Text.Json;

namespace BDuongStacks;

public partial class MainWindow
{
    static string StudyPreference => Path.Combine(DataDirectory, "extended-study.txt");
    bool Extended => ExtendedStudy.IsChecked == true;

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
    async Task RunStudy(Device d, Phone info, Options settings, EffectsReport? first, CancellationToken token)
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
        PerformanceStudy Snapshot() => new(info.Api, info.Hz, plan.Mbps, caps, [.. effects], [.. runs], info.BatteryC, temp);
        async Task<bool> Ready()
        {
            token.ThrowIfCancellationRequested();
            temp = await Battery(d, token);
            StoreResult("attempt-study.json", Snapshot());
            if (PerformanceStudy.Cool(temp)) return true;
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
                effects.Add(next);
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
            var video = await Diagnostics.Run(d, info, settings with { Fps = cap, Mbps = plan.Mbps }, token);
            token.ThrowIfCancellationRequested();
            runs.Add(new(video, temp));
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
    }
}
