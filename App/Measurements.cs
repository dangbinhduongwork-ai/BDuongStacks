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
    readonly QuickLinkMeter quickMeter = new();
    CancellationTokenSource? measurement;
    bool Compare => CompareEffects.IsChecked == true;
    string MeasureLabel => device?.Wireless==true ? "Đo Wi-Fi 15 giây" : UsbMeasureLabel;
    string UsbMeasureLabel => Extended ? "Đo chuyên sâu" : Compare && Glass.Motion ? "Đo 4 lượt" : "Đo 15 giây";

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

    void UpdateMeasureButtons()
    {
        MeasureButton.Content = MeasureLabel;
        MeasureShort.Visibility = device?.Wireless!=true && (Extended || Compare && Glass.Motion)
            ? Visibility.Visible : Visibility.Collapsed;
    }

    void ShowLastResult()
    {
        UpdateMeasureButtons();
        if (device?.Wireless==true) StudyResult.Text = "";
        else LoadStudy();
        FrameChart.Visibility = Visibility.Collapsed;
        FrameInfo.Text = "";
        MeasureResult.Text = Compare ? "Kết nối Android qua USB để so sánh chuyển động của thanh công cụ." :
            "Kết nối Android để đo FPS hiển thị và độ trễ đường truyền.";
        bool wifi=device?.Wireless==true;
        bool effectsEnabled = !wifi && Compare && Glass.Motion;
        if (Compare && !effectsEnabled) MeasureResult.Text = "Windows đã tắt chuyển động. Có thể đo FPS và khứ hồi trong 15 giây.";
        if (wifi) MeasureResult.Text = "Wi-Fi · bấm Đo Wi-Fi để đo 15 giây. Các tùy chọn chuyên sâu dành cho USB.";
        string path = Path.Combine(DataDirectory, wifi ? "last-wifi-measurement.json" :
            effectsEnabled ? "last-effects.json" : "last-measurement.json");
        if (!File.Exists(path)) return;
        try
        {
            string json = File.ReadAllText(path);
            var effects = effectsEnabled ? JsonSerializer.Deserialize<EffectsReport>(json) : null;
            var basic = effectsEnabled ? null : JsonSerializer.Deserialize<Benchmark>(json);
            string? result = effects?.Summary() ?? basic?.Summary();
            if (basic!=null) result+="\n"+MeasurementPlan.Advice(basic);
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
            Note(AutoMeasure.IsChecked == true ? "Tự đo khi kết nối một điện thoại USB · " + UsbMeasureLabel : "Đã tắt tự đo USB.");
        }
        catch (Exception ex) { Note("Không lưu được tùy chọn đo. " + ex.Message); }
    }

    void UpdateCameraDelay(object sender, RoutedEventArgs e)
    {
        if (CameraComparison==null) return;
        if (sender!=CameraMatched) CameraMatched.IsChecked=false;
        static string Show(string pairs,CameraDelay? value,bool includeResolution=true) => string.IsNullOrWhiteSpace(pairs) ?
            "Chưa nhập số khung." : value?.Summary(includeResolution) ??
            "Kiểm tra FPS quay (30–2000) và từng cặp như 40-52. Tối đa 200 cặp, mỗi lần từ 0 đến 10 giây.";
        var a=CameraDelay.FromFrames(CaptureRate.Text,CapturePairs.Text,out bool repeatA);
        var b=CameraDelay.FromFrames(CameraRateB.Text,CameraPairsB.Text,out bool repeatB);
        const string repeat="Trùng khung bấm hoặc phản hồi. Mỗi lần bấm cần một phản hồi riêng. Ngăn các video khác nhau bằng dấu |.";
        CaptureSummary.Text=repeatA ? repeat : Show(CapturePairs.Text,a);
        CameraSummaryB.Text=repeatB ? repeat : Show(CameraPairsB.Text,b,a?.Rate!=b?.Rate);
        CameraMatched.IsEnabled=a!=null && b!=null && a.Rate==b.Rate && a.Time.Count>=30 && b.Time.Count>=30;
        CameraComparison.Text=string.IsNullOrWhiteSpace(CapturePairs.Text) || string.IsNullOrWhiteSpace(CameraPairsB.Text)
            ? "Nhập cả hai lượt để so sánh." : CameraDelay.Compare(a,b,CameraMatched.IsChecked==true);
    }

    void ClearCameraClick(object sender,RoutedEventArgs e)
    {
        CapturePairs.Clear();
        CameraPairsB.Clear();
        CaptureRate.Text=CameraRateB.Text="240";
    }

    async Task TryAutoMeasure()
    {
        if (smoke || !CanDiscover || phone == null ||
            device is not { } d || !MeasurementPlan.CanAuto(d,list,AutoMeasure.IsChecked==true) ||
            !measured.Add(d.Serial)) return;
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

    async void MeasureShortClick(object sender, RoutedEventArgs e) => await MeasureNow(false,quick:true);

    async void CompareVideoClick(object sender, RoutedEventArgs e) => await MeasureNow(false, true);

    async void CompareSharpClick(object sender, RoutedEventArgs e) => await MeasureNow(false, compareSharp: true);
    async Task MeasureNow(bool automatic, bool compareVideo = false, bool compareSharp = false, bool optimize = false, GraphicsAdapter? against = null, Options? playTrial = null, bool quick = false)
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
        MeasureShort.Visibility = Visibility.Collapsed;
        MeasureButton.Content = "Dừng đo";
        Nav.SelectedIndex = 4;
        State.Text = "Đang đo";
        var request=MeasurementPlan.For(d,!quick && Compare,!quick && Extended);
        MeasureResult.Text = request.Effects ? "Đang so sánh 4 lượt. Giữ nguyên cửa sổ chiếu và cùng cảnh chuyển động trên điện thoại." :
            "Đang đo trong 15 giây. Giữ hình chuyển động trên điện thoại để đánh giá FPS.";
        Note("Đang chiếu chỉ đọc. Bài đo không ghi hình hay gửi phím.");
        try
        {
            // Use live device data even if the phone has been connected for hours.
            info = await Android.Probe(d.Serial,cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            if (info.BatteryC>=43 && (automatic || request.Study || compareSharp || compareVideo))
            {
                MeasureResult.Text = $"Pin {info.BatteryC:0.#} °C · tạm dừng bài đo. Chờ máy nguội rồi bấm đo lại.";
                Note(MeasureResult.Text);
                return;
            }
            var stream=MeasurementPlan.Stream(prefs.Options,d,MonitorRate.Current(this));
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
            if ((automatic || request.Effects || request.Study) && !physical)
            { MeasureResult.Text = "Cần một điện thoại Android thật kết nối qua USB."; return; }
            var package = request.Study ? await GameTuning.Focus(d, cts.Token) : null;
            var baseline = await FrameStats.Read(d, cts.Token);
            cts.Token.ThrowIfCancellationRequested();
            EffectsReport? first = null;
            bool moving;
            bool complete;
            if (request.Effects && Glass.Motion)
            {
                var report = await EffectsProbe.Run(d, info, stream, cts.Token);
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
                if (request.Effects) MeasureResult.Text = "Windows đã tắt chuyển động. Đang đo FPS và khứ hồi trong 15 giây.";
                var result = await Diagnostics.Run(d, info, stream, cts.Token);
                cts.Token.ThrowIfCancellationRequested();
                result = result with { RunId = runId, PhysicalUsb = physical, Hwui = await ShowFrames(d, baseline, cts.Token), Pacing = lastPacing };
                MeasureResult.Text = (request.Effects ? "Windows đã tắt chuyển động. Đã chuyển sang đo 15 giây.\n" : "") + result.Summary() + "\n" + MeasurementPlan.Advice(result);
                complete = result.Completed;
                moving = PerformanceStudy.Moving(result);
                string file = d.Wireless ? "wifi-measurement.json" : "measurement.json";
                StoreResult("attempt-"+file, result);
                if (complete)
                {
                    StoreResult("last-"+file, result);
                    var identity=d.Wireless ? wifiUsbId : physical ? d.Serial : null;
                    string pair=quickMeter.Add(identity==null?null:Profiles.Key(identity),d.Wireless,result,DateTimeOffset.UtcNow);
                    if (pair.Length>0) MeasureResult.Text+="\n"+pair;
                }
            }
            if (request.Study && moving)
            {
                try { await RunStudy(d, info, stream, first, package, runId, cts.Token); }
                catch (OperationCanceledException) { StudyResult.Text = "Đã dừng đo chuyên sâu. Giữ kết quả lượt đầu."; return; }
                catch (Exception ex)
                {
                    StudyResult.Text = "Đo chuyên sâu bị gián đoạn. Giữ kết quả lượt đầu. " +
                        ex.Message.Replace(d.Serial, "Android", StringComparison.Ordinal);
                    return;
                }
            }
            else if (request.Study) StudyResult.Text = "Bỏ qua đo thêm. Cần đủ mẫu và giữ cùng một cảnh chuyển động.";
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
            UpdateMeasureButtons();
            State.Text = "Sẵn sàng";
            Start.IsEnabled = phone != null;
            if (closing) Close();
        }
    }
}
