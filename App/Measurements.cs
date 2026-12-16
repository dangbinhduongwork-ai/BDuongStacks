using BDuong;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks");
    static string MeasurePreference => Path.Combine(DataDirectory, "auto-measure-usb.txt");
    readonly HashSet<string> measured = [];
    CancellationTokenSource? measurement;

    void LoadMeasurements()
    {
        if (smoke) return;
        try
        {
            AutoMeasure.IsChecked = File.Exists(MeasurePreference) && File.ReadAllText(MeasurePreference).Trim() == "on";
            string path = Path.Combine(DataDirectory, "last-measurement.json");
            if (File.Exists(path) && JsonSerializer.Deserialize<Benchmark>(File.ReadAllText(path)) is { } last)
                MeasureResult.Text = $"Lần trước · {File.GetLastWriteTime(path):dd/MM HH:mm}\n{last.Summary()}";
        }
        catch (Exception e) when (e is JsonException or IOException or UnauthorizedAccessException)
        { MeasureResult.Text = "Chưa đọc được báo cáo lần trước."; }
    }

    void MeasureSetting(object sender, RoutedEventArgs e)
    {
        if (smoke) return;
        try
        {
            Directory.CreateDirectory(DataDirectory);
            File.WriteAllText(MeasurePreference, AutoMeasure.IsChecked == true ? "on" : "off");
            Note(AutoMeasure.IsChecked == true ? "Khi cắm một điện thoại USB, cửa sổ đo sẽ hiển thị màn hình máy trong 15 giây." : "Đã tắt tự đo USB.");
        }
        catch (Exception ex) { Note("Không lưu được tùy chọn đo. " + ex.Message); }
    }

    async void MeasureClick(object sender, RoutedEventArgs e)
    {
        if (measurement != null) { measurement.Cancel(); return; }
        await MeasureNow();
    }

    async Task MeasureNow()
    {
        if (measurement != null || session != null || updating != null || closing ||
            phone is not { } info || device is not { Online: true } d) return;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        measurement = cts;
        Start.IsEnabled = ConnectPage.IsEnabled = MapPage.IsEnabled = VideoPage.IsEnabled = UpdateButton.IsEnabled = false;
        MeasureButton.Content = "Dừng đo";
        Nav.SelectedIndex = 3;
        State.Text = "Đang đo";
        MeasureResult.Text = "Đang đo trong 15 giây. Giữ hình chuyển động trên điện thoại để đánh giá FPS.";
        Note("Đang chiếu chỉ đọc. Bài đo không ghi hình hay gửi phím.");
        try
        {
            var result = await Diagnostics.Run(d, info, prefs.Options, cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            MeasureResult.Text = result.Summary();
            Note(result.Completed ? "Đã đo xong. Xem kết quả ở đầu trang Theo dõi." : "Chưa đủ dữ liệu. Kiểm tra kết nối, codec và thử lại.");
            if (result.Completed)
            {
                Directory.CreateDirectory(DataDirectory);
                string path = Path.Combine(DataDirectory, "last-measurement.json");
                File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(path + ".tmp", path, true);
            }
        }
        catch (OperationCanceledException) { MeasureResult.Text = "Đã dừng hoặc hết thời gian đo."; Note(MeasureResult.Text); }
        catch (Exception ex) { Note("Không hoàn tất bài đo. " + ex.Message); MeasureResult.Text = "Kiểm tra kết nối và thử lại."; }
        finally
        {
            measurement = null;
            ConnectPage.IsEnabled = MapPage.IsEnabled = VideoPage.IsEnabled = UpdateButton.IsEnabled = true;
            MeasureButton.Content = "Đo 15 giây";
            State.Text = "Sẵn sàng";
            Start.IsEnabled = phone != null;
            if (closing) Close();
        }
    }
}
