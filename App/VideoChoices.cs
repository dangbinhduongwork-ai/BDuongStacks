using System.Windows;
using System.Windows.Controls;
using BDuong;

namespace BDuongStacks;

public partial class MainWindow
{
    (Preferences Owner, bool Wifi, Options Original, VideoChoice Current)? undoVideo;

    void RefreshVideoChoices(Options playback, Plan? plan)
    {
        bool wifi = device?.Wireless == true;
        var o = prefs.Options;
        var selected = VideoChoices.Selected(o, wifi);
        if (undoVideo is { } last && (last.Owner != prefs || last.Wifi != wifi || last.Current != selected))
            undoVideo = null;
        UndoVideo.Visibility = undoVideo.HasValue ? Visibility.Visible : Visibility.Collapsed;
        void Mark(Button button, VideoChoice choice)
        {
            if (selected == choice) button.Style = (Style)FindResource("Action");
            else button.ClearValue(StyleProperty);
        }
        Mark(FastChoice, VideoChoice.Competitive);
        Mark(BalanceChoice, VideoChoice.Balanced);
        Mark(FineChoice, VideoChoice.Quality);
        VideoPresets.IsEnabled = VideoChoices.Available(o);
        var name = selected switch
        {
            VideoChoice.Competitive => "Thi đấu",
            VideoChoice.Balanced => "Cân bằng",
            VideoChoice.Quality => "Chất lượng cao",
            _ => "Tùy chỉnh"
        };
        string source = device == null ? "Mặc định USB" : wifi ? "Wi-Fi" : device.Emulator ? "Giả lập" : "USB";
        if (smoke && device != null) source += " mô phỏng";
        VideoChoiceTitle.Text = $"Chế độ chơi  ·  {source}  /  {name}";
        string buffer = PlayerMode.Pick(playback).Integrated ? $"Đệm {VideoPolicy.Buffer(playback)} ms" : "Cửa sổ gốc";
        VideoTarget.Text = plan == null ? "Kết nối điện thoại để xem mức dự kiến  ·  " + buffer :
            $"Dự kiến  ·  Trần {plan.Fps} FPS  ·  {(plan.Size == 0 ? "Ảnh gốc" : $"{plan.Size} px")}  ·  {plan.Mbps} Mbps  ·  {buffer}";
        VideoChoiceHint.Text = !VideoPresets.IsEnabled
            ? "Để chọn chế độ, dùng bộ phím BDuongStacks và tắt ghi MKV."
            : "Chọn một chế độ để dùng cửa sổ tích hợp, đưa FPS, cạnh dài và bitrate về Auto. Dùng Bắt đầu chiếu để áp dụng.";
    }

