using BDuong;
using System.IO;

namespace BDuongStacks;

public partial class MainWindow
{
    async Task CompareSharpening(Device d, Phone info, CancellationToken token, bool optimize)
    {
        ForgetProposal();
        var settings = prefs.Options.ForTransport(d) with { Hardware = true, Record = false, Audio = false, ScreenOff = false };
        var plan = Plan.Pick(info, settings);
        var trial = new VideoTrial(plan.Codec, true, VideoPolicy.Buffer(settings));
        var initial = await GameTuning.Focus(d, token);
        if (optimize && (initial == null || !ForegroundApp.Valid(initial)))
        {
            MeasureResult.Text = "Mở game trên Android rồi thử lại. Chưa xác định được ứng dụng.";
            return;
        }
        RenderReport?[] pacing = new RenderReport?[3];
        int? cost = null;
        string? adapter = null;
        bool scaled = false;
        double maxBattery = 0;
        if (initial != null && prefs.GameLooks.TryGetValue(initial, out var look)) settings = look.Apply(settings);
        var rows = new List<VideoReading>();
        string gpuNote = "";
        int viewport = 0;
        string header = $"{(d.Wireless ? "Wi-Fi" : "USB")} · trần {plan.Fps} FPS · {plan.Mbps} Mbps · 3 × 15 giây";
        for (int i = 0; i < 3; i++)
        {
            token.ThrowIfCancellationRequested();
            maxBattery = Math.Max(maxBattery,await Battery(d, token));
            if (maxBattery >= 43)
            {
                MeasureResult.Text = "Dừng thử độ nét vì nhiệt độ pin từ 43 °C. Đợi máy nguội rồi thử lại.";
                return;
            }
            using var sharp = SharpControl.Create(settings.SharpLevel) ?? throw new IOException("Không tạo được kênh GPU Super Sharp.");
            sharp.Adjust(settings with { SuperSharp = i == 1 }, true);
            string label = i == 1 ? $"Super Sharp {settings.SharpLevel}%" : "Hình gốc";
            MeasureResult.Text = header + $"\nLượt {i + 1}/3 · {label}. Giữ nguyên kích thước cửa sổ và cảnh chuyển động.";
            WindowCadence? cadence = null;
            var run = Diagnostics.Run(d, info, settings, token, trial, value => cadence = value, sharp);
            await sharp.SampleTrial(run);
            var sample = await run;
            token.ThrowIfCancellationRequested();
            if (initial != null && await GameTuning.Focus(d, token) != initial)
            {
                MeasureResult.Text = "Dừng thử độ nét vì ứng dụng trên điện thoại thay đổi hoặc kết nối gián đoạn.";
                return;
            }
            if (i == 1 ? sharp.Status is not (1 or 2) : sharp.Status != 3)
            {
                MeasureResult.Text = "Không xác nhận được bộ lọc. Cần GPU Direct3D 11 và video NV12 tương thích.";
                return;
            }
            var row = new VideoReading(trial, sample, cadence);
            if (sharp.Resized || sharp.Viewport == 0 || (viewport != 0 && viewport != sharp.Viewport))
            {
                MeasureResult.Text = "Kích thước chiếu thay đổi. Giữ nguyên cửa sổ cho cả ba lượt rồi thử lại.";
                return;
            }
            viewport = sharp.Viewport;
            if (i == 0) adapter = sharp.AdapterLuid;
            if (optimize && (adapter == null || sharp.AdapterLuid != adapter))
            {
                MeasureResult.Text = "Không xác nhận được cùng GPU qua các lượt đo. Kiểm tra lựa chọn GPU.";
                return;
            }
            pacing[i] = sharp.RenderStats(plan.Fps);
            if (i == 1)
            {
                gpuNote = SharpBudget.Guide(sharp.P95Us,plan.Fps);
                cost = sharp.P95Us;
                scaled = sharp.Status == 2;
            }
            StudyResult.Text += label + " · " + row.Summary() + (i == 1 && sharp.P95Us is int us ?
                $" · GPU p95 {us / 1000d:0.000} ms" : "") + "\n";
            if (sharp.RenderStats(plan.Fps) is { } timing) StudyResult.Text += timing.Label + "\n";
            rows.Add(row);
        }
        MeasureResult.Text = header + $" · {rows[0].Video.Model} · {rows[0].Video.Texture} → {viewport >>> 16}×{viewport & 65535} · {trial.Label} · nét {settings.SharpLevel}%\n" +
            VideoReading.SharpResult(rows[0], rows[1], rows[2]) +
            "\n" + gpuNote +
            "\nRTT đo khứ hồi ADB. Thời gian GPU chỉ tính shader. Độ trễ từ thao tác đến hình cần đo riêng. Đã giữ nguyên cài đặt.";
        StudioResult.Text = "Lần thử gần nhất · " + MeasureResult.Text;
        if (optimize && initial != null)
        {
            var mode = VideoReading.Recommend(rows[0],rows[1],rows[2],cost,scaled,pacing[0],pacing[1],pacing[2]);
            OfferOptimization(initial,settings,adapter,mode,rows[1],pacing[1]);
            if (maxBattery > 0) StudioResult.Text += $"\nNhiệt độ pin cao nhất trước các lượt đo {maxBattery:0.#} °C.";
        }
    }
}
