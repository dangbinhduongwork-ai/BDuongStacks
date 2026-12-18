using BDuong;
using System.IO;
using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class MainWindow
{
    static string UpdateSetting => Path.Combine(DataDirectory, "update-mode.txt");
    readonly DispatcherTimer updateTimer = new();
    CancellationTokenSource? backgroundUpdate;
    Task backgroundTask = Task.CompletedTask;
    ReleaseInfo? offered;
    bool prepared, updateSettingsReady;
    UpdateMode Mode => UpdatePreference.SelectedIndex switch { 0 => UpdateMode.Auto, 1 => UpdateMode.Notify, _ => UpdateMode.Manual };
    bool UpdateBusy => smoke || closing || session != null || measurement != null || updating != null;

    void StartUpdates()
    {
        if (smoke || !ProductBuild.CanUpdate) return;
        UpdateMode value = UpdateMode.Auto;
        try
        {
            if (File.Exists(UpdateSetting) && (!Enum.TryParse(File.ReadAllText(UpdateSetting), out value) || !Enum.IsDefined(value)))
                value = UpdateMode.Manual;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { value = UpdateMode.Manual; }
        UpdatePreference.SelectedIndex = (int)value;
        updateSettingsReady = true;
        updateTimer.Tick += (_, _) =>
        {
            updateTimer.Stop();
            if (backgroundUpdate == null) backgroundTask = CheckWhenIdle();
        };
        Schedule(TimeSpan.FromSeconds(20));
    }

    void Schedule(TimeSpan delay)
    {
        updateTimer.Stop();
        if (ProductBuild.CanUpdate && !closing && !smoke && Mode != UpdateMode.Manual)
        {
            updateTimer.Interval = delay;
            updateTimer.Start();
        }
    }

    void UpdateModeChanged(object sender, SelectionChangedEventArgs e)
    {
        if (!updateSettingsReady || smoke) return;
        backgroundUpdate?.Cancel();
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(UpdateSetting, Mode.ToString());
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        { Note("Không thể lưu tùy chọn cập nhật."); }
        if (Mode == UpdateMode.Manual) { offered = null; prepared = false; }
        if (updating == null) SetUpdateAction();
        Schedule(TimeSpan.FromSeconds(5));
    }

    async Task CheckWhenIdle()
    {
        if (!UpdatePolicy.MayCheck(Mode, UpdateBusy)) { Schedule(TimeSpan.FromMinutes(2)); return; }
        using var source = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        backgroundUpdate = source;
        var token = source.Token;
        var next = TimeSpan.FromHours(6);
        try
        {
            source.CancelAfter(TimeSpan.FromSeconds(25));
            var client = new UpdateClient(web);
            var release = await client.Check(UpdateWorker.Current, token);
            token.ThrowIfCancellationRequested();
            if (UpdateBusy) return;
            if (release == null)
            {
                prepared = false; offered = null;
                UpdateDetail.Text = "Bạn đang dùng bản mới nhất. Kiểm tra lại sau 6 giờ khi ứng dụng rảnh.";
                return;
            }
            var bundle = await client.Select(release, UpdateWorker.Current, token);
            token.ThrowIfCancellationRequested();
            if (UpdateBusy) return;
            offered = release; prepared = false;
            SetUpdateAction();
            UpdateDetail.Text = $"Có {release.Tag}. Bấm biểu tượng cập nhật để xem thay đổi.";
            if (!UpdatePolicy.MayPrefetch(Mode, UpdateBusy, bundle.IsPatch)) return;
            source.CancelAfter(TimeSpan.FromMinutes(8));
            var progress = new Progress<int>(p =>
            {
                if (backgroundUpdate == source && !token.IsCancellationRequested && !UpdateBusy)
                    UpdateDetail.Text = $"Đang tải trước {release.Tag} · {Math.Clamp(p,0,100)}%";
            });
            await client.Prepare(bundle, UpdateWorker.Cache(release), progress, token);
            token.ThrowIfCancellationRequested();
            prepared = true;
            UpdateDetail.Text = $"{release.Tag} đã tải và xác minh. Bấm biểu tượng cập nhật khi muốn mở lại.";
        }
        catch (OperationCanceledException)
        {
            next = TimeSpan.FromMinutes(5);
            if (!closing) UpdateDetail.Text = "Đã dừng tác vụ nền. Bạn có thể bấm nút cập nhật khi cần.";
        }
        catch (Exception)
        {
            next = TimeSpan.FromMinutes(30);
            UpdateDetail.Text = "Chưa kiểm tra hoặc tải được bản mới. Sẽ thử lại sau.";
        }
        finally
        {
            backgroundUpdate = null;
            if (!closing && updating == null) SetUpdateAction();
            Schedule(next);
        }
    }

    internal GlassDialog ReleaseDialog(ReleaseInfo release, bool patch)
    {
        string action = !patch ? "Cần tải ZIP đầy đủ." : prepared && offered?.Version == release.Version
            ? "Gói thay đổi đã tải sẵn." : "Chỉ tải các tệp thay đổi.";
        var panel = new ScrollViewer
        {
            MaxHeight = 185, Margin = new Thickness(0, 12, 0, 0), VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Content = new TextBlock
            {
                Text = release.Notes.Length == 0 ? "Xem thêm trong GitHub Releases." : release.Notes,
                TextWrapping = TextWrapping.Wrap, Foreground = Brushes.White, LineHeight = 21
            }
        };
        var dialog = new GlassDialog($"Cập nhật {release.Tag}",
            $"BDuongStacks v{UpdateWorker.Current.ToString(3)} → {release.Tag}\n{action} Ứng dụng sẽ lưu bộ phím và mở lại.",
            "Cập nhật và mở lại", extra: panel) { Owner = this };
        dialog.Cancel.Content = "Để sau";
        return dialog;
    }
}
