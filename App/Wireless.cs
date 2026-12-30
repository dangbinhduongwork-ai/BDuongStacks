using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BDuongStacks;

public partial class MainWindow
{
    internal enum WifiAction { Discover, Pair, Connect, Resume }
    static string BookmarkPath => Path.Combine(DataDirectory, "last-wifi.txt");
    string? lastWifi;
    string? wifiUsbId, wifiKey;
    bool sharedProfile;
    async void ResumeWifi(object sender, RoutedEventArgs e) => await RunWifi(WifiAction.Resume);

    async Task RememberWifi(Device d, CancellationToken token)
    {
        string? identity = await WifiResume.Identity(d.Serial, token);
        if (identity == null || device != d || token.IsCancellationRequested) return;
        wifiKey = lastWifi = Profiles.Key(identity);
        if (smoke) return;
        Directory.CreateDirectory(DataDirectory);
        File.WriteAllText(BookmarkPath, wifiKey);
        string id = await Android.Adb(token, "-s", d.Serial, "shell", "getprop", "ro.serialno");
        if (device != d || token.IsCancellationRequested) return;
        if (id.Length is >= 4 and <= 128 && id is not ("unknown" or "default") && id.All(c =>
            char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.') && store.Exists(id)) wifiUsbId = id;
        sharedProfile = wifiUsbId != null && File.Exists(ShareFile);
        LoadWirelessProfile(d);
    }

    string ShareFile => Path.Combine(DataDirectory, "usb-" + wifiKey + ".link");
    void LoadWirelessProfile(Device d)
    {
        string id = sharedProfile ? wifiUsbId! : "wifi:" + wifiKey;
        if (serial != id) LoadProfile(id, d.Serial);
        ShareWifi.Visibility = wifiUsbId != null ? Visibility.Visible : Visibility.Collapsed;
        ShareWifi.Content = sharedProfile ? "Dùng hồ sơ Wi-Fi riêng" : "Dùng chung hồ sơ USB";
    }

    void SwitchWifiProfile(object sender, RoutedEventArgs e)
    {
        if (!CanDiscover || probe != null || device is not { Wireless: true, Online: true } d ||
            wifiUsbId == null || wifiKey == null || smoke) return;
        try
        {
            if (sharedProfile) File.Delete(ShareFile);
            else File.WriteAllText(ShareFile, "on");
            sharedProfile = !sharedProfile;
            LoadWirelessProfile(d);
            WifiHint.Text = sharedProfile ? "Dùng chung bộ phím và thiết lập thủ công. Trần tự học USB không áp dụng cho Wi-Fi."
                : "Đã trở lại hồ sơ Wi-Fi riêng.";
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { WifiHint.Text = "Chưa đổi được hồ sơ. Kiểm tra quyền lưu cấu hình."; }
    }
    CancellationTokenSource? wifiOperation;
    bool wifiBusy => wifiOperation != null;

    void Wifi(object sender, RoutedEventArgs e)
    {
        if (WifiPanel.IsVisible)
        {
            wifiOperation?.Cancel();
            WifiCode.Clear();
            WifiPanel.Visibility = Visibility.Collapsed;
            return;
        }
        WifiPanel.Visibility = Visibility.Visible;
        UpdateLayout();
        Scroll.ScrollToVerticalOffset(WifiPanel.TranslatePoint(new Point(), ConnectPage).Y - 110);
        if (device?.Wireless != true) Note("Chọn Tìm cổng hoặc nhập IP và cổng từ điện thoại trên cùng mạng Wi-Fi.");
        Endpoint.Focus();
    }

    void CancelWifi(object sender, RoutedEventArgs e) => wifiOperation?.Cancel();
    async void FindWifi(object sender, RoutedEventArgs e) => await RunWifi(WifiAction.Discover);
    async void PairWifi(object sender, RoutedEventArgs e) => await RunWifi(WifiAction.Pair);
    async void ConnectWifi(object sender, RoutedEventArgs e) => await RunWifi(WifiAction.Connect);
    async void WifiEnter(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || e.IsRepeat) return;
        e.Handled = true;
        if (sender == PairEndpoint) WifiCode.Focus();
        else await RunWifi(sender == WifiCode ? WifiAction.Pair : WifiAction.Connect);
    }

    void SelectWifiService(object sender, SelectionChangedEventArgs e)
    {
        if (WifiServices.SelectedItem is not WifiService row) return;
        if (row.Pairing)
        {
            if (PairEndpoint.Text != row.Endpoint) WifiCode.Clear();
            PairEndpoint.Text = row.Endpoint;
            WifiCode.Focus();
        }
        else Endpoint.Text = row.Endpoint;
        WifiHint.Text = "Đối chiếu địa chỉ với điện thoại trước khi " + (row.Pairing ? "nhập mã ghép đôi." : "kết nối.");
    }

    internal static async Task<WifiService[]> DiscoverWifi(CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(2500);
        try { return WifiService.Parse(await Android.Adb(limit.Token, "mdns", "services")); }
        catch (Exception e) when (e is IOException or TimeoutException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            return [];
        }
    }

    static async Task<Device?> WaitForWifi(string address, WifiService? service, CancellationToken token)
    {
        for (int i = 0; i < 6; i++)
        {
            if (i != 0) await Task.Delay(350, token);
            var devices = Device.Parse(await Android.Adb(token, "devices", "-l"));
            if (WifiService.Online(devices, address, service) is { } online) return online;
        }
        return null;
    }

    internal async Task RunWifi(WifiAction action)
    {
        if (!CanDiscover) return;
        bool pairing = action == WifiAction.Pair;
        string target = "";
        if (action is WifiAction.Pair or WifiAction.Connect && !LocalEndpoint.TryParse((pairing ? PairEndpoint : Endpoint).Text.Trim(), out target))
        {
            WifiHint.Text = "Nhập IPv4 riêng và cổng theo dạng 192.168.1.10:37001.";
            return;
        }
        if (pairing && !WifiService.ValidCode(WifiCode.Password))
        {
            WifiCode.Clear();
            WifiHint.Text = "Nhập đủ 6 chữ số trên điện thoại, kể cả số 0 ở đầu.";
            return;
        }
        if (action == WifiAction.Connect && LocalEndpoint.TryParse(PairEndpoint.Text.Trim(), out var other) && target == other)
        {
            WifiHint.Text = "Đây là cổng ghép đôi. Hãy lấy cổng kết nối ở màn hình Gỡ lỗi không dây.";
            return;
        }
        using var op = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        var token = op.Token;
        wifiOperation = op;
        WifiResumeButton.IsEnabled = WifiFields.IsEnabled = WifiServices.IsEnabled = WifiFind.IsEnabled = Devices.IsEnabled = false;
        WifiCancel.Visibility = Visibility.Visible;
        WifiHint.Text = action switch
        {
            WifiAction.Discover => "Đang tìm cổng do điện thoại công bố…",
            WifiAction.Pair => "Đang ghép đôi…",
            _ => "Đang xác nhận kết nối Wi-Fi…"
        };
        bool paired = false;
        Device? online = null;
        try
        {
            while (scanning || probe != null) await Task.Delay(80, token);
            if (session != null || updating != null || measurement != null) return;
            if (pairing)
            {
                var request = Android.PairWifi(target, WifiCode.Password, token);
                WifiCode.Clear();
                if (!await request) { WifiHint.Text = "Không ghép được. Mở mã mới và kiểm tra lại cổng ghép đôi."; return; }
                paired = true;
                WifiHint.Text = "Đã ghép đôi. Đang tìm cổng kết nối…";
            }
            var services = await DiscoverWifi(token);
            if (action == WifiAction.Resume)
            {
                if (!smoke && lastWifi == null && File.Exists(BookmarkPath)) lastWifi = File.ReadAllText(BookmarkPath);
                var match = WifiService.Remembered(services, lastWifi);
                if (match == null)
                {
                    WifiHint.Text = "Không xác định được máy cũ. Kiểm tra Gỡ lỗi không dây, mạng khách hoặc cách ly thiết bị. Thử nhập cổng hiện tại.";
                    return;
                }
                target = Endpoint.Text = match.Endpoint;
            }
            WifiServices.ItemsSource = services;
            WifiServices.Visibility = services.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            if (action == WifiAction.Discover)
            {
                WifiHint.Text = services.Length == 0
                    ? "Không thấy cổng tự động. Kiểm tra cùng mạng Wi-Fi hoặc nhập trực tiếp IP và cổng trên điện thoại."
                    : "Chọn cổng khớp với điện thoại ở danh sách phía trên.";
                return;
            }
            WifiService? service;
            if (pairing)
            {
                service = WifiService.Partner(services, target);
                Endpoint.Text = service?.Endpoint ?? "";
                if (service == null)
                {
                    WifiHint.Text = "Đã ghép đôi. Nếu máy chưa hiện, nhập IP và cổng đang hiển thị ở màn hình Gỡ lỗi không dây vào bước 02.";
                    return;
                }
                target = service.Endpoint;
            }
            else
            {
                if (services.Any(s => s.Pairing && s.Endpoint == target))
                {
                    WifiHint.Text = "Cổng này đang dùng để ghép đôi. Hãy chọn cổng kết nối.";
                    return;
                }
                service = services.FirstOrDefault(s => !s.Pairing && s.Endpoint == target);
                if (service != null)
                    online = WifiService.Online(Device.Parse(await Android.Adb(token, "devices", "-l")), target, service);
                if (online == null) await Android.Adb(token, "connect", target);
            }
            // ADB can auto-connect after pairing. Never try another address based
            // solely on an mDNS advertisement, or trust a zero exit code alone.
            online ??= await WaitForWifi(target, service, token);
            token.ThrowIfCancellationRequested();
            if (online == null)
            {
                WifiHint.Text = paired ? "Đã ghép đôi. Kiểm tra cổng đã điền rồi bấm Kết nối Wi-Fi."
                    : "Máy chưa trực tuyến. Kiểm tra cổng kết nối, cùng mạng và quyền ghép đôi.";
                return;
            }
            if (action == WifiAction.Resume && (await WifiResume.Identity(online.Serial, token) is not { } id || Profiles.Key(id) != lastWifi))
            {
                WifiHint.Text = "Không khớp điện thoại đã nhớ. Hãy chọn thiết bị thủ công.";
                return;
            }
            selectedSerial = online.Serial;
        }
        catch (OperationCanceledException) { WifiHint.Text = paired ? "Đã ghép đôi, đã dừng tìm cổng." : "Đã hủy thao tác Wi-Fi."; return; }
        catch (Exception ex) when (ex is IOException or TimeoutException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            WifiHint.Text = paired ? "Đã ghép đôi. Nhập lại IP và cổng kết nối ở bước 02."
                : pairing ? "Không ghép được. Kiểm tra cùng mạng, mã mới và cổng ghép đôi."
                : "ADB chưa kết nối được. Kiểm tra mạng và cổng gỡ lỗi rồi thử lại.";
            return;
        }
        finally
        {
            if (pairing) WifiCode.Clear();
            wifiOperation = null;
            WifiResumeButton.IsEnabled = WifiFields.IsEnabled = WifiServices.IsEnabled = WifiFind.IsEnabled = true;
            Devices.IsEnabled = list.Count > 0;
            WifiCancel.Visibility = Visibility.Collapsed;
        }
        await RefreshList(true);
        WifiHint.Text = device?.Serial == online.Serial && phone != null
            ? "Wi-Fi đã sẵn sàng. Chọn Bắt đầu chiếu."
            : "Đã thấy thiết bị qua Wi-Fi. Đợi Android phản hồi hoặc bấm Làm mới.";
    }
}
