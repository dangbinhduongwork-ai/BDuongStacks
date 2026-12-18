using BDuong;
using System.IO;

namespace BDuongStacks;

public partial class MainWindow
{
    async Task ComparePlayback(Device d, Phone info, CancellationToken token)
    {
        MeasureResult.Text = "Đang kiểm tra bộ mã hóa. Giữ nguyên cảnh chuyển động trên điện thoại.";
        var options = prefs.Options.ForTransport(d) with { Record = false, Audio = false, ScreenOff = false };
        var plan = Plan.Pick(info, options);
        var trials = VideoTrial.Sequence(plan, await Diagnostics.Encoders(d, token));
        var game = await GameTuning.Focus(d, token);
        List<VideoReading> readings = [];
        string header = $"{(d.Wireless ? "Wi-Fi" : "USB")} · trần {plan.Fps} FPS · {plan.Mbps} Mbps · mỗi lượt 15 giây";
        for (int i = 0; i < trials.Length; i++)
        {
            token.ThrowIfCancellationRequested();
            double temp = await Battery(d, token);
            if (temp >= 43)
            {
                MeasureResult.Text = "Dừng thử video vì nhiệt độ pin từ 43 °C. Đợi máy nguội rồi thử lại.";
                return;
            }
            var t = trials[i];
            MeasureResult.Text = header + $"\nLượt {i + 1}/{trials.Length} · {t.Label} · giữ nguyên cửa sổ và cảnh chuyển động.";
            WindowCadence? window = null;
            try
            {
                var sample = await Diagnostics.Run(d, info, options with { Codec = t.Codec, Hardware = t.Hardware },
                    token, t, cadence => window = cadence);
                token.ThrowIfCancellationRequested();
                if (game != null && await GameTuning.Focus(d, token) != game)
                {
                    MeasureResult.Text = "Đã đổi ứng dụng trên điện thoại hoặc mất kết nối. Dừng so sánh.";
                    return;
                }
                var row = new VideoReading(t, sample, window);
                readings.Add(row);
                StudyResult.Text += row.Summary() + "\n";
                if ((i == 0 || i == trials.Length - 1) && !row.Usable)
                {
                    MeasureResult.Text = "Lượt đối chứng chưa đủ dữ liệu. Giữ cảnh chuyển động và chọn trần phù hợp rồi thử lại.";
                    return;
                }
            }
            catch (Exception ex) when (i > 0 && i < trials.Length - 1 && ex is IOException or TimeoutException)
            {
                token.ThrowIfCancellationRequested();
                StudyResult.Text += t.Label + " · không đo được\n";
            }
        }
        var basis = readings[0].Video;
        var best = VideoReading.Suggest(readings);
        MeasureResult.Text = header + $" · {basis.Model} · {basis.Texture}\n" +
            (best == null ? "Chưa đủ bằng chứng để đổi cấu hình." : "Có thể thử trong Hình và tiếng · " + best.Label +
                (best.Buffer > 0 ? ". Thêm đệm có thể tăng trễ. Dùng cấu hình Tự động và trình chiếu tích hợp để chỉnh." : "")) +
            "\nĐã giữ nguyên cài đặt. p10 tính theo từng giây. RTT là khứ hồi ADB. Nhịp Windows có thể lặp khung.";
        Note("Đã so sánh video. Xem từng lượt trong Theo dõi.");
    }
}
