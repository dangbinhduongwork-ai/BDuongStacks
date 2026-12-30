using BDuong;
using System.IO;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    LinkComparison? linkA, linkB;

    static long[] Boundaries(Live[] rows) => [rows[0].StartTicks,..rows.Select(r=>r.EndTicks)];

    static bool Continuous(Live[] rows)
    {
        if (rows.Length != 60 || rows[0].Trend == null || !LinkComparison.TimedWindow(Boundaries(rows))) return false;
        Live last = rows[^1];
        for (int i = 0; i < rows.Length; i++)
        {
            var row = rows[i];
            if (i>0 && rows[i-1].EndTicks!=row.StartTicks) return false;
            if (row.Stats == null || row.Probing || row.Trend == null || row.Trend.Count != rows[0].Trend!.Count + i ||
                row.Transport != last.Transport || row.Size != last.Size || row.Plan != last.Plan ||
                row.Renderer != last.Renderer || row.Decoder != last.Decoder || row.Mode != last.Mode ||
                row.Display != last.Display || row.Editing || row.PlayerHz != last.PlayerHz ||
                row.Monitor != last.Monitor || row.FocusKey != last.FocusKey || row.Filter != last.Filter ||
                row.Filter is { Ready:false }) return false;
        }
        return true;
    }

    async void TakeLink(object sender, RoutedEventArgs e)
    {
        var current = session;
        if (current == null || smoke) { LinkDiff.Text = "Hãy mở phiên chiếu và chơi trong cùng một cảnh."; return; }
        Device d = current.CurrentDevice;
        Live[] rows = performance.ToArray();
        if (rows.Length == 0 || rows.Any(v=>v.FocusKey == null))
        {
            current.RequestComparison();
            LinkDiff.Text = "Đang xác nhận game trong 2 phút. Giữ nguyên game rồi bấm lấy lượt sau 60 mẫu liên tục.";
            return;
        }
        if (!Continuous(rows) || rows[^1].Transport is not ("usb" or "wifi") ||
            System.Diagnostics.Stopwatch.GetElapsedTime(rows[^1].EndTicks).TotalSeconds is <0 or >5 ||
            samples.Count == 0 || DateTime.UtcNow - samples.Last().Time > TimeSpan.FromSeconds(5))
        { LinkDiff.Text = "Cần 60 mẫu liên tục trong 57–63 giây, cùng cấu hình. Đợi hết đoạn log dồn, đóng trình sửa và dừng đo nhịp cửa sổ."; return; }
        var last = rows[^1];
        var captured = new DateTimeOffset(samples.Last().Time);
        int monitorHz = last.PlayerHz;
        if (d.Wireless != (last.Transport == "wifi")) { LinkDiff.Text = "Đường truyền vừa đổi. Hãy lấy lại lượt đo."; return; }
        bool consistent = last.Input?.Setup != null && rows.All(v => v.Input?.Setup == last.Input.Setup &&
            v.Input?.Rate == last.Input.Rate);
        string? reason = "Thiếu hoặc đã đổi cấu hình chuột";
        var scoped = consistent ? current.Window(rows[0],last,out reason) : null;
        var stats = LinkComparison.Video(rows.Select(v => v.Stats!).ToArray(), rows[0].Temp, last.Temp,Boundaries(rows));
        if (stats == null) { LinkDiff.Text = "Cần ít nhất 48 trong 60 mẫu đạt 20 khung/giây. Hãy chơi trong cảnh chuyển động."; return; }
        TakeLinkA.IsEnabled = TakeLinkB.IsEnabled = ClearLinks.IsEnabled = false;
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(4));
            var package = await GameTuning.Focus(d, limit.Token);
            var id = (await Android.Adb(limit.Token, "-s", d.Serial, "shell", "getprop", "ro.serialno")).Trim();
            var display = DisplayRate.Parse(await Android.Adb(limit.Token, "-s", d.Serial, "shell", "dumpsys", "display"));
            if (current != session || current.CurrentDevice != d || package == null || id.Length is < 4 or > 128 ||
                id is "unknown" or "default" || !id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.'))
            { LinkDiff.Text = "Chưa xác nhận được điện thoại và game. Hãy mở lại game rồi thử lại."; return; }
            if (Profiles.Key(package) != last.FocusKey || current.CurrentSharp?.SnapshotFilter() != last.Filter)
            { LinkDiff.Text = "Game hoặc bộ lọc vừa thay đổi. Hãy lấy lại lượt đo."; return; }
            if (monitorHz <= 0 || monitorHz != current.PlayerHz(out nint monitor) || monitor != last.Monitor || display.Current <= 0 ||
                last.Display.Current > 0 && last.Display.Current != display.Current)
            { LinkDiff.Text = "Tần số màn hình chưa rõ hoặc đã đổi. Mở lại phiên khi màn hình ổn định."; return; }
            var echo = d.Wireless ? LinkComparison.Fresh(last.Wifi, last.WifiAge) : LinkComparison.Fresh(last.Usb, last.UsbAge);
            var point = new LinkComparison(Profiles.Key(id + "/" + package), d.Wireless, last.Plan, last.Size, last.Mode,
                last.Decoder, last.Renderer, monitorHz, stats, last.Temp, echo,
                last.Input?.Setup, scoped, PcLoad.Mean(rows.Select(r => r.Pc).OfType<PcLoad>()), last.Input?.Rate ?? 0)
                { AndroidHz = display.Current, Captured = captured, Monitor=last.Monitor, Filter=last.Filter, InputNote=reason,
                  LowestTemp=rows.Min(r=>r.Temp), HighestTemp=rows.Max(r=>r.Temp) };
            if (sender == TakeLinkA) linkA = point; else linkB = point;
            RenderLinks();
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException or System.ComponentModel.Win32Exception)
        { LinkDiff.Text = "Chưa đọc được thông tin máy. Kiểm tra kết nối và thử lại."; }
        finally { TakeLinkA.IsEnabled = TakeLinkB.IsEnabled = ClearLinks.IsEnabled = true; }
    }

    void RenderLinks()
    {
        LinkSnapshots.Text = (linkA == null ? "" : "A · " + linkA.Summary()) +
            (linkB == null ? "" : (linkA == null ? "" : "\n") + "B · " + linkB.Summary());
        LinkDiff.Text = linkA != null && linkB != null ? LinkComparison.Compare(linkA, linkB) :
            linkA == null && linkB == null ? "" : "Lấy thêm lượt còn lại để so sánh.";
    }

    void ClearLinksClick(object sender, RoutedEventArgs e)
    {
        linkA = linkB = null;
        RenderLinks();
    }
}
