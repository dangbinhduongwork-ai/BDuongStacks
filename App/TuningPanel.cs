using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace BDuongStacks;

public partial class MainWindow
{
    TuningProfile? displayedTuning;
    string? tuningPackage;
    int tuningRequest;

    void PresentTuning(string? package, TuningProfile? profile, bool fromDevice = false)
    {
        tuningRequest++;
        tuningPackage = package;
        ShowHistory(package);
        displayedTuning = profile;
        ReloadTuning.IsEnabled = phone != null;
        TuneChoices.Visibility = profile == null ? Visibility.Collapsed : Visibility.Visible;
        TuneDetails.Text = profile == null ? "Chọn Đo chuyên sâu qua USB để so sánh codec và tìm mức FPS duy trì được." :
            profile.Report.Summary();
        if (profile == null) return;
        TuneScope.Text = package == null ? "Mặc định điện thoại" :
            (fromDevice ? "Đang dùng mặc định máy · " : "Ứng dụng · ") + package;
        var best = profile.Report.Best;
        TuneCodec.Visibility = best != null && best.Codec != profile.Report.Tested.Codec ? Visibility.Visible : Visibility.Collapsed;
        TuneCodec.Content = "Dùng " + best?.Codec.ToUpperInvariant() + " theo gợi ý";
        TuneCodec.IsChecked = TuneCodec.Visibility == Visibility.Visible && profile.UseCodec;
        TuneDecode.Visibility = profile.Report.CanSwitchDecoder ? Visibility.Visible : Visibility.Collapsed;
        TuneDecode.Content = profile.Report.Tested.Hardware ? "Thử giải mã CPU" : "Thử giải mã GPU";
        TuneDecode.IsChecked = TuneDecode.Visibility == Visibility.Visible && profile.UseDecoder;
        TunePicker.SelectedIndex = (int)profile.Mode;
        PreviewTuning();
    }

    async Task ReadTuning(Device d, Phone info, CancellationToken token)
    {
        int stamp = ++tuningRequest;
        string? key = !smoke && d.Wireless ? await Task.Run(() => WifiStart.LinkKey(wifiKey),token) : null;
        if (stamp != tuningRequest || d != device || phone != info || closing) return;
        string? owner=d.Wireless ? key : d.Serial;
        if (smoke || !GameTuning.Store.HasDevice(d.Serial) &&
            !(owner!=null && (PlayJournal.For(d.Wireless,false).Exists(owner) || PlayJournal.For(d.Wireless,true).Exists(owner))))
        { PresentTuning(null, null); return; }
        string? package = await GameTuning.Focus(d, token);
        if (stamp != tuningRequest || token.IsCancellationRequested || d != device || phone != info ||
            session != null || measurement != null || closing) return;
        var specific = package == null ? null : GameTuning.Store.Read(d.Serial, package, info);
        PresentTuning(package, specific ?? GameTuning.Store.Read(d.Serial, null, info), specific == null);
    }

    async void ReloadAdvice(object sender, RoutedEventArgs e)
    {
        if (phone == null || device == null || updating != null || session != null || measurement != null) return;
        try { await ReadTuning(device, phone, life.Token); }
        catch (OperationCanceledException) { }
    }

    void TuneChanged(object sender, RoutedEventArgs e) => PreviewTuning();

    TuningProfile? PreviewTuning()
    {
        if (displayedTuning == null || TunePicker.SelectedIndex < 0 || phone == null) return null;
        TuneDecode.IsEnabled = TuneCodec.IsChecked != true && TunePicker.SelectedIndex == (int)TuneMode.Auto;
        var profile = displayedTuning with
        {
            Mode = (TuneMode)TunePicker.SelectedIndex,
            UseCodec = TuneCodec.IsChecked == true,
            UseDecoder = TuneDecode.IsEnabled && TuneDecode.Visibility == Visibility.Visible && TuneDecode.IsChecked == true
        };
        var candidate = profile.Apply(phone, prefs.Options);
        bool off = profile.Mode == TuneMode.Off;
        bool enabled = off || candidate.Suggestion != null;
        SaveGameTune.IsEnabled = enabled && tuningPackage != null;
        SavePhoneTune.IsEnabled = enabled;
        var plan = Plan.Pick(phone, candidate.ForTransport(device) with { MonitorHz = MonitorRate.Current(this) });
        string size = plan.Size == 0 ? "ảnh gốc" : $"tối đa {plan.Size} px";
        string description = off ? "Dùng thiết lập Hình và tiếng" :
            profile.Mode == TuneMode.Auto ? "Theo bài đo" : "Gợi ý chưa đo riêng";
        TunePreview.Text = enabled ?
            $"{description} · trần {plan.Fps} FPS · {size} · {plan.Mbps} Mbps · {plan.Codec.ToUpperInvariant()}" :
            profile.NeedsRefresh(phone) ? TuningProfile.RefreshHint :
            prefs.Options.Record || prefs.Options.Codec != profile.Report.Tested.Codec || prefs.Options.Hardware != profile.Report.Tested.Hardware ?
                "Đang ghi hình hoặc đã đổi codec, giải mã. Tắt ghi hình hoặc đo lại theo thiết lập mới." :
                "Chưa đủ dữ liệu ổn định. Có thể thử Máy yếu hoặc giữ Hình và tiếng.";
        if (profile.Mode == TuneMode.Auto && profile.UseCodec && candidate.Codec == prefs.Options.Codec)
            TunePreview.Text += " · Giữ codec gốc vì điều kiện đã thay đổi.";
        if (profile.UseDecoder)
        {
            bool changed = candidate.Hardware != prefs.Options.Hardware;
            TunePreview.Text += changed ? (candidate.Hardware ? " · GPU tự chọn" : " · CPU") :
                " · Giữ bộ giải mã cũ vì điều kiện đã thay đổi.";
        }
        return enabled ? profile : null;
    }

