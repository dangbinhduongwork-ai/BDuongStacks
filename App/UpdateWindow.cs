using BDuong;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    static readonly HttpClient web = new() { Timeout = TimeSpan.FromSeconds(30) };
    CancellationTokenSource? updating;

    readonly System.Windows.Threading.DispatcherTimer updateFeedback = new() { Interval = TimeSpan.FromSeconds(4) };

    void SetUpdateAction(string text, string? state = null)
    {
        updateFeedback.Stop();
        UpdateButton.Tag = state;
        UpdateButton.Content = text;
        if (state == "Current") updateFeedback.Start();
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
        SetUpdateAction("Hủy kiểm tra", "Cancel");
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
            if (MessageBox.Show(this, $"BDuongStacks v{current.ToString(3)} → {release.Tag}\n\n{action}",
                "Đã có bản cập nhật", MessageBoxButton.YesNo, MessageBoxImage.Information) != MessageBoxResult.Yes)
            { Note("Đã hoãn cập nhật."); return; }
            lifetime.CancelAfter(TimeSpan.FromMinutes(8));
            string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "BDuongStacks", "updates", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, release.Asset(zip));
            SetUpdateAction("Hủy tải", "Cancel");
            Note($"Đang tải và xác minh {release.Tag}…");
            var progress = new Progress<int>(n =>
            {
                if (updating == lifetime && !closing) SetUpdateAction($"Hủy tải · {n}%", "Cancel");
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
                if (currentVersion) SetUpdateAction("Bản mới nhất", "Current");
                else SetUpdateAction("Cập nhật");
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
