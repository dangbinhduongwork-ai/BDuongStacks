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
        if (phase == UpdatePhase.Idle && offered != null)
            hint = prepared ? $"{offered.Tag} đã tải · Bấm để xem và cập nhật" : $"Có {offered.Tag} · Bấm để xem thay đổi";
        UpdateDot.Visibility = phase == UpdatePhase.Idle && offered != null ? Visibility.Visible : Visibility.Collapsed;
        UpdateDot.Fill = prepared ? System.Windows.Media.Brushes.Turquoise : System.Windows.Media.Brushes.Gold;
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

    internal void UpdateResult(string result)
    {
        if (result == "ok") UpdateWorker.RefreshInstalledVersion();
        string text = result switch
        {
            "ok" => $"Đã cập nhật lên v{UpdateWorker.Current.ToString(3)}.",
            "recovered" => "Đã phục hồi bản cũ sau khi cập nhật bị ngắt. Bạn có thể thử cập nhật lại.",
            "invalid" => "Chưa cập nhật được. Tệp gốc hoặc gói tải không còn khớp. Hãy kiểm tra lại bản cập nhật.",
            "denied" => "Thư mục đang bị khóa hoặc thiếu quyền ghi. Đã giữ bản cũ.",
            _ => "Không thể hoàn tất cập nhật. Đã trở về bản cũ. Đóng các cửa sổ BDuongStacks khác và thử lại."
        };
        Note(text);
        UpdateDetail.Text = text;
    }

    async void UpdateClick(object sender, RoutedEventArgs e)
    {
        if (updating != null) { updating.Cancel(); return; }
        if (!CanDiscover) return;
        using var lifetime = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        updating = lifetime;
        backgroundUpdate?.Cancel();
        var token = lifetime.Token;
        lifetime.CancelAfter(TimeSpan.FromSeconds(25));
        Start.IsEnabled = MeasureButton.IsEnabled = false;
        SetUpdateAction(UpdatePhase.Checking);
        bool currentVersion = false;
        bool committed = false;
        var current = typeof(MainWindow).Assembly.GetName().Version!;
        try
        {
            await backgroundTask;
            token.ThrowIfCancellationRequested();
            var client = new UpdateClient(web);
            Note($"Đang kiểm tra bản mới trên GitHub · v{current.ToString(3)}");
            // A prepared patch remains usable in this session even when the
            // network drops. Reauthenticate the local manifest before offering it.
            var release = prepared && offered != null ? offered : await client.Check(current, token);
            token.ThrowIfCancellationRequested();
            if (release == null) { prepared = false; offered = null; currentVersion = true; Note($"Bạn đang dùng bản mới nhất · v{current.ToString(3)}"); return; }
            UpdateBundle bundle;
            if (prepared && release == offered)
            {
                try { bundle = UpdateBundle.Load(UpdateWorker.Cache(release), release, current); }
                catch (Exception failure) when (failure is IOException or InvalidDataException or UnauthorizedAccessException)
                {
                    prepared = false;
                    bundle = await client.Select(release, current, token);
                }
            }
            else bundle = await client.Select(release, current, token);
            token.ThrowIfCancellationRequested();
            lifetime.CancelAfter(Timeout.InfiniteTimeSpan);
            prepared &= offered?.Version == release.Version;
            offered = release;
            if (ReleaseDialog(release, bundle.IsPatch).ShowDialog() != true)
            { Note("Đã hoãn cập nhật."); return; }
            lifetime.CancelAfter(TimeSpan.FromMinutes(8));
            SetUpdateAction(UpdatePhase.Downloading);
            Note($"Đang tải và xác minh {release.Tag}…");
            var progress = new Progress<int>(n =>
            {
                if (updating == lifetime && !closing && UpdateButton.IsEnabled) SetUpdateAction(UpdatePhase.Downloading, n);
            });
            string cache = UpdateWorker.Cache(release);
            await client.Prepare(bundle, cache, progress, token);
            prepared = bundle.IsPatch;
            if (!await Task.Run(() => UpdateFiles.MatchesBase(bundle, cache, AppContext.BaseDirectory, token), token))
            {
                token.ThrowIfCancellationRequested();
                if (!GlassDialog.Confirm(this, "Cần sửa tệp gốc",
                    "Một số tệp cài đặt đã thay đổi hoặc bị thiếu. Tải thêm ZIP đầy đủ để sửa và cập nhật?", "Tải ZIP đầy đủ"))
                { Note("Đã hoãn sửa. Chưa thay đổi ứng dụng."); return; }
                bundle = bundle.Full();
                await client.Prepare(bundle, cache, progress, token);
            }
            token.ThrowIfCancellationRequested();
            if (session != null || measurement != null || closing) return;
            UpdateButton.IsEnabled = false;
            if (!Save() || !FlushProfiles())
            {
                Note("Tạm dừng cập nhật vì còn hồ sơ chưa lưu. Thử lưu lại trước khi mở lại ứng dụng.");
                return;
            }
            Note("Đã xác minh. Đang chuẩn bị mở lại ứng dụng…");
            await UpdateWorker.Begin(release, !bundle.IsPatch, token);
            committed = true;
            Close();
        }
        catch (OperationCanceledException) { if (!closing) Note("Đã dừng cập nhật. Bấm lại để tải tiếp nếu có dữ liệu dở."); }
        catch (Exception ex)
        {
            if (!closing) Note("Không cập nhật được. " + (ex is InvalidDataException ? ex.Message : "Kiểm tra mạng hoặc mở GitHub Releases trong Hướng dẫn."));
        }
        finally
        {
            updating = null;
            if (!closing && !committed)
            {
                UpdateButton.IsEnabled = true;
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