    internal void ExerciseTuning(string folder)
    {
        if (!smoke) return;
        var saved = prefs.Options;
        ExerciseVideoChoices(folder);
        Nav.SelectedIndex = 4;
        phone = new Phone(34, 1080, 2400, 120, 8192, 36);
        prefs.Options = new();
        var video = new Benchmark("Dữ liệu thử", "1600x720", "h264", 120, 15, 14, 114, 3, new(31, 1.2, 2), true)
        { P10Fps = 104, Decoder = "d3d11va" };
        var hevc = video with { P10Fps = 112, MeanFps = 116, Codec = "h265" };
        var report = new TuneReport(DateTimeOffset.UtcNow, phone, Plan.Pick(phone, prefs.Options),
            [new(video, 36)], [new("h265", hevc, 37), new("av1", null, 38)])
        { EndC = 38 };
        var token = Guid.NewGuid();
        var trial = video with { RunId = token, PhysicalUsb = true };
        var pair = report with
        {
            RunId = token,
            Alternatives = [],
            Levels = [new(trial, 36)],
            Decode = new(trial with { Decoder = "software", P10Fps = 112 }, 37)
        };
        PresentTuning("demo.example", new(pair, TuneMode.Auto));
        TuneDecode.IsChecked = true;
        if (TuneDecode.Visibility != Visibility.Visible || PreviewTuning()?.UseDecoder != true || !TunePreview.Text.Contains("CPU"))
            throw new InvalidOperationException("Decoder opt-in preview");
        PresentTuning("demo.example", new(report, TuneMode.Auto));
        if (!SaveGameTune.IsEnabled || !TuneDetails.Text.Contains("AV1") || TuneCodec.Visibility != Visibility.Visible)
            throw new InvalidOperationException("Missing scoped codec comparison");
        TuneCodec.IsChecked = true;
        foreach (TuneMode mode in Enum.GetValues<TuneMode>())
        {
            TunePicker.SelectedIndex = (int)mode;
            if (!SavePhoneTune.IsEnabled || !TunePreview.Text.Contains(mode == TuneMode.Off ? "H264" : "H265"))
                throw new InvalidOperationException("Preset preview " + mode);
        }
        prefs.Options = new() { Fps = 60, Size = 1280, Mbps = 15 };
        TunePicker.SelectedIndex = (int)TuneMode.Quality;
        if (!TunePreview.Text.Contains("60 FPS · tối đa 1280 px · 15 Mbps"))
            throw new InvalidOperationException("Manual settings lost");
        prefs.Options = new();
        TunePicker.SelectedIndex = (int)TuneMode.Competitive;
        UpdateLayout();
        GlassSmoke.CheckButtons(TunePanel);
        Scroll.ScrollToVerticalOffset(TunePanel.TranslatePoint(new Point(), Pages).Y - 12);
        UpdateLayout();
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(folder, "tuning.png"));
        PresentTuning(null, new(report, TuneMode.Off));
        if (SaveGameTune.IsEnabled || !SavePhoneTune.IsEnabled) throw new InvalidOperationException("Unidentified game");
        phone = null;
        prefs.Options = saved;
        PresentTuning(null, null);
    }

    void SaveAdvice(object sender, RoutedEventArgs e)
    {
        if (smoke || device == null || phone == null || updating != null || measurement != null || session != null ||
            PreviewTuning() is not { } selected) return;
        bool game = sender == SaveGameTune;
        if (game && tuningPackage == null) return;
        try
        {
            GameTuning.Store.Save(device.Serial, game ? tuningPackage : null, selected);
            Note(game ? "Đã lưu cho ứng dụng được hiển thị. Áp dụng khi mở phiên chiếu." :
                "Đã lưu mặc định cho điện thoại. Cấu hình riêng của từng ứng dụng vẫn được ưu tiên.");
            var active = tuningPackage == null ? null : GameTuning.Store.Read(device.Serial, tuningPackage, phone);
            PresentTuning(tuningPackage, active ?? selected, active == null);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        { Note("Không thể lưu gợi ý. Hãy kiểm tra thư mục dữ liệu và đo lại."); }
    }
}
