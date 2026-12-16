using BDuong;
using System.Globalization;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    readonly Queue<Live> performance = new(60);
    static string ResourceCsv(Live v)
    {
        static string Value(double? d) => d?.ToString("0.000", CultureInfo.InvariantCulture) ?? "";
        return string.Join(",", Value(v.Pc?.Cpu), Value(v.Pc?.Gpu), v.Usb?.Count.ToString(CultureInfo.InvariantCulture) ?? "",
            Value(v.Usb?.Median), Value(v.Usb?.P95), Value(v.UsbAge));
    }

    void ShowPerformance(Live value)
    {
        if (value.Stats == null)
        {
            performance.Clear();
            WindowStats.Text = "Đang chờ mẫu mới…";
        }
        else
        {
            if (performance.Count >= 60) performance.Dequeue();
            performance.Enqueue(value);
            var window = PlaybackStats.Calculate(performance.Select(v => v.Stats!), performance.Peek().Temp, value.Temp)!;
            string p10 = window.P10Fps is int f ? $" · p10 {f}" : "";
            string loss = window.LossPercent is double drop ? $" ({drop:0.00}%)" : "";
            string heat = window.Count >= 10 && window.DeltaC is double delta ? $" · pin {delta:+0.0;-0.0;0.0} °C" : "";
            WindowStats.Text = $"{window.Count} mẫu · TB {window.MeanFps:0.#} FPS{p10} · bỏ {window.Skipped} khung{loss}{heat}";
        }
        PcStats.Text = "Ứng dụng và scrcpy · " + (value.Pc?.Summary() ?? "CPU — · GPU —");
        UsbStats.Visibility = LiveUsb.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        UsbStats.Text = value.Usb == null ? "Đang chờ khoảng nghỉ và kết nối USB." : $"Khứ hồi USB cách đây {value.UsbAge:0} giây · {value.Usb}";
    }
}
