using BDuong;
using Microsoft.Win32;
using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BDuongStacks;

public partial class MainWindow
{
    static readonly string[] Brands = ["Android khác", "Samsung", "Xiaomi · Redmi · POCO", "Google Pixel", "OPPO · realme", "vivo · iQOO", "Huawei", "Motorola"];

    async void DiagnoseConnection(object sender, RoutedEventArgs e)
    {
        LinkPanel.Visibility = Visibility.Visible;
        RenderConnection();
        UpdateLayout();
        Scroll.ScrollToVerticalOffset(LinkPanel.TranslatePoint(new Point(), ConnectPage).Y);
        if (!smoke) await RefreshList(false);
    }

    void CollapseConnection(object sender, RoutedEventArgs e)
    {
        LinkPanel.Visibility = Visibility.Collapsed;
        Scroll.ScrollToTop();
        DiagnoseButton.Focus();
    }

    void BrandChanged(object sender, SelectionChangedEventArgs e) => UpdateBrandHelp();
    void UpdateBrandHelp()
    {
        if (PhoneMaker.SelectedIndex < 0) return;
        var choice = PhoneMaker.SelectedIndex == 0 ? connection.Usb.Brand : (PhoneBrand)(PhoneMaker.SelectedIndex - 1);
        string auto = PhoneMaker.SelectedIndex == 0 && choice != PhoneBrand.Generic ? $"Gợi ý {Brands[(int)choice]} · " : "";
        BrandText.Text = auto + ConnectionPolicy.BrandSteps(choice) +
            "\nBật Gỡ lỗi USB, cắm lại cáp khi máy đang mở khóa và chỉ chọn Cho phép trên máy tính tin cậy.";
    }

    partial void RenderConnection()
    {
        if (LinkPanel.Visibility != Visibility.Visible) return;
        var r = connection;
        bool ready = r.Issue == LinkIssue.Ready;
        static void Set(TextBlock block, string text, bool good)
        {
            block.Text = text;
            block.Foreground = good ? Glass.Brush("Accent") : Brushes.Wheat;
        }
        Set(Link0, r.WindowsStatus, r.Usb.Adb && r.Usb.Problem == 0);
        Set(Link1, r.AdbStatus, r.Issue is LinkIssue.Ready or LinkIssue.Reading or LinkIssue.ProbeFailed);
        Set(Link2, r.AndroidStatus, ready);
        var prefix = r.Count > 0 ? $"Đang chọn {r.Transport} · " : "";
        LinkAdvice.Text = prefix + r.Advice.Next;
        if (r.UsbCandidates == 0 && r.Count > 0 && r.Usb.Available && device?.Wireless != true)
            LinkAdvice.Text += "\nUSB · " + (r with { Issue = ConnectionPolicy.Diagnose(null, r.Usb, false) }).Advice.Next;
        BrandGroup.Visibility = device?.Wireless == true || ready && r.SelectedUsb ? Visibility.Collapsed : Visibility.Visible;
        if (PhoneMaker.Items.Count == 0)
        {
            PhoneMaker.ItemsSource = new[] { "Tự nhận diện" }.Concat(Brands);
            PhoneMaker.SelectedIndex = 0;
        }
        UpdateBrandHelp();
        RepairButton.Content = ready ? "Kiểm tra lại" : "Thử kết nối lại";
        SaveConnection.IsEnabled = r.Issue is not (LinkIssue.Searching or LinkIssue.Reading);
    }

    void OpenUsbDrivers(object sender, RoutedEventArgs e)
    {
        const string url = "https://developer.android.com/studio/run/oem-usb";
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch (Exception) { Note("Mở trang driver chính hãng tại " + url); }
    }

    void SaveConnectionReport(object sender, RoutedEventArgs e)
    {
        var snapshot = connection;
        var dialog = new SaveFileDialog
        {
            Title = "Lưu chẩn đoán ẩn danh",
            FileName = "BDuongStacks-ket-noi.txt",
            Filter = "Văn bản (*.txt)|*.txt"
        };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            WriteConnectionReport(dialog.FileName, snapshot);
            Note("Đã lưu báo cáo trên máy. Không kèm tên thiết bị, số sê-ri, IP hay nhật ký.");
        }
        catch (Exception) { Note("Không ghi được báo cáo. Hãy chọn thư mục khác."); }
    }

    internal void ExerciseConnection(string target)
    {
        if (!smoke) throw new InvalidOperationException();
        int page = Nav.SelectedIndex;
        Nav.SelectedIndex = 0;
        var saved = (Width, Height);
        var usb = new UsbEvidence(Media: true, Brand: PhoneBrand.Samsung);
        windowsUsb = usb;
        ShowConnection(LinkIssue.MediaOnly);
        DiagnoseButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (LinkPanel.Visibility != Visibility.Visible || !BrandText.Text.Contains("Samsung") ||
            Link0.Text != "Truyền tệp" || !SaveConnection.IsEnabled) throw new InvalidOperationException("USB help");
        foreach (var item in Enum.GetValues<PhoneBrand>())
        {
            PhoneMaker.SelectedIndex = (int)item + 1;
            if (!BrandText.Text.Contains(ConnectionPolicy.BrandSteps(item))) throw new InvalidOperationException("OEM steps");
        }
        PhoneMaker.SelectedIndex = 0;
        Width = MinWidth;
        Height = MinHeight;
        UpdateLayout();
        GlassSmoke.CheckButtons(this);
        if (Scroll.ScrollableWidth > 1 || LinkPanel.ActualWidth < 400) throw new InvalidOperationException("USB layout");
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(target, "usb-help.png"));
        LinkPanel.Visibility = Visibility.Collapsed;
        WifiPanel.Visibility = Visibility.Visible;
        UpdateLayout();
        GlassSmoke.CheckButtons(this);
        if (Scroll.ScrollableWidth > 1 || Endpoint.ActualWidth < 160 || PairEndpoint.ActualWidth < 150)
            throw new InvalidOperationException("Wi-Fi compact layout");
        Scroll.ScrollToVerticalOffset(WifiPanel.TranslatePoint(new Point(), ConnectPage).Y - 110);
        UpdateLayout();
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(target, "wifi.png"));
        WifiPanel.Visibility = Visibility.Collapsed;
        LinkPanel.Visibility = Visibility.Visible;
        device = new("redacted-id", "private-name", "unauthorized");
        list = [device];
        ShowConnection(LinkIssue.Permission);
        if (Link1.Text != "Chờ cấp quyền" || Start.IsEnabled) throw new InvalidOperationException("USB permission");
        string report = Path.Combine(target, "support.txt");
        WriteConnectionReport(report, connection);
        var text = File.ReadAllText(report);
        if (!text.Contains("Permission") || text.Contains(device.Serial) || text.Contains(device.Model))
            throw new InvalidOperationException("Report privacy");
        device = device with { State = "device" };
        list = [device];
        ShowConnection(LinkIssue.Ready);
        if (BrandGroup.Visibility == Visibility.Visible || Link2.Text != "Sẵn sàng") throw new InvalidOperationException("USB ready");
        CollapseConnection(this, new RoutedEventArgs());
        windowsUsb = UsbEvidence.Unknown;
        list = [];
        Empty();
        Nav.SelectedIndex = page;
        (Width, Height) = saved;
        UpdateLayout();
    }

    static void WriteConnectionReport(string path, ConnectionReport snapshot) =>
        File.WriteAllText(path, snapshot.Export(typeof(MainWindow).Assembly.GetName().Version!), System.Text.Encoding.UTF8);
}