    void ChooseVideo(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover || !VideoChoices.Available(prefs.Options)) return;
        var choice = sender == FastChoice ? VideoChoice.Competitive :
            sender == FineChoice ? VideoChoice.Quality : VideoChoice.Balanced;
        bool wifi = device?.Wireless == true;
        var current = prefs.Options;
        var updated = VideoChoices.Apply(current, choice, wifi);
        if (updated == current) return;
        var original = undoVideo is { } last && last.Owner == prefs && last.Wifi == wifi ? last.Original : current;
        undoVideo = (prefs, wifi, original, choice);
        SetVideoFields(updated);
    }

    void UndoVideoClick(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover || undoVideo is not { } last || last.Owner != prefs ||
            last.Wifi != (device?.Wireless == true) || VideoChoices.Selected(prefs.Options, last.Wifi) != last.Current) return;
        undoVideo = null;
        SetVideoFields(VideoChoices.Restore(prefs.Options, last.Original, last.Wifi));
    }

    // Deliberately avoid SyncOptions and LoadMap: the user may have unsaved key edits.
    void SetVideoFields(Options o)
    {
        prefs.Options = o;
        loading = true;
        try
        {
            FpsGame.IsChecked = o.FpsGame;
            UsbFast.IsChecked = o.UsbFast;
            WifiPreset.SelectedIndex = (int)o.WifiMode;
            PresetPicker.SelectedIndex = (int)o.Preset;
            DockVideo.IsChecked = o.Integrated;
            BufferChoice.SelectedIndex = Index(Buffers, o.VideoBuffer);
            QuietPlay.IsChecked = o.Competition;
            Fps.SelectedIndex = Index(Caps, o.Fps);
            Resolution.SelectedIndex = Index(Sizes, o.Size);
            Rate.SelectedIndex = Index(Bitrates, o.Mbps);
        }
        finally { loading = false; }
        Save();
        Summary();
    }

    void ExerciseVideoChoices(string folder)
    {
        if (!smoke) return;
        var old = prefs.Options;
        var test = old with { Fps = 90, Size = -1, Mbps = 20, Record = false, Mapped = true, Uhid = false };
        SetVideoFields(test);
        foreach (var button in new[] { FastChoice, BalanceChoice, FineChoice })
        {
            button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!VideoChoiceTitle.Text.EndsWith((string)button.Content, StringComparison.Ordinal) ||
                UndoVideo.Visibility != Visibility.Visible || Fps.SelectedIndex != 0 ||
                Resolution.SelectedIndex != 0 || Rate.SelectedIndex != 0)
                throw new InvalidOperationException("Video choice mismatch");
        }
        UndoVideo.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (prefs.Options != test || UndoVideo.Visibility != Visibility.Collapsed ||
            Fps.SelectedIndex != Index(Caps, 90) || Resolution.SelectedIndex != Index(Sizes, -1))
            throw new InvalidOperationException("Video choice undo");
        var savedDevice = device;
        var savedPhone = phone;
        CameraPanel.IsExpanded = true;
        CapturePairs.Text = "40-52";
        if (!CaptureSummary.Text.Contains("50 ms")) throw new InvalidOperationException("External frame calculation");
        CaptureRate.Text = "120";
        if (!CaptureSummary.Text.Contains("100 ms")) throw new InvalidOperationException("Recompute at capture rate");
        CapturePairs.Text = "10-9";
        if (!CaptureSummary.Text.Contains("Kiểm tra")) throw new InvalidOperationException("Invalid frame order");
        CapturePairs.Clear();
        CaptureRate.Text = "240";
        CameraComparePanel.IsExpanded = true;
        CapturePairs.Text="40-52 40-52";
        if (!CaptureSummary.Text.Contains("Trùng") || CameraMatched.IsEnabled)
            throw new InvalidOperationException("Duplicate frame guard");
        CapturePairs.Text="40-52 40-53";
        if (!CaptureSummary.Text.Contains("Trùng") || CameraMatched.IsEnabled)
            throw new InvalidOperationException("One press used for two camera observations");
        static string Batch(int frames,int count) => string.Join(" ",Enumerable.Range(0,count).Select(i=>$"{i*70}-{i*70+frames}"));
        CapturePairs.Text=Batch(12,30);
        CameraPairsB.Text=Batch(15,29);
        if (CameraMatched.IsEnabled || !CameraComparison.Text.Contains("30 lần"))
            throw new InvalidOperationException("Insufficient camera coverage");
        CameraPairsB.Text=Batch(15,30);
        if (!CameraMatched.IsEnabled || CameraComparison.Text.Contains("B trừ A"))
            throw new InvalidOperationException("Require explicit camera confirmation");
        CameraMatched.IsChecked=true;
        CameraMatched.RaiseEvent(new RoutedEventArgs(CheckBox.ClickEvent));
        if (!CameraComparison.Text.Contains("B trừ A") || !CameraComparison.Text.Contains("BDuongStacks thấp hơn"))
            throw new InvalidOperationException("Camera comparison sign");
        Nav.SelectedIndex=4;
        Status.Text="Dữ liệu mô phỏng để thử giao diện";
        UpdateLayout();
        Scroll.ScrollToVerticalOffset(CameraPanel.TranslatePoint(new Point(), Pages).Y - 14);
        UpdateLayout();
        GlassSmoke.Capture((FrameworkElement)Content, System.IO.Path.Combine(folder, "camera-comparison.png"));
        CameraRateB.Text="120";
        if (CameraMatched.IsChecked==true || CameraMatched.IsEnabled || !CameraComparison.Text.Contains("khác nhau"))
            throw new InvalidOperationException("Camera comparison must expire after edit");
        ClearCamera.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (CapturePairs.Text.Length>0 || CameraPairsB.Text.Length>0 || CameraComparison.Text.Contains("B trừ A") ||
            CameraRateB.Text!="240" || CameraPairsB.CanUndo || CapturePairs.CanUndo)
            throw new InvalidOperationException("Clear camera comparison");
        CameraComparePanel.IsExpanded=false;
        CameraPanel.IsExpanded = false;
        var wasExtended = ExtendedStudy.IsChecked;
        ExtendedStudy.IsChecked = true;
        device = new Device("usb-demo","Demo","device");
        UpdateMeasureButtons();
        if (MeasureShort.Visibility != Visibility.Visible || MeasureLabel!="Đo chuyên sâu")
            throw new InvalidOperationException("Short USB measurement with extended enabled");
        Nav.SelectedIndex = 1;
        device = new Device("192.168.7.9:37000", "Demo", "device");
        UpdateMeasureButtons();
        if (MeasureShort.Visibility != Visibility.Collapsed || !MeasureLabel.Contains("Wi-Fi"))
            throw new InvalidOperationException("Wi-Fi remains measurable with USB preferences");
        ExtendedStudy.IsChecked = wasExtended;
        phone = new Phone(34, 1080, 2400, 120, 8192, 36);
        FastChoice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (WifiPreset.SelectedIndex != (int)WifiMode.Competitive || !VideoTarget.Text.Contains("14 Mbps"))
            throw new InvalidOperationException("Wi-Fi preview");
        UpdateLayout();
        GlassSmoke.Capture((FrameworkElement)Content, System.IO.Path.Combine(folder, "video-choice.png"));
        phone = phone with { CurrentHz = 60 };
        Summary();
        if (!VideoTarget.Text.Contains("60 FPS") || !VideoTarget.Text.Contains("1280 px") ||
            !VideoTarget.Text.Contains("9 Mbps"))
            throw new InvalidOperationException("60 Hz Wi-Fi preview");
        phone = phone with { CurrentHz = 120, BatteryC = 43 };
        FineChoice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (!VideoTarget.Text.Contains("60 FPS") || !VideoTarget.Text.Contains("9 Mbps") ||
            !VideoTarget.Text.Contains("8 ms"))
            throw new InvalidOperationException("Thermal Wi-Fi preview preserves buffer");
        phone = phone with { BatteryC = 36 };
        FastChoice.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        AdvancedStream.IsExpanded = true;
        Fps.SelectedIndex = Index(Caps, 90);
        if (!VideoChoiceTitle.Text.EndsWith("Tùy chỉnh") || UndoVideo.Visibility != Visibility.Collapsed)
            throw new InvalidOperationException("Manual override not reflected");
        AdvancedStream.IsExpanded = false;
        device = savedDevice;
        phone = savedPhone;
        UpdateMeasureButtons();
        SetVideoFields(old);
    }
}
