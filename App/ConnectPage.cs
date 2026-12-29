using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class MainWindow
{
    readonly ConnectionRetry connectionRetry = new();
    UsbEvidence windowsUsb = UsbEvidence.Unknown;
    ConnectionReport connection = new(LinkIssue.Searching, UsbEvidence.Unknown, 0, 0, 0, false, false, false);
    string? selectedSerial;
    bool recovered;
    bool CanDiscover => !closing && !wifiBusy && session == null && measurement == null && updating == null;

    void ListenForDeviceChanges()
    {
        if (smoke) return;
        // Collapse composite USB arrivals into one scan. Do not read the notification payload.
        var debounce = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(450) };
        debounce.Tick += async (_, _) =>
        {
            debounce.Stop();
            await RefreshList(false);
        };
        nint OnChange(nint hwnd, int message, nint code, nint data, ref bool handled)
        {
            const int DeviceChange = 0x219, NodesChanged = 7, Arrived = 0x8000, Removed = 0x8004;
            if (message == DeviceChange && code is NodesChanged or Arrived or Removed && CanDiscover)
            {
                debounce.Stop();
                debounce.Start();
            }
            return 0;
        }
        SourceInitialized += (_, _) =>
        {
            if (PresentationSource.FromVisual(this) is HwndSource source) source.AddHook(OnChange);
        };
        Closing += (_, _) => debounce.Stop();
    }

    async void Scan(object sender, RoutedEventArgs e) => await RefreshList(true, repair: true);

    internal async Task RefreshList(bool force, bool repair = false)
    {
        if (scanning || !CanDiscover || probe != null) return;
        scanning = true;
        Refresh.IsEnabled = RepairButton.IsEnabled = false;
        try
        {
            var scan = await ConnectionScan.Read(connectionRetry, repair, life.Token);
            if (!CanDiscover) return;
            var seen = scan.Devices;
            var prior = windowsUsb;
            if (force || phone == null || LinkPanel.IsVisible || !seen.SequenceEqual(list))
                windowsUsb = await ConnectionScan.Inventory(life.Token);
            if (!CanDiscover || probe != null) return;
            if (selectedSerial != null && !seen.Any(x => x.Serial == selectedSerial)) selectedSerial = null;
            var active = ConnectionPolicy.Select(seen, selectedSerial, device);
            bool changed = !list.SequenceEqual(seen);
            if (active != device)
            {
                connectionRetry.ResetProbe();
                if (active?.Serial != device?.Serial) recovered = false;
            }
            recovered |= scan.Retried;
            if (changed || force)
            {
                measured.RemoveWhere(id => !seen.Any(d => d.Online && d.Serial == id));
                list = seen;
                loading = true;
                try
                {
                    Devices.ItemsSource = seen.Count == 0 ? new[] { "Chưa tìm thấy điện thoại" } : seen;
                    Devices.SelectedIndex = active == null ? 0 : seen.IndexOf(active);
                    Devices.IsEnabled = seen.Count > 0;
                }
                finally { loading = false; }
            }
            if (!force && active == device)
            {
                if (phone != null)
                {
                    if (changed || prior != windowsUsb) ShowConnection(LinkIssue.Ready);
                    await TryAutoMeasure();
                    return;
                }
                if (active?.Online != true)
                {
                    var issue = ConnectionPolicy.Diagnose(active, windowsUsb, false);
                    if (changed || prior != windowsUsb || connection.Issue != issue || scan.Retried) ShowConnection(issue);
                    return;
                }
                if (!connectionRetry.CanProbe(Environment.TickCount64)) return;
            }
            await Choose(active);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            if (!CanDiscover) return;
            if (ex is FileNotFoundException or TimeoutException or IOException or System.ComponentModel.Win32Exception)
            {
                try { windowsUsb = await ConnectionScan.Inventory(life.Token); }
                catch (OperationCanceledException) { return; }
            }
            if (!CanDiscover) return;
            probe?.Cancel();
            list = [];
            Empty();
            ShowConnection(ex switch
            {
                FileNotFoundException => LinkIssue.EngineMissing,
                TimeoutException => LinkIssue.ServerTimeout,
                _ => LinkIssue.ServerError
            });
        }
        finally { scanning = false; Refresh.IsEnabled = RepairButton.IsEnabled = true; }
    }

    async void SelectDevice(object sender, SelectionChangedEventArgs e)
    {
        if (loading || !CanDiscover || Devices.SelectedItem is not Device d) return;
        selectedSerial = d.Serial;
        recovered = false;
        connectionRetry.ResetProbe();
        await Choose(d);
    }

    void Empty()
    {
        phone = null; UpdateRatio(); device = null; Start.IsEnabled = MeasureButton.IsEnabled = false;
        UpdateMeasureButtons();
        RefreshQuick();
        PresentTuning(null, null);
        State.Text = "Chưa kết nối"; Dot.Fill = Brushes.Goldenrod;
        DeviceName.Text = "Kết nối điện thoại Android";
        Specs.Text = "Cắm cáp USB truyền dữ liệu và cho phép gỡ lỗi USB trên điện thoại.";
        Help.Text = "Bạn có thể thiết lập bộ phím trước khi cắm điện thoại.";
        Status.Text = "Chờ thiết bị Android · tự kiểm tra mỗi 4 giây";
        Devices.ItemsSource = new[] { "Chưa tìm thấy điện thoại" }; Devices.SelectedIndex = 0; Devices.IsEnabled = false;
        Summary();
    }
    void ShowConnection(LinkIssue issue)
    {
        var previous = connection;
        connection = ConnectionReport.Create(issue, windowsUsb, list, device, recovered);
        if (issue != LinkIssue.Ready)
        {
            var (title, next) = connection.Advice;
            State.Text = issue switch
            {
                LinkIssue.Reading => "Đang kiểm tra",
                LinkIssue.Permission => "Chờ cấp quyền",
                LinkIssue.Offline => "Ngoại tuyến",
                LinkIssue.ProbeFailed => "Đang thử lại",
                LinkIssue.NoUsb => "Chưa kết nối",
                _ => "Chưa sẵn sàng"
            };
            DeviceName.Text = title;
            Specs.Text = next;
            Help.Text = issue switch
            {
                LinkIssue.Offline when recovered => "Đã thử nối lại riêng thiết bị USB này. Đang chờ Android phản hồi.",
                LinkIssue.Permission when device?.Wireless == true => "Mở Wi-Fi ADB để ghép lại bằng mã mới.",
                LinkIssue.Permission => "Cho phép truyền tệp và cho phép gỡ lỗi USB là hai quyền riêng.",
                _ => "Tự kiểm tra kết nối mỗi 4 giây khi ứng dụng đang rảnh."
            };
            if (issue != previous.Issue && issue != LinkIssue.Reading) Note(next);
        }
        // Refresh any open diagnostic view without starting another scan.
        RenderConnection();
    }

    partial void RenderConnection();

    async Task Choose(Device? d)
    {
        probe?.Cancel();
        ShareWifi.Visibility = Visibility.Collapsed;
        sharedProfile = false;
        wifiKey = wifiUsbId = null;
        phone = null; UpdateRatio(); Start.IsEnabled = MeasureButton.IsEnabled = false;
        RefreshQuick();
        if (d == null)
        {
            if (serial != "default") LoadProfile("default");
            Empty();
            ShowConnection(ConnectionPolicy.Diagnose(null, windowsUsb, false));
            return;
        }
        PresentTuning(null, null);
        bool switched = (device?.Wireless==true)!=d.Wireless;
        device = d;
        UpdateMeasureButtons();
        if (switched && !smoke) ShowLastResult();
        var profileId = d.Online ? d.Serial : "default";
        if (serial != profileId && !(d.Wireless && d.Online)) LoadProfile(profileId);
        Dot.Fill = Brushes.Goldenrod;
        ShowConnection(ConnectionPolicy.Diagnose(d, windowsUsb, false));
        if (!d.Online) return;
        var t = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        probe = t;
        try
        {
            var info = await ConnectionScan.ReadPhone(d, () =>
            {
                recovered = true;
                ShowConnection(LinkIssue.ProbeFailed);
            }, t.Token);
            if (t.IsCancellationRequested || device != d) return;
            if (d.Wireless)
            {
                try { await RememberWifi(d, t.Token); }
                catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException)
                {
                    if (t.IsCancellationRequested || device != d) return;
                    if (wifiKey != null) LoadWirelessProfile(d);
                    Note("Không đọc được liên kết hồ sơ Wi-Fi. Bạn vẫn có thể chiếu.");
                }
                if (t.IsCancellationRequested || device != d) return;
                if ((wifiKey == null || smoke) && serial != profileId) LoadProfile(profileId);
            }
            phone = info; UpdateRatio();
            connectionRetry.ResetProbe();
            DeviceName.Text = d.Model == d.Serial ? "Điện thoại Android" : d.Model;
            Specs.Text = string.Join("   ·   ", new[]{"API "+info.Api,info.Width>0?$"{info.Width} × {info.Height}":null,
                info.Display.Label, info.RamMb>0?$"{info.RamMb/1024d:0.#} GB RAM":null, info.BatteryC>0?$"{info.BatteryC:0.#} °C":null}.Where(x => x != null));
            State.Text = "Sẵn sàng"; Dot.Fill = (Brush)FindResource("Accent");
            Help.Text = "Tùy chọn và bộ phím được lưu riêng cho điện thoại này.";
            ShowConnection(LinkIssue.Ready);
            await ReadTuning(d, info, t.Token);
            if (t.IsCancellationRequested) return;
            Start.IsEnabled = MeasureButton.IsEnabled = updating == null;
            UpdateMeasureButtons();
            RefreshQuick();
            Summary(); Note("Thiết bị đã sẵn sàng. Chọn Bắt đầu chiếu để mở cửa sổ Android.");
            await TryAutoMeasure();
        }
        catch (OperationCanceledException) { }
        catch (Exception)
        {
            if (!t.IsCancellationRequested && device == d)
            {
                phone = null;
                RefreshQuick();
                Start.IsEnabled = MeasureButton.IsEnabled = false;
                Dot.Fill = Brushes.Goldenrod;
                int seconds = connectionRetry.Failed(Environment.TickCount64);
                ShowConnection(LinkIssue.ProbeFailed);
                Help.Text = $"Tự thử lại sau khoảng {seconds} giây. Bấm Tìm thiết bị để thử ngay.";
            }
        }
        finally { if (probe == t) probe = null; t.Dispose(); }
    }
}
