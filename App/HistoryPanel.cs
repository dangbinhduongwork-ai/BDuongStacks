using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace BDuongStacks;

public partial class MainWindow
{
    PlayRun[] plays = [];
    string? shownNetwork;
    void ShowHistory(string? package, PlayRun[]? preview = null)
    {
        bool wifi = device?.Wireless == true && preview == null;
        shownNetwork = wifi && package != null && !smoke ? WifiStart.LinkKey(wifiKey) : null;
        string? owner=wifi ? shownNetwork : device?.Serial ?? serial;
        var items = preview ?? (package == null || smoke || phone == null || owner==null ? [] :
            PlayJournal.For(wifi,false).Read(owner,package).Concat(PlayJournal.For(wifi,true).Read(owner,package))
                .OrderByDescending(r=>r.Ended).ToArray());
        int gpu=items.Count(r=>r.Mode.Sharp);
        string counts=$"{items.Length-gpu}/24 scrcpy · {gpu}/24 BDSharp";
        HistoryRows.Visibility = items.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
        ClearPlays.Visibility = HistoryRows.Visibility;
        ClearPlays.Content = gpu>0 ? "Xóa lịch sử game và GPU" : "Xóa lịch sử game";
        HistoryStatus.Text = items.Length == 0
            ? prefs.Options.UseHistory ? "Chơi qua USB ít nhất 30 mẫu có chuyển động. Chơi 15, 30 hoặc 60 phút cùng cảnh để đối chiếu đầu và cuối lượt. Mỗi game giữ tối đa 24 lượt." : "Đã tắt lưu và tối ưu theo lịch sử."
            : $"{package} · {counts}" + (!prefs.Options.UseHistory ? " · Đã tắt tự học." : "");
        plays = items;
        if (wifi) HistoryStatus.Text = items.Length > 0
            ? $"Wi-Fi · {package} · {counts} trên mạng này" + (prefs.Options.WifiPlayHistory ? "" : " · Đã tắt lưu.")
            : prefs.Options.WifiPlayHistory ? "Cần xác định máy và mạng. Chơi ít nhất 30 mẫu cùng cấu hình rồi tải lại lịch sử."
            : "Đã tắt lưu phiên Wi-Fi. Có thể bật riêng trong phần cài đặt.";
        if (gpu>0 || prefs.Options.SuperSharp)
            HistoryStatus.Text+=prefs.Options.AllowJournal(wifi,true) ? " · Lưu GPU riêng." : " · Đã tắt lưu GPU.";
        if (items.Length == 0) return;
        PreviousA.ItemsSource = items.Select(r => "A · " + r.Label()).ToArray();
        PreviousB.ItemsSource = items.Select(r => "B · " + r.Label()).ToArray();
        PreviousA.SelectedIndex = 0;
        int other=Array.FindIndex(items,r=>r.SessionId!=items[0].SessionId);
        PreviousB.SelectedIndex = other;
        PreviousB.IsEnabled = other>=0;
    }

    void CompareRuns(object sender, SelectionChangedEventArgs e)
    {
        if ((uint)PreviousA.SelectedIndex >= plays.Length) return;
        var a = plays[PreviousA.SelectedIndex];
        var b = (uint)PreviousB.SelectedIndex < plays.Length ? plays[PreviousB.SelectedIndex] : null;
        string Describe(PlayRun run) => SessionReview.Describe(run)+"\n"+run.Summary();
        HistoryDetail.Text = "A · " + Describe(a) + (b == null ? "" : "\nB · " + Describe(b));
        HistoryDelta.Text = (b == null ? "Chơi thêm một phiên để so sánh." : PlayPolicy.Compare(a, b)) +
            "\n" + (a.Mode.Sharp || b?.Mode.Sharp==true ? "Phiên BDSharp chỉ để đối chiếu. Dùng bài thử GPU cùng cảnh để đo tác động của bộ lọc." :
                shownNetwork==null ? MousePolicy.Coverage(a, plays.Where(p=>!p.Mode.Sharp).ToArray(), DateTimeOffset.UtcNow) :
                "Chỉ so trên cùng mạng Wi-Fi. Không dùng các lượt này để chọn nhịp chuột USB.");
    }

