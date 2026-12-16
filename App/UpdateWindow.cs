using BDuong;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BDuongStacks;

public partial class MainWindow
{
    static readonly HttpClient web = new() { Timeout = TimeSpan.FromSeconds(30) };
    CancellationTokenSource? updating;

    readonly System.Windows.Threading.DispatcherTimer updateFeedback = new() { Interval = TimeSpan.FromSeconds(4) };

    enum UpdatePhase { Idle, Checking, Downloading, Current }
    static readonly Geometry DownloadIcon = Geometry.Parse("M10 2V12 M5.8 7.8L10 12L14.2 7.8 M3 12V15Q3 17 5 17H15Q17 17 17 15V12");
    static readonly Geometry StopIcon = Geometry.Parse("M7 6H13Q14 6 14 7V13Q14 14 13 14H7Q6 14 6 13V7Q6 6 7 6Z");
    static readonly Geometry CurrentIcon = Geometry.Parse("M3 10L8 15L17 5");

    void SetUpdateAction(UpdatePhase phase = UpdatePhase.Idle, int percent = 0)
    {
        updateFeedback.Stop();
        percent = Math.Clamp(percent, 0, 100);
        bool checking = phase == UpdatePhase.Checking;
        bool busy = checking || phase == UpdatePhase.Downloading;
        string hint = phase switch
        {
            UpdatePhase.Checking => "Đang kiểm tra bản mới · Bấm để hủy",
            UpdatePhase.Downloading => $"Đang tải {percent}% · Bấm để hủy",
            UpdatePhase.Current => "Bạn đang dùng bản mới nhất · Bấm để kiểm tra lại",
            _ => "Kiểm tra cập nhật trên GitHub"
        };
        AutomationProperties.SetName(UpdateButton, hint);
        UpdateSymbol.Data = busy ? StopIcon : phase == UpdatePhase.Current ? CurrentIcon : DownloadIcon;
        UpdateSymbol.Fill = busy ? UpdateSymbol.Stroke : null;
        UpdateRing.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        RingAngle.BeginAnimation(RotateTransform.AngleProperty, null);
        if (busy)
        {
            // WPF measures dash lengths in multiples of stroke thickness.
            double stroke = UpdateRing.StrokeThickness;
            double circumference = Math.PI * (UpdateRing.Width - stroke) / stroke;
            UpdateRing.StrokeDashArray = new DoubleCollection { circumference, circumference };
            UpdateRing.StrokeDashOffset = circumference * (1 - (checking ? .32 : percent / 100d));
            if (checking && Glass.Motion)
                RingAngle.BeginAnimation(RotateTransform.AngleProperty, new DoubleAnimation(-90, 270, TimeSpan.FromSeconds(1.05))
                    { RepeatBehavior = RepeatBehavior.Forever });
        }
        if (phase == UpdatePhase.Current) updateFeedback.Start();
    }

    async void UpdateClick(object sender, RoutedEventArgs e)
    {
        if (updating != null) { updating.Cancel(); return; }
        if (closing || session != null || measurement != null) return;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        updating = lifetime;
        var token = lifetime.Token;
        lifetime.CancelAfter(TimeSpan.FromSeconds(25));
        Start.IsEnabled = MeasureButton.IsEnabled = false;
        SetUpdateAction(UpdatePhase.Checking);
        bool currentVersion = false;
        var current = typeof(MainWindow).Assembly.GetName().Version!;
        try
        {
            var client = new UpdateClient(web);
            Note($"Đang kiểm tra bản mới trên GitHub · v{current.ToString(3)}");
            var release = await client.Check(current, token);
            token.ThrowIfCancellationRequested();
            if (release == null) { currentVersion = true; Note($"Bạn đang dùng bản mới nhất · v{current.ToString(3)}"); return; }
            lifetime.CancelAfter(Timeout.InfiniteTimeSpan);
            bool zip = !Directory.EnumerateFiles(AppContext.BaseDirectory, "unins*.exe").Any();
            string action = zip ? "Tải ZIP đã xác minh và mở thư mục chứa bản mới?" :
                "Tải và xác minh bộ cài? BDuongStacks sẽ đóng khi trình cài đặt mở. Bộ phím được giữ lại.";
            if (!GlassDialog.Confirm(this, "Đã có bản cập nhật", $"BDuongStacks v{current.ToString(3)} → {release.Tag}\n\n{action}", zip ? "Tải ZIP" : "Tải bộ cài"))
            { Note("Đã hoãn cập nhật."); return; }
            lifetime.CancelAfter(TimeSpan.FromMinutes(8));
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BDuongStacks", "updates", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, release.Asset(zip));
            SetUpdateAction(UpdatePhase.Downloading);
            Note($"Đang tải và xác minh {release.Tag}…");
            var progress = new Progress<int>(n =>
            {
                if (updating == lifetime && !closing) SetUpdateAction(UpdatePhase.Downloading, n);
            });
            await client.Download(release, zip, path, progress, token);
            token.ThrowIfCancellationRequested();
            if (session != null || closing) return;
            if (zip)
            {
                Note("Đã xác minh ZIP. Giải nén vào thư mục mới rồi chạy BDuongStacks.exe.");
                Process.Start(new ProcessStartInfo(folder) { UseShellExecute = true });
                return;
            }
            Save();
            using var installer = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true, WorkingDirectory = folder });
            if (installer == null) throw new IOException("Không thể mở bộ cài.");
            Close();
        }
        catch (OperationCanceledException) { if (!closing) Note("Đã hủy hoặc hết thời gian cập nhật."); }
        catch (Exception ex)
        {
            if (!closing) Note("Không cập nhật được. " + (ex is InvalidDataException ? ex.Message : "Kiểm tra mạng hoặc mở GitHub Releases trong Hướng dẫn."));
        }
        finally
        {
            updating = null;
            if (!closing)
            {
                SetUpdateAction(currentVersion ? UpdatePhase.Current : UpdatePhase.Idle);
                Start.IsEnabled = MeasureButton.IsEnabled = session == null && phone != null;
            }
        }
    }

    void OpenReleases(object sender, RoutedEventArgs e)
    {
        try { Process.Start(new ProcessStartInfo($"https://github.com/{ReleaseInfo.Repository}/releases/latest") { UseShellExecute = true }); }
        catch (Exception) { Note("Không mở được trình duyệt."); }
    }
}
