using BDuong;
using System.IO;
using System.Text.Json;
using System.Windows;

namespace BDuongStacks;

public partial class MainWindow
{
    static readonly string DataDirectory = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks");
    static string MeasurePreference => Path.Combine(DataDirectory, "auto-measure-usb.txt");
    static string ComparePreference => Path.Combine(DataDirectory, "compare-effects.txt");
    readonly HashSet<string> measured = [];
    CancellationTokenSource? measurement;
    bool Compare => CompareEffects.IsChecked == true;
    string MeasureLabel => Extended ? "Đo chuyên sâu" : Compare && Glass.Motion ? "Đo 4 lượt" : "Đo 15 giây";

    void LoadMeasurements()
    {
        if (smoke) return;
        try
        {
            static bool Enabled(string file) => File.Exists(file) && File.ReadAllText(file).Trim() == "on";
            AutoMeasure.IsChecked = Enabled(MeasurePreference);
            CompareEffects.IsChecked = Enabled(ComparePreference);
            ExtendedStudy.IsChecked = Enabled(StudyPreference);
            ShowLastResult();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { MeasureResult.Text = "Chưa đọc được tùy chọn đo."; }
    }

    void ShowLastResult()
    {
        MeasureButton.Content = MeasureLabel;
        LoadStudy();
        FrameChart.Visibility = Visibility.Collapsed;
        FrameInfo.Text = "";
        MeasureResult.Text = Compare ? "Kết nối Android qua USB để so sánh chuyển động của thanh công cụ." :
            "Kết nối Android để đo FPS hiển thị và độ trễ đường truyền.";
        bool effectsEnabled = Compare && Glass.Motion;
        if (Compare && !effectsEnabled) MeasureResult.Text = "Windows đã tắt chuyển động. Có thể đo FPS và khứ hồi trong 15 giây.";
        string path = Path.Combine(DataDirectory, effectsEnabled ? "last-effects.json" : "last-measurement.json");
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path);
            var effects = effectsEnabled ? JsonSerializer.Deserialize<EffectsReport>(json) : null;
            var basic = effectsEnabled ? null : JsonSerializer.Deserialize<Benchmark>(json);
            string? result = effects?.Summary() ?? basic?.Summary();
            if ((effects?.Hwui ?? basic?.Hwui) is { } hwui) FrameInfo.Text = "Dựng giao diện Android · HWUI · " + hwui;
            if ((effects?.Pacing ?? basic?.Pacing) is { } rhythm) FrameInfo.Text += "\n" + rhythm.Summary();
            if (result != null) MeasureResult.Text = $"Lần trước · {File.GetLastWriteTime(path):dd/MM HH:mm}\n{result}";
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
            File.WriteAllText(ComparePreference, Compare ? "on" : "off");
            File.WriteAllText(StudyPreference, Extended ? "on" : "off");
            ShowLastResult();
            Note(AutoMeasure.IsChecked == true ? "Tự đo khi kết nối một điện thoại USB · " + MeasureLabel : "Đã tắt tự đo USB.");
        }
        catch (Exception ex) { Note("Không lưu được tùy chọn đo. " + ex.Message); }
    }

    async Task TryAutoMeasure()
    {
        if (smoke || !CanDiscover || phone == null ||
            AutoMeasure.IsChecked != true || device is not { Online: true } d || !Diagnostics.IsUsb(d) ||
            list.Count(Diagnostics.IsUsb) != 1 || !measured.Add(d.Serial)) return;
        await MeasureNow(true);
    }

    async void MeasureClick(object sender, RoutedEventArgs e)
    {
        if (measurement != null) { measurement.Cancel(); return; }
        await MeasureNow(false);
    }

    static void StoreResult<T>(string name, T result)
    {
        Directory.CreateDirectory(DataDirectory);
        string path = Path.Combine(DataDirectory, name);
        File.WriteAllText(path + ".tmp", JsonSerializer.Serialize(result, new JsonSerializerOptions { WriteIndented = true }));
        File.Move(path + ".tmp", path, true);
    }

    async void CompareVideoClick(object sender, RoutedEventArgs e) => await MeasureNow(false, true);

    async void CompareSharpClick(object sender, RoutedEventArgs e) => await MeasureNow(false, compareSharp: true);
    async Task MeasureNow(bool automatic, bool compareVideo = false, bool compareSharp = false, bool optimize = false, GraphicsAdapter? against = null, Options? playTrial = null)
    {
        if (!CanDiscover ||
            phone is not { } info || device is not { Online: true } d) return;
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(life.Token);
        backgroundUpdate?.Cancel();
        measurement = cts;
        SharpPage.IsEnabled = CompareVideoPanel.IsEnabled = false;
        TunePanel.IsEnabled = false;
        Start.IsEnabled = ConnectPage.IsEnabled = MapPage.IsEnabled = VideoPage.IsEnabled = UpdateButton.IsEnabled = false;
        AutoMeasure.IsEnabled = ExtendedStudy.IsEnabled = CompareEffects.IsEnabled = false;
        FrameChart.Visibility = Visibility.Collapsed;
        FrameInfo.Text = "";
        StudyResult.Text = "";
        MeasureButton.Content = "Dừng đo";
        Nav.SelectedIndex = 4;
        State.Text = "Đang đo";
        MeasureResult.Text = Compare ? "Đang so sánh 4 lượt. Giữ nguyên cửa sổ chiếu và cùng cảnh chuyển động trên điện thoại." :
            "Đang đo trong 15 giây. Giữ hình chuyển động trên điện thoại để đánh giá FPS.";
        Note("Đang chiếu chỉ đọc. Bài đo không ghi hình hay gửi phím.");
        try
        {
            if (compareSharp)
            {
                await CompareSharpening(d, info, cts.Token, optimize, against, playTrial);
                return;
            }
            if (compareVideo)
            {
                await ComparePlayback(d, info, cts.Token);
                return;
            }
            bool physical;
            try { physical = await Diagnostics.PhysicalPhone(d, cts.Token); }
            catch (Exception ex) when (automatic && ex is IOException or TimeoutException)
            {
                cts.Token.ThrowIfCancellationRequested();
                await Task.Delay(1500, cts.Token);
                physical = await Diagnostics.PhysicalPhone(d, cts.Token);
            }
            var runId = Guid.NewGuid();
            if ((automatic || Compare || Extended) && !physical)
            { MeasureResult.Text = "Cần một điện thoại Android thật kết nối qua USB."; return; }
            if (Extended) info = info with { BatteryC = await Battery(d, cts.Token) };
            var package = Extended ? await GameTuning.Focus(d, cts.Token) : null;
            var baseline = await FrameStats.Read(d, cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            EffectsReport? first = null;
            bool moving;
            bool complete;
            if (Compare && Glass.Motion)
            {
                var report = await EffectsProbe.Run(d, info, prefs.Options, cts.Token);
                cts.Token.ThrowIfCancellationRequested();
                report = report with { RunId = runId, PhysicalUsb = physical, Hwui = await ShowFrames(d, baseline, cts.Token), Pacing = lastPacing };
                MeasureResult.Text = report.Summary();
                first = report;
                moving = complete = report.Completed;
                StoreResult("attempt-effects.json", report);
                if (complete) StoreResult("last-effects.json", report);
            }
            else
            {
                if (Compare) MeasureResult.Text = "Windows đã tắt chuyển động. Đang đo FPS và khứ hồi trong 15 giây.";
                var result = await Diagnostics.Run(d, info, prefs.Options, cts.Token);
                cts.Token.ThrowIfCancellationRequested();
                result = result with { RunId = runId, PhysicalUsb = physical, Hwui = await ShowFrames(d, baseline, cts.Token), Pacing = lastPacing };
                MeasureResult.Text = (Compare ? "Windows đã tắt chuyển động. Đã chuyển sang đo 15 giây.\n" : "") + result.Summary();
                complete = result.Completed;
                moving = PerformanceStudy.Moving(result);
                StoreResult("attempt-measurement.json", result);
                if (complete) StoreResult("last-measurement.json", result);
            }
            if (Extended && moving)
            {
                try { await RunStudy(d, info, prefs.Options, first, package, runId, cts.Token); }
                catch (OperationCanceledException) { StudyResult.Text = "Đã dừng đo chuyên sâu. Giữ kết quả lượt đầu."; return; }
                catch (Exception ex)
                {
                    StudyResult.Text = "Đo chuyên sâu bị gián đoạn. Giữ kết quả lượt đầu. " +
                        ex.Message.Replace(d.Serial, "Android", StringComparison.Ordinal);
                    return;
                }
            }
            else if (Extended) StudyResult.Text = "Bỏ qua đo thêm. Cần đủ mẫu và giữ cùng một cảnh chuyển động.";
            Note(complete ? "Đã đo xong. Xem kết quả ở đầu trang Theo dõi." : "Chưa đủ điều kiện. Xem lý do trong Theo dõi. Đã giữ kết quả hợp lệ gần nhất.");
        }
        catch (OperationCanceledException) { MeasureResult.Text = "Đã dừng hoặc hết thời gian đo."; Note(MeasureResult.Text); }
        catch (Exception ex)
        {
            MeasureResult.Text = "Không hoàn tất bài đo. " + ex.Message.Replace(d.Serial, "Android", StringComparison.Ordinal);
            Note(MeasureResult.Text);
        }
        finally
        {
            measurement = null;
            SharpPage.IsEnabled = CompareVideoPanel.IsEnabled = true;
            TunePanel.IsEnabled = true;
            ConnectPage.IsEnabled = MapPage.IsEnabled = VideoPage.IsEnabled = UpdateButton.IsEnabled = true;
            AutoMeasure.IsEnabled = ExtendedStudy.IsEnabled = CompareEffects.IsEnabled = true;
            MeasureButton.Content = MeasureLabel;
            State.Text = "Sẵn sàng";
            Start.IsEnabled = phone != null;
            if (closing) Close();
        }
    }
}