    void CopyComparison(object sender, RoutedEventArgs e)
    {
        if ((uint)PreviousA.SelectedIndex >= plays.Length) return;
        try
        {
            Clipboard.SetText(string.Join("\n", shownNetwork == null ? "BDuongStacks · USB" : "BDuongStacks · Wi-Fi", PreviousA.SelectedItem, PreviousB.SelectedItem,
                HistoryDetail.Text, HistoryDelta.Text,
                "FPS lấy 120 báo cáo cuối. Từ v1.48.0, độ trễ ở mỗi mốc dùng tối đa 256 mẫu trong 120 giây cuối. Số lần đặt lại camera tính từ đầu đoạn.",
                "Chạm → đổi màu đo từ lúc tạo chạm đến khi điểm ảnh thay đổi trên PC. Raw → ghi chỉ đo đường gửi."));
            Note("Đã sao chép kết quả so sánh.");
        }
        catch (System.Runtime.InteropServices.ExternalException) { Note("Clipboard đang bận. Thử lại sau."); }
    }

    void ClearHistory(object sender, RoutedEventArgs e)
    {
        if (smoke || tuningPackage == null || phone == null || session != null || measurement != null) return;
        if (ClearPlays.Content as string != "Xác nhận xóa")
        {
            ClearPlays.Content = "Xác nhận xóa";
            return;
        }
        try
        {
            if (device?.Wireless == true)
            {
                if (shownNetwork == null || WifiStart.LinkKey(wifiKey) != shownNetwork)
                { Note("Mạng đã thay đổi. Hãy tải lại lịch sử."); return; }
                PlayJournal.Wireless.Clear(shownNetwork, tuningPackage);
                PlayJournal.GpuWifi.Clear(shownNetwork, tuningPackage);
            }
            else if (shownNetwork == null)
            {
                PlayJournal.Store.Clear(device?.Serial ?? serial, tuningPackage);
                PlayJournal.GpuUsb.Clear(device?.Serial ?? serial, tuningPackage);
            }
            else return;
            ShowHistory(tuningPackage);
            Note("Đã xóa lịch sử game trên thiết bị này. Bộ phím và bài đo USB vẫn được giữ.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Note("Không xóa được lịch sử game."); }
    }

    internal void ExerciseHistory(string folder)
    {
        if (!smoke) return;
        var now = DateTimeOffset.UtcNow;
        var test = new PlayRun(Guid.NewGuid(), now, new(34, 1080, 2400, 120, 8000, 36), 144,
            new(120, 1600, 30, "h264", true, true), "1600x720", 61, new(61, 115, 110, 4, .1, 1), 37, 3, null);
        var t = new Latency(160, 1, 4) { P99 = 7 };
        var input = new InputHealth(t, t, t, 120, 10, 2, 430)
        { Setup = MouseSetup.From(new Layout()), PacketHz = 995, DispatchHz = 118 };
        test = test with { Continuous=true, Mouse = input, Build=typeof(App).Assembly.GetName().Version };
        ShowHistory("Dữ liệu thử", [test, test with { SessionId = Guid.NewGuid(), Ended = now.AddDays(-1), Stats = new(61, 103, 95, 10, .3, 1) }]);
        UpdateLayout();
        Scroll.ScrollToVerticalOffset(HistoryCard.TranslatePoint(new Point(), Pages).Y - 65);
        UpdateLayout();
        if (!HistoryDelta.Text.StartsWith("B trừ A · -12") || !HistoryDelta.Text.Contains("120 Hz 2/2"))
            throw new InvalidOperationException("Game history comparison");
        PreviousA.SelectedIndex = 1;
        PreviousB.SelectedIndex = 0;
        if (!HistoryDelta.Text.StartsWith("B trừ A · +12"))
            throw new InvalidOperationException("Reverse game history comparison");
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(folder, "history.png"));
        var filtered=test with { Mode=new(true,0){Sharp=true}, Gpu=new(2,40,true,false),SessionId=Guid.NewGuid() };
        var first=filtered with {Stream=1,Segment=1};
        var second=filtered with {Stream=1,Segment=2};
        ShowHistory("Dữ liệu thử",[first,second]);
        if (first.Label()==second.Label() || PreviousB.IsEnabled || PreviousB.SelectedIndex!=-1 ||
            !HistoryDelta.Text.Contains("Chơi thêm một phiên") || HistoryDelta.Text.Contains("Chọn hai phiên"))
            throw new InvalidOperationException("Same stream compared with itself");
        ShowHistory("Dữ liệu thử",[filtered,test]);
        if (!HistoryStatus.Text.Contains("1/24 BDSharp") || !HistoryDetail.Text.Contains("Lite 40%") ||
            !HistoryDelta.Text.Contains("chỉ để đối chiếu") || HistoryDelta.Text.Contains("120 Hz 2/2"))
            throw new InvalidOperationException("Separate GPU evidence and USB learning");
        ShowHistory(null);
    }
}
