using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace BDuongStacks;

public partial class MainWindow
{
    internal enum WifiAction { Discover, Pair, Connect }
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

    static async Task<WifiService[]> DiscoverWifi(CancellationToken token)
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
        if (action != WifiAction.Discover && !LocalEndpoint.TryParse((pairing ? PairEndpoint : Endpoint).Text.Trim(), out target))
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
        WifiFields.IsEnabled = WifiServices.IsEnabled = WifiFind.IsEnabled = Devices.IsEnabled = false;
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
            selectedSerial = online.Serial;
        }
        catch (OperationCanceledException) { WifiHint.Text = paired ? "Đã ghép đôi, đã dừng tìm cổng." : "Đã hủy thao tác Wi-Fi."; return; }
        catch (Exception ex) when (ex is IOException or TimeoutException or System.ComponentModel.Win32Exception)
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
            WifiFields.IsEnabled = WifiServices.IsEnabled = WifiFind.IsEnabled = true;
            Devices.IsEnabled = list.Count > 0;
            WifiCancel.Visibility = Visibility.Collapsed;
        }
        await RefreshList(true);
        WifiHint.Text = device?.Serial == online.Serial && phone != null
            ? "Wi-Fi đã sẵn sàng. Chọn Bắt đầu chiếu."
            : "Đã thấy thiết bị qua Wi-Fi. Đợi Android phản hồi hoặc bấm Làm mới.";
    }
}
