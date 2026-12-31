using BDuong;
using System.Globalization;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    async void ReadPresentation(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "CSV PresentMon|*.csv", CheckFileExists = true };
        if (dialog.ShowDialog(this) != true) return;
        string path = dialog.FileName;
        ReadPresent.IsEnabled = false;
        PresentDetail.Text = "Đang đọc dữ liệu hiển thị…";
        try
        {
            var report = await Task.Run(() =>
            {
                using var file = System.IO.File.OpenRead(path);
                if (file.Length > 128 * 1024 * 1024) throw new System.IO.InvalidDataException();
                using var reader = new System.IO.StreamReader(file);
                return PresentReport.Read(reader);
            });
            PresentDetail.Text = report?.Summary() ?? "Cần một luồng scrcpy.exe, tối thiểu 30 khoảng và 1 giây dữ liệu DisplayedTime hoặc MsBetweenDisplayChange.";
        }
        catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or System.IO.InvalidDataException
            or Microsoft.VisualBasic.FileIO.MalformedLineException or ArgumentException)
        { PresentDetail.Text = "Không đọc được CSV. Kiểm tra định dạng, quyền đọc và giới hạn 128 MB."; }
        finally { ReadPresent.IsEnabled = true; }
    }

    bool checkingPulse;
    async void ProbeWindow(object sender, RoutedEventArgs e)
    {
        if (session == null) return;
        if (checkingPulse) { session.StopProbe(); return; }
        var active = session;
        checkingPulse = true;
        PulseButton.Content = "Dừng đo nhịp";
        PulseDetail.Text = "Giữ nguyên kích thước và để hình chuyển động. Viền đo của Windows có thể xuất hiện.";
        string result;
        try
        {
            var cadence = await active.MeasureWindow(TimeSpan.FromSeconds(15));
            result = cadence?.Summary() ?? "Cửa sổ chưa sẵn sàng, thay đổi kích thước hoặc thiếu khung. Thử lại khi có chuyển động.";
        }
        catch (OperationCanceledException) { result = "Đã dừng đo nhịp."; }
        catch (Exception) { result = "Windows chưa hỗ trợ hoặc chặn đo cửa sổ. Các chỉ số scrcpy vẫn hoạt động."; }
        finally { checkingPulse = false; PulseButton.Content = "Đo nhịp cửa sổ · 15 giây"; }
        if (session == active) { PulseDetail.Text = result; Note(result); }
    }

    readonly Queue<Live> performance = new(60);
    static string ResourceCsv(Live v)
    {
        static string Value(double? d) => d?.ToString("0.000", CultureInfo.InvariantCulture) ?? "";
        return string.Join(",", Value(v.Pc?.Cpu), Value(v.Pc?.Gpu), v.Usb?.Count.ToString(CultureInfo.InvariantCulture) ?? "",
            Value(v.Usb?.Median), Value(v.Usb?.P95), Value(v.UsbAge));
    }

    static string VideoCsv(Live v) => string.Join(",", v.Mode.Integrated ? "integrated" : "classic",
        v.Mode.BufferMs.ToString(CultureInfo.InvariantCulture), v.Renderer, v.ReadyMs?.ToString(CultureInfo.InvariantCulture));

    internal void ExerciseStats(string folder)
    {
        if (!smoke) return;
        Nav.SelectedIndex = 4;
        LiveUsb.IsChecked = true;
        var test = samples.Last().Value with
        {
            Size = "Dữ liệu thử",
            Stats = new(118, 1),
            Pc = new(7, 12, 1),
            Usb = new(31, 1, 2),
            UsbAge = 4,
            Mode = new(true, 8),
            Renderer = "direct3d11",
            ReadyMs = 1290,
            Health = new StreamHealth(30, 112, 99, 3, 1.3, 2),
            Input = new(new(125, .1, .3), new(210, .04, .1), new(125, 3, 7) { P99 = 9 }, 120, 12, 1, 125),
            MouseTime = new(50, 1.1, 4),
            KeyTime = new(32, .2, .5),
            QueueTime = new(60, .05, .2),
            ResponseTime = new(20, 33.4, 41.7)
        };
        Nav.SelectedIndex = 1;
        LiveData(test);
        if (pendingLive != test) throw new InvalidOperationException("Rendered hidden monitor");
        Nav.SelectedIndex = 4;
        if (pendingLive != null || !TrendStats.Text.Contains("p10 112") || LiveDetails.IsExpanded ||
            !Smoothness.Text.Contains("FPS") || !AimFeedback.Text.Contains("Chuột") || !LoadFeedback.Text.Contains("Tải"))
            throw new InvalidOperationException("Latest sample not rendered");
        if (!VideoStats.Text.Contains("direct3d11") || VideoCsv(test) != "integrated,8,direct3d11,1290")
            throw new InvalidOperationException("Video mode CSV");
        Status.Text = "Kiểm tra giao diện với dữ liệu mô phỏng";
        UpdateLayout();
        Scroll.ScrollToVerticalOffset(M0.TranslatePoint(new Point(), Pages).Y - 100);
        UpdateLayout();
        if (!PcStats.Text.Contains("12%") || !UsbStats.IsVisible || !InputSummary.Text.Contains("thêm 10"))
            throw new InvalidOperationException("Incomplete performance summary");
        GlassSmoke.Capture((FrameworkElement)Content, System.IO.Path.Combine(folder, "metrics.png"));
        if (LiveWifi.IsChecked == true) throw new InvalidOperationException("Wi-Fi probing must be opt in");
        LiveWifi.IsChecked = true;
        ShowPerformance(test with { Usb = null, UsbAge = null, Wifi = new(31, 6, 21), WifiAge = 4, WifiPressure = true });
        if (!WifiStats.IsVisible || !WifiStats.Text.Contains("hai đợt") || !UsbStats.Text.Contains("Đang chờ"))
            throw new InvalidOperationException("Separate Wi-Fi and USB results");
        var stages = new TailStats?[Enum.GetValues<InputPath>().Length];
        stages[(int)InputPath.ScopedMotion] = new(150,4,19,25);
        stages[(int)InputPath.ScopedQueue] = new(150,.2,3,8);
        var scoped = test with { Transport="usb", Input=test.Input with { CurrentScope=new(stages) } };
        ShowPerformance(scoped);
        if (!UsbStats.Text.Contains("hàng đợi PC") || !UsbStats.Text.Contains("Từng khâu p99") || WifiStats.Text.Contains("Từng khâu"))
            throw new InvalidOperationException("Show scoped tails for USB alone");
        ShowPerformance(scoped with {Transport="wifi",Usb=null,UsbAge=null});
        if (UsbStats.Text.Contains("Từng khâu") || !WifiStats.Text.Contains("hàng đợi PC"))
            throw new InvalidOperationException("Never carry scoped USB data into Wi-Fi");
        LiveWifi.IsChecked = false;
        ShowPerformance(scoped with {Transport="wifi"});
        if (WifiStats.IsVisible || WifiStats.Text.Contains("Từng khâu")) throw new InvalidOperationException("Wi-Fi result still visible");
        LiveUsb.IsChecked=false;
        ShowPerformance(scoped);
        if (UsbStats.IsVisible || UsbStats.Text.Contains("Từng khâu")) throw new InvalidOperationException("USB result still visible");
        LiveUsb.IsChecked=true;
        ShowPerformance(test);
        var frames = Enumerable.Range(1, 60).Select(n => test with
        {
            Trend = new StabilitySnapshot(n - 1, n, 118, 1, 36, 0, 0),
            StartTicks=n*System.Diagnostics.Stopwatch.Frequency,
            EndTicks=(n+1)*System.Diagnostics.Stopwatch.Frequency
        }).ToArray();
        if (!Continuous(frames)) throw new InvalidOperationException("Continuous A/B window");
        foreach(double scale in new[]{.1,2.0})
        {
            var bad=frames.Select(r=>r with { StartTicks=(long)(r.StartTicks*scale),EndTicks=(long)(r.EndTicks*scale) }).ToArray();
            if (Continuous(bad)) throw new InvalidOperationException("Invalid duration accepted for A/B");
        }
        var unchanged = frames[34];
        foreach (var changed in new[] { unchanged with { PlayerHz=165 }, unchanged with { Monitor=2 },
                     unchanged with { FocusKey="changed" }, unchanged with { Editing=true },
                     unchanged with { Filter=new FilterState(null,null,3,720,0,false,false,false,0,0,0,0) } })
        {
            frames[34] = changed;
            if (Continuous(frames)) throw new InvalidOperationException("Changed conditions leaked into comparison");
        }
        frames[34] = unchanged;
        frames[34] = frames[34] with { Probing = true };
        if (Continuous(frames)) throw new InvalidOperationException("Probe leaked into comparison");
        frames[34] = frames[0];
        if (Continuous(frames)) throw new InvalidOperationException("Restart leaked into comparison");
        linkA = new("same", false, test.Plan, test.Size, test.Mode, test.Decoder, test.Renderer, 120,
            new(60, 118, 115, 1, .1, 0), 36, null, null, null, test.Pc)
            { AndroidHz=120, Monitor=1, Captured=DateTimeOffset.UtcNow };
        linkB = linkA;
        RenderLinks();
        if (!LinkDiff.Text.Contains("cùng đường truyền") || LinkDiff.Text.Contains("B trừ A"))
            throw new InvalidOperationException("Same transport in comparison panel");
        linkB = linkA with { Wireless = true };
        RenderLinks();
        if (!LinkDiff.Text.Contains("B trừ A") || !LinkSnapshots.Text.Contains("Wi-Fi"))
            throw new InvalidOperationException("Comparison panel");
        ClearLinksClick(this, new());
        if (LinkDiff.Text.Length + LinkSnapshots.Text.Length != 0) throw new InvalidOperationException("Clear comparison");
    }

    void ShowPerformance(Live value)
    {
        AimFeedback.Text = value.Input?.RawToWrite is { Count:>=30 } mouse
            ? $"Chuột → ghi trên PC · trung vị {mouse.Median:0.##} ms · p95 {mouse.P95:0.##} ms"
            : "Chuột → ghi trên PC · cần 30 mẫu lia";
        LoadFeedback.Text = "Tải máy và kết nối · " + (value.Stats==null ? "đang chờ hình" :
            value.Temp>=43 ? "nhiệt độ pin cao" :
            value.Pc is { Cpu:>=80 } or { Gpu:>=90 } ? "PC đang tải cao" :
            value.WritePressure ? "đường gửi điều khiển đang chậm" :
            value.WifiPressure ? "Wi-Fi đang dao động" :
            value.Health is { Loss:>=1 } ? "đang bỏ khung, xem chi tiết" :
            value.Health?.RecoveryHint ?? "chưa có cảnh báo");
        if (value.Stats == null)
        {
            Smoothness.Text = "Độ mượt hình · Chờ dữ liệu hiển thị";
            WindowStats.Text = "Đang chờ mẫu mới…";
        }
        else
        {
            var window = PlaybackStats.Calculate(performance.Select(v => v.Stats!), performance.Peek().Temp, value.Temp)!;
            Smoothness.Text = $"Độ mượt hình · trung bình {window.MeanFps:0.#} FPS" +
                (window.LossPercent is double pct ? $" · bỏ {pct:0.##}% khung" : "");
            string p10 = window.P10Fps is int f ? $" · p10 {f}" : "";
            string loss = window.LossPercent is double drop ? $" ({drop:0.00}%)" : "";
            string heat = window.Count >= 10 && window.DeltaC is double delta ? $" · Δ nhiệt pin {delta:+0.0;-0.0;0.0} °C" : "";
            WindowStats.Text = $"{window.Count} mẫu · TB {window.MeanFps:0.#} FPS{p10} · bỏ {window.Skipped} khung{loss}{heat}";
        }
        TrendStats.Text = (value.Trend?.Summary() ?? "") + (value.Health == null ? "" : "\n" + value.Health.Summary());
        VideoStats.Text = value.ReadyMs is long ms ?
            $"{value.Mode.Label()} · {(value.Renderer.Length == 0 ? "SDL" : value.Renderer)} · mở cửa sổ {ms} ms" : "";
        PcStats.Text = "Ứng dụng và scrcpy · " + (value.Pc?.Summary() ?? "CPU — · GPU —");
        if (value.Transport=="wifi")
        {
            var gpu=session?.CurrentSharp;
            var hint=WifiSignals.Explain(value.Health,value.Plan.Fps,value.Temp,value.Pc,
                value.WifiPressure,value.WritePressure,gpu?.Enabled==true ? gpu.RecentCost : null);
            if (hint.Length>0) TrendStats.Text+="\n"+hint;
            if (value.QueueTime is { Count:>=30 } q) PcStats.Text+=$" · đợi ghi p95 {q.P95:0.00} ms";
        }
        UsbStats.Visibility = LiveUsb.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        WifiStats.Visibility = LiveWifi.IsChecked == true ? Visibility.Visible : Visibility.Collapsed;
        WifiStats.Text = value.Wifi is { } wifi
            ? $"ADB Wi-Fi · {value.WifiAge:0} giây trước · {wifi}\nDao động p95 − p50 {wifi.P95 - wifi.Median:0.0} ms" +
                (value.WifiPressure ? " · cao hai đợt liên tiếp" : "")
            : "Cần chiếu Wi-Fi với bộ phím. Nghỉ tay 3 giây, không cần thoát chế độ chơi.";
        if(value.Transport=="wifi" && LiveWifi.IsChecked==true && value.Input is { } health)
            WifiStats.Text+=SessionStats.FourTouches(health.CurrentScope,health.Rate);
        UsbStats.Text = value.Usb is { ValidProbe:true } usb && value.UsbAge is >=0 and <=45 ?
            $"Khứ hồi USB cách đây {value.UsbAge:0} giây · {usb}\nDao động p95 − p50 {usb.P95-usb.Median:0.00} ms · " +
            (PlayPolicy.Unsteady(usb) ? "Thử cáp hoặc cổng trực tiếp và đo lại." : "Chưa thấy dao động lớn.") :
            "Đang chờ khoảng nghỉ và kết nối USB.";
        if (value.Transport=="usb" && LiveUsb.IsChecked==true && value.Input is { } usbHealth)
            UsbStats.Text+=SessionStats.FourTouches(usbHealth.CurrentScope,usbHealth.Rate);
    }
}
