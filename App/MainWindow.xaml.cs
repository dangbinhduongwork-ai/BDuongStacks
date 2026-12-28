using System.IO;
using System.Windows.Input;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using BDuong;
using Microsoft.Win32;

namespace BDuongStacks;

public partial class MainWindow : Window
{
    static readonly int[] Buffers = [0, 4, 8, 16], Caps = [0, 30, 45, 60, 90, 120, 144, 165, 240], Sizes = [0, 960, 1280, 1600, 1920, 2560, 3840, -1],
       Bitrates = [0, 3, 5, 8, 10, 15, 18, 20, 25, 30, 35, 40, 50, 60, 80, 100, 120, 150];
    static readonly string[] Codecs = ["h264", "h265", "av1"];
    readonly Profiles store = new(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "profiles"));
    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromSeconds(4) };
    readonly bool smoke;
    readonly CancellationTokenSource life = new();
    Preferences prefs = new();
    string serial = "default";
    bool loading = true, scanning, closing;
    CancellationTokenSource? probe;
    Device? device;
    Phone? phone;
    Session? session;
    List<Device> list = [];
    readonly string[] titles = ["Kết nối", "Hình và tiếng", "GPU Super Sharp", "Bộ phím", "Theo dõi", "Hướng dẫn"];
    readonly string[] descriptions = ["Chiếu và điều khiển Android từ máy tính.", "Thiết lập video và âm thanh cho lần chiếu tiếp theo.", "Kéo điều khiển từ bảng bên phải vào màn hình.", "Kiểm tra luồng video và tình trạng thiết bị.", "Thiết lập Android và tìm hiểu các phím tắt."];
    public MainWindow(bool smoke)
    {
        this.smoke = smoke;
        InitializeComponent();
        saveTimer.Tick += (_, _) => Save();
        SetUpdateAction();
        Loaded += (_, _) => StartUpdates();
        updateFeedback.Tick += (_, _) => SetUpdateAction();
        SourceInitialized += (_, _) => Glass.Enable(this);
        StateChanged += (_, _) => UpdateCaption();
        Nav.SizeChanged += (_, _) => PositionDrop(false);
        Loaded += (_, _) => { PositionDrop(false); Summary(); };
        var screenChange = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(180) };
        screenChange.Tick += (_, _) => { screenChange.Stop(); if (IsLoaded && !closing && !loading && session == null) Summary(); };
        LocationChanged += (_, _) => { if (IsLoaded && !closing) { screenChange.Stop(); screenChange.Start(); } };
        Scroll.SizeChanged += (_, _) => MapPage.Height = Math.Max(348, Scroll.ActualHeight - 2);
        Editor.Preview = true;
        SampleRatio.ItemsSource = new[] { "16 ∶ 9", "20 ∶ 9", "Máy thật" };
        SampleRatio.SelectedIndex = 1;
        Palette.Attach(Editor);
        Palette.Saved += () => { Save(); MapTip.Text = "Đã lưu bộ phím."; };
        Palette.Cancelled += () => MapTip.Text = "Đã hoàn nguyên về lần lưu gần nhất.";
        PreviewKeyDown += MainShortcut;
        StateChanged += (_, _) => RenderLatest();
        Activated += (_, _) => RenderLatest();
        Fps.ItemsSource = Caps.Select(n => n == 0 ? "Auto · ưu tiên 120 FPS" : n + " FPS" + (n > 120 ? " · thử nghiệm" : "")).ToList();
        Resolution.ItemsSource = Sizes.Select(n => n switch { 0 => "Auto", -1 => "Gốc điện thoại", _ => n + " px" }).ToList();
        Rate.ItemsSource = Bitrates.Select(n => n == 0 ? "Auto" : n + " Mbps").ToList();
        PresetPicker.ItemsSource = new[] { "Tự thích ứng · theo thiết bị và bài đo", "Competitive · tối đa 1280 px · đệm 0 ms", "Performance · 1600 px · 16–28 Mbps", "Balanced · 1920 px · 20–35 Mbps", "Quality · 2560 px · tới 90 FPS", "Light · 960 px · tới 60 FPS", "Esports · 1280 px · 12–18 Mbps · đệm 0 ms",
            "Ultra Low Latency · 960 px · 8–12 Mbps", "FPS Performance · 1600 px · 16–24 Mbps",
            "FPS Balanced · 1600 px · tới 90 FPS", "FPS Quality · 1920 px · 20–35 Mbps" };
        BufferChoice.ItemsSource = Buffers.Select(ms => $"Đệm video · {ms} ms").ToArray();
        InputMode.ItemsSource = new[] { "Bộ phím BDuongStacks · đa chạm", "scrcpy · điều khiển gốc", "UHID · bàn phím và chuột ngoài" };
        Codec.ItemsSource = new[] { "H.264 · độ trễ thấp", "H.265 · HEVC", "AV1 · thử nghiệm" };
        TunePicker.ItemsSource = new[] { "Tắt gợi ý", "Auto · theo bài đo", "Thi đấu", "Cân bằng", "Hình ảnh đẹp", "Máy yếu" };
        Editor.Note += s => MapTip.Text = s;
        Editor.Changed += QueueSave;
        Editor.Changed += RefreshQuick;
        Nav.SelectedIndex = 0;
        LoadProfile("default");
        Empty();
        LoadMeasurements();
        ListenForDeviceChanges();
        Loaded += async (_, _) => { if (!smoke) { await RefreshList(true); if (!closing) timer.Start(); } };
        timer.Tick += async (_, _) => await RefreshList(false);
        Closing += (_, e) =>
        {
            if (saveTimer.IsEnabled) Save();
            updateFeedback.Stop();
            updateTimer.Stop();
            backgroundUpdate?.Cancel();
            closing = true;
            timer.Stop();
            life.Cancel(); probe?.Cancel();
            if (session != null) { e.Cancel = true; session.Stop(); }
            if (measurement != null) { e.Cancel = true; measurement.Cancel(); }
        };
    }
    void Min(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Max(object sender, RoutedEventArgs e) => WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void ExitApp(object sender, RoutedEventArgs e) => Close();
    void MainShortcut(object sender, KeyEventArgs e)
    {
        if (e.IsRepeat || session != null || measurement != null || Keyboard.Modifiers != (ModifierKeys.Control | ModifierKeys.Shift)) return;
        if (e.Key == Key.A) { Nav.SelectedIndex = 3; Editor.Focus(); e.Handled = true; }
        if (e.Key == Key.Q) { Maps.SelectedIndex = (Maps.SelectedIndex + 1) % Math.Max(1, Maps.Items.Count); e.Handled = true; }
    }
    void Manage(object sender, RoutedEventArgs e)
    {
        ManageButton.ContextMenu.PlacementTarget = ManageButton;
        ManageButton.ContextMenu.Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom;
        ManageButton.ContextMenu.IsOpen = true;
    }
    void CloneMap(object sender, RoutedEventArgs e) => Insert(Layout.Read(prefs.Active.Export()), prefs.Selected + " · bản sao");
    void PageChanged(object sender, SelectionChangedEventArgs e)
    {
        if (Nav.SelectedIndex < 0) return;
        int index = Nav.SelectedIndex;
        if (index != 0) { wifiOperation?.Cancel(); WifiCode.Clear(); }
        if (index == 4) RenderLatest();
        if (index == 2) { ShowAdapters(true); RefreshGrade(); }
        else if (LiveSplit != null) EndSplit();
        PositionDrop(true);
        TitleText.Text = index == 3 ? "Trình chỉnh sửa điều khiển" : titles[index];
        Subtitle.Text = index == 2 ? "Xử lý trên PC · không thêm bộ đệm video." : descriptions[index > 2 ? index - 1 : index];
        for (int i = 0; i < Pages.Children.Count; i++) Pages.Children[i].Visibility = i == index ? Visibility.Visible : Visibility.Collapsed;
        Scroll.ScrollToTop();
        if (!smoke && IsLoaded && Glass.Motion)
        {
            var offset = new TranslateTransform();
            Pages.RenderTransform = offset;
            var ease = new System.Windows.Media.Animation.CubicEase { EasingMode = System.Windows.Media.Animation.EasingMode.EaseOut };
            offset.BeginAnimation(TranslateTransform.YProperty, new System.Windows.Media.Animation.DoubleAnimation(5, 0, Glass.Fade) { EasingFunction = ease });
        }
    }
    void Note(string s)
    {
        Status.Text = s; Status.ToolTip = s;
        Log.AppendText($"{DateTime.Now:HH:mm:ss}  {s}\n");
        if (Log.Text.Length > 12000) Log.Text = Log.Text[^8000..];
        Log.ScrollToEnd();
    }
    readonly DispatcherTimer saveTimer = new() { Interval = TimeSpan.FromMilliseconds(260) };
    void QueueSave()
    {
        if (loading || smoke) return;
        saveTimer.Stop(); saveTimer.Start();
    }
    void Save()
    {
        saveTimer.Stop();
        if (loading || smoke) return;
        try { store.Save(serial, prefs); }
        catch (Exception e) { Note("Không thể lưu cấu hình. " + e.Message); }
    }
    static int Index<T>(T[] all, T value) => Math.Max(0, Array.IndexOf(all, value));
    void LoadProfile(string id, string? fallback = null)
    {
        ForgetProposal(true);
        StudioResult.Text = "";
        if (saveTimer.IsEnabled) Save();
        loading = true;
        serial = id;
        try
        {
            prefs = smoke ? new() : store.Load(id);
            if (id != "default" && !smoke && !store.Exists(id))
                prefs = store.Load(fallback != null && store.Exists(fallback) ? fallback : "default");
        }
        catch (Exception e) { Note(e.Message); prefs = new(); }
        SyncOptions();
        if (!smoke && store.Warning is string warning) { MapTip.Text = warning; Note(warning); }
        Summary();
    }
    void SyncOptions()
    {
        var o = prefs.Options;
        StartMinimal.IsChecked = o.MinimalHud;
        GlassLevel.Value = Math.Clamp(o.Glass, 0, 65); ApplyGlass();
        FpsGame.IsChecked = o.FpsGame;
        UsbFast.IsChecked = o.UsbFast;
        WifiPreset.SelectedIndex=Enum.IsDefined(o.WifiMode) ? (int)o.WifiMode : 0;
        WifiAimAuto.IsChecked=o.WifiAimAuto;
        PresetPicker.SelectedIndex = Enum.IsDefined(o.Preset) ? (int)o.Preset : 0;
        DockVideo.IsChecked = o.Integrated;
        SuperSharp.IsChecked = o.SuperSharp;
        if (Nav.SelectedIndex == 2) ShowAdapters(true);
        ProtectSharp.IsChecked = o.ProtectSharp;
        UseLite.IsChecked=o.SharpLite;
        Denoise.IsChecked=o.CleanEdges;
        AllowScale.IsChecked = o.SharpUpscale;
        SharpStrength.Value = o.SharpLevel;
        LoadGrade(o.ColorGrade);
        SharpValue.Text = $"Độ nét {o.SharpLevel}%";
        BufferChoice.SelectedIndex = Index(Buffers, o.VideoBuffer);
        RememberPlays.IsChecked = o.UseHistory;
        RememberWifiPlays.IsChecked = o.WifiPlayHistory;
        SmartFps.IsChecked = o.SmartFps;
        CapDisplay.IsChecked = o.LimitDisplay;
        QuietPlay.IsChecked = o.Competition;
        Fps.SelectedIndex = Index(Caps, o.Fps); Resolution.SelectedIndex = Index(Sizes, o.Size);
        Rate.SelectedIndex = Index(Bitrates, o.Mbps); Codec.SelectedIndex = Index(Codecs, o.Codec);
        Gpu.IsChecked = o.Hardware; Audio.IsChecked = o.Audio; InputMode.SelectedIndex = o.Uhid ? 2 : o.Mapped ? 0 : 1;
        Stretch.IsChecked = o.Stretch; Record.IsChecked = o.Record; ScreenOff.IsChecked = o.ScreenOff;
        LoadMap(); loading = false;
    }
    void ChangeRatio(object sender, SelectionChangedEventArgs e) => UpdateRatio();
    void UpdateRatio()
    {
        if (SampleRatio.SelectedIndex < 0) return;
        bool real = SampleRatio.SelectedIndex == 2;
        double ratio = SampleRatio.SelectedIndex == 0 ? 16d / 9 : 20d / 9;
        string title = SampleRatio.SelectedItem.ToString()!;
        if (real)
        {
            if (phone is { Width: > 0, Height: > 0 })
            {
                int w = Math.Max(phone.Width, phone.Height), h = Math.Min(phone.Width, phone.Height);
                ratio = (double)w / h; title = $"{w} × {h}  •  Ngang";
            }
            else title = "Chưa có máy  •  Tạm dùng 20 ∶ 9";
        }
        SampleScreen.Height = 900 / ratio;
        ScreenTitle.Text = "Màn hình mẫu    /    " + title;
    }
    void LoadMap()
    {
        var old = loading;
        loading = true;
        Maps.ItemsSource = prefs.Maps.Keys.ToList();
        Maps.SelectedItem = prefs.Selected;
        Editor.Load(prefs.Active, true);
        TestButton.Content = "Thử phím";
        RefreshQuick();
        loading = old;
    }
    void ApplyGlass()
    {
        var amount = (int)GlassLevel.Value;
        GlassValue.Text = amount + "%";
        Shell.Background = new SolidColorBrush(Color.FromArgb((byte)Math.Round(255 * (100 - amount) / 100d), 11, 20, 40));
    }
    void ChangeSharp(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loading || !IsLoaded) return;
        int amount = (int)SharpStrength.Value;
        SharpValue.Text = $"Độ nét {amount}%";
        prefs.Options = prefs.Options with { SharpStrength = amount };
        RefreshGrade(true);
        QueueSave();
    }
    void ChangeGlass(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (loading) return;
        ApplyGlass();
        prefs.Options = prefs.Options with { Glass = (int)GlassLevel.Value };
        QueueSave();
    }
    void Edited(object sender, RoutedEventArgs e)
    {
        if (loading) return;
        prefs.Options = prefs.Options with
        {
            FpsGame = FpsGame.IsChecked == true,
            UsbFast = UsbFast.IsChecked == true,
            WifiMode=(WifiMode)Math.Clamp(WifiPreset.SelectedIndex,0,(int)WifiMode.Light),
            WifiAimAuto=WifiAimAuto.IsChecked==true,
            Preset = (VideoPreset)Math.Max(PresetPicker.SelectedIndex, 0),
            Integrated = DockVideo.IsChecked == true,
            SuperSharp = SuperSharp.IsChecked == true,
            ProtectSharp = ProtectSharp.IsChecked == true,
            SharpLite=UseLite.IsChecked==true,
            CleanEdges=Denoise.IsChecked==true,
            SharpUpscale = AllowScale.IsChecked == true,
            VideoBuffer = VideoPolicy.LowDelay(prefs.Options.Preset) || prefs.Options.FastCable(device) || prefs.Options.UseWifiMode(device)
                ? prefs.Options.VideoBuffer : Buffers[Math.Max(0, BufferChoice.SelectedIndex)],
            UseHistory = RememberPlays.IsChecked == true,
            WifiPlayHistory = RememberWifiPlays.IsChecked == true,
            SmartFps = SmartFps.IsChecked == true,
            LimitDisplay = CapDisplay.IsChecked == true,
            Competition = QuietPlay.IsChecked == true, MinimalHud = StartMinimal.IsChecked == true,
            Fps = Caps[Fps.SelectedIndex],
            Size = Sizes[Resolution.SelectedIndex],
            Mbps = Bitrates[Rate.SelectedIndex],
            Codec = Codecs[Codec.SelectedIndex],
            Audio = Audio.IsChecked == true,
            Hardware = Gpu.IsChecked == true,
            ScreenOff = ScreenOff.IsChecked == true,
            Record = Record.IsChecked == true,
            Stretch = Stretch.IsChecked == true,
            Mapped = InputMode.SelectedIndex == 0,
            Uhid = InputMode.SelectedIndex == 2
        };
        if (sender == SuperSharp || sender == ProtectSharp || sender == AllowScale || sender==UseLite || sender==Denoise)
            session?.AdjustGrade(prefs.Options, sender == SuperSharp, keepLook: true);
        Save(); Summary();
    }
    void Summary()
    {
        UndoShooter.Visibility = prefs.BeforeShooter == null ? Visibility.Collapsed : Visibility.Visible;
        var o = prefs.Options.ForSharpPlayback() with { MonitorHz = MonitorRate.Current(this) };
        DockVideo.IsEnabled = Gpu.IsEnabled = !PlayerMode.Pick(o).Sharp;
        var playback = o.ForPlay(device);
        bool competitive = VideoPolicy.LowDelay(playback.Preset);
        SmartFps.IsEnabled = o.UseHistory && o.FpsGame && !o.Record;
        BufferChoice.IsEnabled = PlayerMode.Pick(playback).Integrated && !competitive && !playback.UsesWifiProfile;
        bool savedLoading = loading;
        loading = true;
        BufferChoice.SelectedIndex = Index(Buffers, VideoPolicy.Buffer(playback));
        loading = savedLoading;
        SharpSettings.IsEnabled = o.SuperSharp;
        AllowScale.IsEnabled=!o.SharpLite;
        RefreshGrade();
        SharpTip.Text = !o.SuperSharp ? "Làm nét trên PC · giữ tắt để giảm tải GPU." :
            PlayerMode.Pick(o).Sharp ? "Nút tia sáng khi chiếu cho phép chuyển nhanh về hình gốc." :
            "Cần cửa sổ tích hợp, giải mã GPU, bộ phím BDuongStacks và tắt ghi MKV.";
        PlayerTip.Text = playback.UsesWifiProfile ? $"Wi-Fi dùng đệm {playback.VideoBuffer} ms. Chọn Mặc định để về cài đặt chung." :
            o.FastCable(device) ? "USB nhanh dùng cửa sổ tích hợp và đệm 0 ms. Tắt để dùng lại mức đệm đã lưu." :
            !o.UseOverlay || o.Record ? "Dùng cửa sổ gốc. Để thử tích hợp, chọn bộ phím BDuongStacks và tắt ghi MKV." :
            !o.Integrated ? "Chiếu bằng cửa sổ scrcpy. Bật để thử khung hình Direct3D 11 trong BDuongStacks." :
            competitive ? "Cấu hình này giữ đệm 0 ms để ưu tiên phản hồi. Mức đệm trước đó được giữ cho các cấu hình khác." :
            o.VideoBuffer > 0 ? "Đệm giúp điều hòa nhịp hình nhưng có thể tăng độ trễ. Chọn 0 ms cho game FPS." :
            "F11 để chiếu toàn màn hình. Tự trở về cửa sổ gốc nếu không mở được chế độ tích hợp.";
        CapDisplay.Content = o.MonitorHz > 0 ? $"Giới hạn Auto theo màn hình PC · {o.MonitorHz} Hz" : "Giới hạn Auto theo màn hình PC";
        var p = phone == null ? null : Plan.Pick(phone, playback);
        RefreshVideoChoices(playback, p);
        OptimizeGame.Content = device is { } cable && p!=null && UsbPlayback.Eligible(cable,o,p)
            ? "Tối ưu USB + GPU" : device?.Wireless==true && p!=null && WifiExperiment.Eligible(playback,p)
                ? "Tối ưu Wi-Fi + GPU" : "Tối ưu trải nghiệm";
        P0.Text = p == null ? (o.Fps == 0 ? "Auto · 120" : o.Fps.ToString()) : p.Fps + (o.Fps == 0 ? " · Auto" : "");
        P1.Text = p == null ? (o.Size == 0 ? "Auto" : o.Size < 0 ? "Gốc" : o.Size + " px") : p.Size == 0 ? "Gốc" : p.Size + " px";
        P2.Text = p == null && o.Mbps == 0 ? "Auto" : (p?.Mbps ?? o.Mbps) + " Mbps";
        P3.Text = Codec.SelectedIndex switch { 1 => "H.265", 2 => "AV1", _ => "H.264" };
        string mode = o.Preset != VideoPreset.Auto ? "Cấu hình áp dụng cho các trường Auto. " : o.FpsGame && o.Size == 0 ? "Từ 90 FPS, Auto ưu tiên cạnh dài 1600 px. " : "";
        if (o.FpsGame && o.UseOverlay) mode += "F1 ẩn nhãn phím khi khóa chuột. ";
        string detail = o.Fps != 0 ? $"Đã chọn trần {o.Fps} FPS. Mức cố định không tự giảm khi pin nóng." :
            o.Learned > 0 ? $"Auto đã lưu trần {o.Learned} FPS. Đánh giá lại để thử mức cao hơn." :
            o.FpsGame && o.Size == 0 ? "Khi quá tải, Auto thử giảm kích thước ảnh trước khi hạ FPS." :
            "Auto ưu tiên 120 FPS. Khi quá tải kéo dài, video có thể mở lại ở mức thấp hơn.";
        if (o.SmartFps)
            mode = !SmartFps.IsEnabled ? "Auto FPS tạm dừng. Bật lịch sử và ưu tiên FPS, tắt ghi hình. " :
                o.Fps != 0 || o.Mbps != 0 || o.Size != 0 ? "Auto FPS giữ các giá trị đặt tay. " :
                "Auto FPS dùng bài đo USB chuyên sâu và lịch sử của game. ";
        Learned.Text = device?.Wireless==true && o.WifiMode!=WifiMode.Standard
            ? (playback.UsesWifiProfile ? $"Wi-Fi · tích hợp, đệm {playback.VideoBuffer} ms. " :
               "Wi-Fi cần Auto, cạnh dài và bitrate tự động, trần Auto hoặc 120, ưu tiên FPS, bộ phím và tắt ghi hình. ")+detail
            : (o.UsbFast ? o.FastCable(device) ? "USB · ưu tiên GPU, đệm 0 ms. " :
            "USB nhanh đang chờ kết nối cáp và cấu hình Auto phù hợp. " : "") + mode + detail;
        if (phone!=null) Learned.Text += " " + phone.Display.Label + ".";
        PreviewTuning();
    }
    void RestoreShooter(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover || !ShooterProfile.Restore(prefs)) return;
        loading = true;
        try { SyncOptions(); }
        finally { loading = false; }
        Save(); Summary();
        ShooterHint.Text = $"Đã khôi phục {prefs.Selected} và tùy chọn trước khi tối ưu. Bản FPS vẫn nằm trong Bộ phím.";
    }
    void OptimizeForShooter(object sender, RoutedEventArgs e)
    {
        if (loading || !CanDiscover) return;
        try
        {
            var original = prefs.Active;
            double aspect = phone is { Width: > 0, Height: > 0 } p
                ? (double)Math.Max(p.Width, p.Height) / Math.Min(p.Width, p.Height) : 16d / 9;
            CompetitiveDialog? dialog = null;
            if (sender == CompetitiveSetup)
            {
                var owner = prefs;
                dialog = new CompetitiveDialog(original, aspect) { Owner = this };
                if (dialog.ShowDialog() != true) return;
                if (!CanDiscover || prefs != owner || prefs.Active != original)
                { ShooterHint.Text = "Thiết bị hoặc bộ phím đã đổi. Mở lại FPS Competitive."; return; }
            }
            string selected = ShooterProfile.Apply(prefs, dialog?.Draft, dialog?.VideoCap ?? 0, aspect);
            loading = true;
            try
            {
                QuietPlay.IsChecked = StartMinimal.IsChecked = true;
                FpsGame.IsChecked = true;
                RememberPlays.IsChecked = prefs.Options.UseHistory;
                SmartFps.IsChecked = prefs.Options.SmartFps;
                PresetPicker.SelectedIndex = (int)VideoPreset.Auto;
                Fps.SelectedIndex = Index(Caps, prefs.Options.Fps);
                Resolution.SelectedIndex = Index(Sizes, 0);
                Rate.SelectedIndex = Index(Bitrates, 0);
                BufferChoice.SelectedIndex = InputMode.SelectedIndex = 0;
                LoadMap();
            }
            finally { loading = false; }
            Save(); Summary();
            string roles = prefs.Active.FireButton == "Mouse2" ? "Phải bắn, trái ngắm" : "Trái bắn, phải ngắm";
            ShooterHint.Text = $"{selected} · {roles}. Kéo hai điểm vào đúng vị trí trong game. F3 hoặc Ctrl + Shift + H hiện công cụ. Ctrl + Shift + G tập, Ctrl + Shift + P xem điểm chạm. Liên kết game giữ nguyên.";
            if (original.Nodes.Any(b => b is { Key: "Mouse2", Disabled: false } && prefs.Active.Nodes.Contains(b with { Disabled = true })))
                ShooterHint.Text += " Điểm chuột phải cũ của CFG được giữ ở trạng thái tắt trên bản FPS.";
        }
        catch (InvalidDataException ex) { ShooterHint.Text = ex.Message; }
    }
    void Forget(object sender, RoutedEventArgs e)
    {
        prefs.Options = prefs.Options with { Learned = 0, WifiHistory = null }; Save(); Summary();
        if (device != null) _ = Choose(device);
    }

    async void Capture(object sender, RoutedEventArgs e)
    {
        if (device is not { Online: true } d) return;
        var dialog = new SaveFileDialog { FileName = "BDuongStacks-" + DateTime.Now.ToString("yyyyMMdd-HHmmss"), Filter = "PNG|*.png" };
        if (dialog.ShowDialog(this) != true) return;
        Shot.IsEnabled = false;
        try
        {
            await Android.Screenshot(d.Serial, dialog.FileName, life.Token);
            Note("Đã lưu ảnh chụp màn hình.");
        }
        catch (Exception ex) { Note("Không chụp được ảnh. " + ex.Message); }
        finally { Shot.IsEnabled = session != null; }
    }
    void Settings(object sender, RoutedEventArgs e) => Nav.SelectedIndex = 1;
    void Guide(object sender, RoutedEventArgs e) => Nav.SelectedIndex = 5;

    readonly Queue<(DateTime Time, Live Value)> samples = new();
    readonly Queue<int> recentFrames = new(60);
    void ChartSizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();
    void DrawChart()
    {
        if (Chart == null || ChartInfo == null) return;
        var recent = recentFrames.ToArray();
        double top = Math.Max(120, recent.DefaultIfEmpty().Max());
        var points = new PointCollection();
        for (int i = 0; i < recent.Length; i++)
            points.Add(new(i * Chart.ActualWidth / 59, 59 - recent[i] * 43 / top));
        Chart.Points = points;
        ChartInfo.Text = recent.Length == 0 ? "Chưa có dữ liệu" :
            $"TB {recent.Average():0.#} FPS    ·    thấp nhất {recent.Min()}    ·    cao nhất {recent.Max()}";
    }
    internal static string TimingCsv(Live v)
    {
        static string Fields(Latency? t) => t == null ? ",," :
            FormattableString.Invariant($"{t.Count},{t.Median:F4},{t.P95:F4}");
        return string.Join(",", Fields(v.KeyTime), Fields(v.MouseTime), Fields(v.QueueTime), Fields(v.ResponseTime));
    }

    static LatencyAdvice AdviceFor(Live v) => v.WritePressure && !v.Probing && v.Temp < 43
        ? new("wifi_write", "Lệnh chạm chậm cùng lúc bỏ khung. Nghỉ tay để đo Wi-Fi hoặc so sánh cùng cảnh qua USB.")
        : LatencyAdvice.Evaluate(v.Input, v.QueueTime, v.ResponseTime,
        v.ResponseGaps, v.Usb, v.UsbAge, v.Health, v.Temp, v.Probing, v.WifiPressure);
    static string DiagnosticCsv(Live v)
    {
        string gaps = v.ResponseGaps is { } g ? FormattableString.Invariant($"{g.Count},{g.Median:F4},{g.P95:F4}") : ",,";
        string wifi = v.Wifi is { ValidProbe: true } r
            ? FormattableString.Invariant($"{r.Count},{r.Median:F4},{r.P95:F4},{v.WifiAge:F2},{r.P95 - r.Median:F4}") : ",,,,";
        return $"{gaps},{AdviceFor(v).Code},{v.Transport},{wifi}";
    }

    static string TimingText(Live v)
    {
        List<string> lines = [];
        if (v.KeyTime != null) lines.Add("Xử lý phím · " + v.KeyTime);
        if (v.MouseTime != null) lines.Add("Lia chuột → xếp hàng · " + v.MouseTime);
        if (v.QueueTime != null) lines.Add("Chờ ghi kết nối · " + v.QueueTime);
        if (v.Input is { } health)
        {
            if (health.Ui != null) lines.Add((health.Setup?.Worker == true ? "Trễ hẹn giờ · " : "Chờ giao diện · ") + health.Ui);
            if (health.Write != null) lines.Add("Ghi socket · " + health.Write);
            if (health.RawToWrite != null) lines.Add("Raw Input → ghi xong trên PC · " + health.RawToWrite);
            if (health.Frames > 0) lines.Add(health.Summary());
            if (health.Session is { } totals && totals.Samples.Any(s => s != null))
            {
                lines.Add("Toàn phiên · đến khi ghi xong trên PC · phân vị xấp xỉ");
                lines.AddRange(totals.Details());
            }
        }
        if (v.ResponseTime is { } response)
        {
            lines.Add("Tạo chạm → đổi màu ≈ " + response);
            if (v.ResponseGaps != null) lines.Add("Khoảng lấy mẫu trước khi đổi màu · " + v.ResponseGaps);
            if (response.Count < 30) lines.Add($"Cần thêm {30 - response.Count} lần bấm cùng điều kiện để có 30 mẫu phản hồi.");
        }
        return lines.Count == 0 ? "Khi điều khiển bằng bộ phím, thời gian xử lý trên PC sẽ hiện ở đây." : string.Join("\n", lines);
    }

    async void SaveReport(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "CSV|*.csv", FileName = "BDuongStacks-FPS-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") };
        if (dialog.ShowDialog(this) != true) return;
        var snapshot = samples.ToArray();
        try
        {
            await File.WriteAllLinesAsync(dialog.FileName, snapshot.Select(item =>
            {
                var v = item.Value;
                string temp = v.Temp <= 0 ? "" : v.Temp.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
                return $"{item.Time:O},{v.Stats!.Rendered},{v.Stats.Skipped},{v.Plan.Fps},{v.Size.Replace(" × ", "x")},{v.Plan.Mbps},{v.Plan.Codec},{temp},{TimingCsv(v)},{ResourceCsv(v)},{VideoCsv(v)},{v.Input?.Csv(v.KeyTime, v.MouseTime, v.QueueTime, v.ResponseTime) ?? InputHealth.EmptyCsv},{(v.Probing ? 1 : 0)},{v.Trend?.Seconds},{v.Trend?.Dips},{v.Health?.Csv() ?? ",,,,,"},{DiagnosticCsv(v)}";
            }).Prepend("utc,rendered_fps,skipped_frames,fps_cap,texture,requested_mbps,codec,battery_c," +
            "dispatch_n,dispatch_median_ms,dispatch_p95_ms,mouse_n,mouse_median_ms,mouse_p95_ms," +
            "queue_n,queue_median_ms,queue_p95_ms,response_n,response_median_ms,response_p95_ms," +
            "app_scrcpy_cpu_pct,app_scrcpy_peak_gpu_engine_pct,usb_n,usb_median_ms,usb_p95_ms,usb_age_seconds,player,video_buffer_ms,renderer,window_ready_ms," + InputHealth.Header + ",window_probe,continuous_seconds,high_skip_samples,short_n,short_p10_fps,short_min_fps,short_longest_loss_streak,short_loss_pct,short_busy_dips,response_gap_n,response_gap_p50_ms,response_gap_p95_ms,advice,transport,wifi_n,wifi_median_ms,wifi_p95_ms,wifi_age_seconds,wifi_p95_minus_median_ms"));
            Note($"Đã lưu {snapshot.Length} mẫu hiệu năng.");
        }
        catch (Exception ex) { Note(ex.Message); }
    }
    void LiveData(Live l)
    {
        ObservePlayCheck(l);
        if (l.Stats != null)
        {
            if (samples.Count >= 21600) samples.Dequeue();
            samples.Enqueue((DateTime.UtcNow, l));
            if (recentFrames.Count == 60) recentFrames.Dequeue();
            recentFrames.Enqueue(l.Stats.Rendered);
            SaveCsv.IsEnabled = true;
        }
        if (l.Stats == null) performance.Clear();
        else
        {
            if (performance.Count >= 60) performance.Dequeue();
            performance.Enqueue(l);
        }
        pendingLive = l;
        if (Nav.SelectedIndex == 2) StudioAdvice();
        if (l.Size.Length > 0 && State.Text != "Đang chiếu") State.Text = "Đang chiếu";
        RenderLatest();
    }
    Live? pendingLive;
    void RenderLatest()
    {
        if (pendingLive is not { } l || Nav.SelectedIndex != 4 || WindowState == WindowState.Minimized) return;
        pendingLive = null;
        DrawChart();
        ShowPerformance(l);
        LagAdvice.Text = AdviceFor(l).Message;
        LagContext.Text = $"Chuột {l.Input?.RawToWrite?.Count ?? 0} mẫu · đổi màu {l.ResponseTime?.Count ?? 0} mẫu · " +
            (l.ResponseTime is { Count: >= 30 } r ? $"p95 ≈ {r.P95:0.#} ms từ lúc tạo chạm. " : "") +
            "Để đo từ nút vật lý cần camera tốc độ cao.";
        InputSummary.Text = TimingText(l);
        AndroidRate.Text = l.Display.Label + $" · trần video {l.Plan.Fps} FPS · FPS hiển thị đo trên PC";
        M0.Text = l.Stats?.Rendered.ToString() ?? "—"; M1.Text = l.Stats?.Skipped.ToString() ?? "—";
        M2.Text = l.Temp > 0 ? $"{l.Temp:0.#} °C" : "—"; M3.Text = l.Size.Length > 0 ? l.Size : "—";
        M4.Text = l.Decoder.Length > 0 ? l.Decoder : "—"; M5.Text = l.Plan.Fps.ToString();

    }
    void Running(bool on)
    {
        PlayCheckButton.IsEnabled=on;
        CheckShortcut.Visibility=on ? Visibility.Visible : Visibility.Collapsed;
        OptimizePlay.Visibility=on ? Visibility.Collapsed : Visibility.Visible;
        if (playCheck!=null || on) EndPlayCheck(on ? "Giữ cùng cảnh chuyển động trong 3 phút để kiểm tra." : "Phiên đã dừng trước khi đủ mẫu.");
        if (on) backgroundUpdate?.Cancel();
        TunePanel.IsEnabled = !on;
        MeasureButton.IsEnabled = !on && phone != null;
        UpdateButton.IsEnabled = !on;
        Shot.IsEnabled = on;
        PulseButton.IsEnabled = on;
        if (on) PulseDetail.Text = "Windows lấy khung cửa sổ chiếu. Chỉ đọc mốc thời gian, không lưu ảnh. Phép đo có thể tăng tải GPU.";
        Start.Content = on ? "Dừng chiếu" : "Bắt đầu chiếu";
        Start.IsEnabled = true;
        Start.Background = Glass.Brush(on ? "Coral" : "MintGlass");
        Glass.SetIcon(Start, Geometry.Parse(on ? "M2 2H14V14H2Z" : "M4 2Q4 1 5 1.5L15 8Q15.8 8.6 15 9L5 15.5Q4 16 4 15Z"));
        ConnectPage.IsEnabled = MapPage.IsEnabled = VideoPage.IsEnabled = !on;
        State.Text = on ? "Đang mở…" : "Sẵn sàng";
    }
    void CheckShortcutClick(object sender, RoutedEventArgs e)
    {
        if(session==null) return;
        Nav.SelectedIndex=4;
        Scroll.ScrollToTop();
        TogglePlayCheck(sender,e);
    }
    void RefreshQuick()
    {
        QuickCard.Visibility = phone == null ? Visibility.Collapsed : Visibility.Visible;
        QuickTitle.Text = prefs.Selected + (prefs.Active.FireButton == "Mouse2" ? " · Phải bắn, trái ngắm" : " · Trái bắn, phải ngắm");
        QuickHint.Text = "Chỉ phiên này · tới 120 FPS · F1 khóa chuột · Ctrl + Shift + A sửa phím. Bấm Lưu để giữ thay đổi.";
    }

    async void Toggle(object sender, RoutedEventArgs e)
    {
        if (session != null) { Start.IsEnabled = false; session.Stop(); return; }
        if (phone == null || device == null || !CanDiscover) return;
        QuickPlay? quick = null;
        if (sender == PlayFps)
        {
            try
            {
                if (phone.Width <= 0 || phone.Height <= 0)
                    throw new InvalidDataException("Chưa đọc được kích thước Android. Bấm Tìm thiết bị để thử lại.");
                double aspect = (double)Math.Max(phone.Width, phone.Height) / Math.Min(phone.Width, phone.Height);
                quick = new QuickPlay(prefs, aspect);
            }
            catch (InvalidDataException ex)
            {
                QuickHint.Text = ex.Message;
                Note(ex.Message);
                return;
            }
        }
        Save();
        pendingLive = null; performance.Clear(); samples.Clear(); recentFrames.Clear(); SaveCsv.IsEnabled = false; DrawChart();
        Running(true);
        Nav.SelectedIndex = 4;
        var settings = quick?.Session ?? prefs;
        Note("Đang mở phiên chiếu · " + settings.Selected);
        if (quick != null) Note("Chơi FPS · chỉ dùng cấu hình tạm. Ctrl + Shift + A để chỉnh và lưu bộ phím.");
        void Persist() { quick?.Persist(); QueueSave(); }
        session = new(device, phone, settings, Persist, Note, LiveData, () => LiveUsb.IsChecked == true,
            () => LiveWifi.IsChecked == true, WifiWarmup.IsChecked == true, wifiKey);
        try { await session.Run(); Note("Đã kết thúc phiên chiếu."); }
        catch (OperationCanceledException) { Note("Đã dừng kết nối."); }
        catch (Exception ex) { Note(ex.Message); }
        finally
        {
            if (saveTimer.IsEnabled) Save();
            session = null;
            Running(false);
            LoadMap(); Summary();
            if (!closing && device != null && phone != null)
            {
                try { await ReadTuning(device, phone, life.Token); }
                catch (OperationCanceledException) { }
            }
            if (closing) Close(); else await RefreshList(false);
        }
    }
    void SelectMap(object sender, SelectionChangedEventArgs e)
    {
        if (!loading && Maps.SelectedItem is string name) { prefs.Selected = name; LoadMap(); Save(); }
    }
    void Insert(Layout layout, string name)
    {
        name = name.Trim();
        if (name.Length == 0) name = "Bộ phím";
        string key = name;
        for (int i = 2; prefs.Maps.ContainsKey(key); i++) key = name + " " + i;
        prefs.Maps[key] = layout; prefs.Selected = key;
        LoadMap(); Save();
    }
    void RenameMap(object sender, RoutedEventArgs e)
    {
        var input = new TextBox { Text = prefs.Selected, MaxLength = 45, Padding = new Thickness(10), FontSize = 15 };
        var dialog = new GlassDialog("Đổi tên bộ phím", "Tên hiển thị trong danh sách bộ phím", "Lưu tên", input) { Owner = this };
        if (dialog.ShowDialog() != true) return;
        string name = input.Text.Trim();
        if (name == prefs.Selected) return;
        if (name.Length == 0 || name.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || prefs.Maps.ContainsKey(name))
        { MapTip.Text = "Tên không hợp lệ hoặc đã tồn tại."; return; }
        var original = prefs.Active;
        prefs.UpdateLinks(prefs.Selected, name);
        prefs.Maps.Remove(prefs.Selected);
        Insert(original, name);
    }
    void AddMap(object sender, RoutedEventArgs e) => Insert(new(), "Bộ phím");
    void RemoveMap(object sender, RoutedEventArgs e)
    {
        if (prefs.Maps.Count < 2) { MapTip.Text = "Cần giữ lại ít nhất một bộ phím."; return; }
        if (!GlassDialog.Confirm(this, "Xóa bộ phím", $"Xóa bộ “{prefs.Selected}” và các liên kết ứng dụng của bộ này?", "Xóa bộ", true)) return;
        prefs.UpdateLinks(prefs.Selected, null);
        prefs.Maps.Remove(prefs.Selected); prefs.Selected = prefs.Maps.Keys.First(); LoadMap(); Save();
    }
    void RestoreMaps(object sender, RoutedEventArgs e)
    {
        if (session != null || smoke || measurement != null) return;
        try
        {
            var previous = store.Previous(serial);
            if (previous == null) { MapTip.Text = "Chưa có bản sao hợp lệ cho thiết bị này."; return; }
            string owner = serial;
            if (!GlassDialog.Confirm(this, "Khôi phục bộ phím", $"Khôi phục {previous.Maps.Count} bộ phím cùng liên kết ứng dụng từ bản trước? Cấu hình video giữ nguyên.", "Khôi phục", true)
                || owner != serial || measurement != null || session != null) return;
            previous.Options = prefs.Options;
            store.Save(serial, previous);
            saveTimer.Stop();
            prefs = previous;
            LoadMap();
            MapTip.Text = "Đã khôi phục bộ phím và liên kết ứng dụng.";
        }
        catch (Exception ex) { Note("Không thể khôi phục. " + ex.Message); }
    }
    void ReviewMap(object sender, RoutedEventArgs e)
    {
        var draft = Layout.Read(prefs.Active.Export());
        if (draft.Items.Count == 0) { MapTip.Text = "Bộ phím này chưa có dữ liệu CFG."; return; }
        if (new ImportReview(draft) { Owner = this }.ShowDialog() == true) Insert(draft, prefs.Selected + " · chỉnh sửa");
    }
    void Import(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Filter = "BDuongStacks, QtScrcpy, BlueStacks|*.json;*.cfg" };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            if (new FileInfo(dialog.FileName).Length > SchemeFile.MaxBytes) throw new InvalidDataException("Tệp vượt 8 MB.");
            var source = new SchemeFile(File.ReadAllText(dialog.FileName), Path.GetFileNameWithoutExtension(dialog.FileName));
            var selected = PickSchemes(this, source);
            if (selected.Count == 0) return;
            var chosen = new List<(string, Layout, bool)>();
            int skipped = 0;
            foreach (var choice in selected)
            {
                var imported = source.Read(choice.Index);
                if (imported.Source == "BlueStacks" && imported.Map.Items.Count > 0 && new ImportReview(imported.Map) { Owner = this }.ShowDialog() != true) return;
                chosen.Add((choice.Name, imported.Map, choice.Selected));
                skipped += imported.Ignored;
            }
            SchemeFile.AddCopies(prefs, chosen);
            LoadMap(); Save();
            MapTip.Text = $"Đã nhập {chosen.Count} bộ · {skipped} mục chưa chuyển. Dùng Thử phím để kiểm tra.";
        }
        catch (Exception ex) { MapTip.Text = "Không nhập được. " + ex.Message; }
    }
    void Export(object sender, RoutedEventArgs e)
    {
        var safe = new string(prefs.Selected.Select(c => Path.GetInvalidFileNameChars().Contains(c) ? '_' : c).ToArray());
        var d = new SaveFileDialog { FileName = safe + "-export", Filter = "BDuongStacks đầy đủ (*.json)|*.json|CFG cơ bản · thử nghiệm (*.cfg)|*.cfg" };
        if (d.ShowDialog(this) != true) return;
        try
        {
            bool cfg = d.FilterIndex == 2;
            if (!d.FileName.EndsWith(cfg ? ".cfg" : ".json", StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException("Đuôi tệp phải khớp với định dạng đã chọn.");
            string output;
            if (cfg)
            {
                var preview = LayoutImport.ExportCfg(prefs.Active, prefs.Selected);
                if (!GlassDialog.Confirm(this, "Xuất CFG cơ bản", preview.Message, "Xuất CFG")) return;
                output = preview.Text;
            }
            else output = prefs.Active.Export();
            File.WriteAllText(d.FileName, output);
            MapTip.Text = cfg ? "Đã xuất CFG và kiểm tra nhập lại trong BDuongStacks." : "Đã xuất bộ phím.";
        }
        catch (Exception ex) { MapTip.Text = ex.Message; }
    }
    void ResetMap(object sender, RoutedEventArgs e)
    {
        if (!GlassDialog.Confirm(this, "Đặt lại bộ phím", $"Khôi phục bố cục mặc định cho “{prefs.Selected}”? Các chỉnh sửa của bộ này sẽ mất.", "Đặt lại", true)) return;
        prefs.Maps[prefs.Selected] = new(); LoadMap(); Save();
    }
    void TestMap(object sender, RoutedEventArgs e)
    {
        Editor.Edit(!Editor.Editing); TestButton.Content = Editor.Editing ? "Thử phím" : "Sửa phím";
        MapTip.Text = Editor.Editing ? "Chọn vị trí để gán phím." : "Thử ngay trong khung phía trên. Không gửi thao tác đến điện thoại.";
        Editor.Focus();
    }
    internal async Task Exercise(string target)
    {
        Nav.SelectedIndex = 1;
        if (smoke)
        {
            var previous = prefs;
            prefs = new();
            var priorPhone = phone;
            phone = new(33, 2400, 1080, 120, 8192, 32);
            RefreshQuick();
            if (QuickCard.Visibility != Visibility.Visible || !QuickTitle.Text.Contains("Phải bắn"))
                throw new InvalidOperationException("Quick FPS card");
            phone = priorPhone;
            RefreshQuick();
            OptimizeShooter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (!prefs.Active.Fps.FireLock || !prefs.Options.SmartFps || !prefs.Options.UseOverlay || prefs.Maps.Count != 2)
                throw new InvalidOperationException("Shooter preset did not create an isolated layout");
            if (!prefs.Active.Fps.PairedMouse || !prefs.Options.MinimalHud || !prefs.Options.Competition)
                throw new InvalidOperationException("Shooter mouse and HUD configuration");
            UndoShooter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (prefs.BeforeShooter != null || prefs.Options.MinimalHud || prefs.Active.Fps.PairedMouse)
                throw new InvalidOperationException("Shooter undo");
            prefs = previous;
            LoadProfile("default");
        }
        Fps.SelectedIndex = 5;
        if (FpsGame.IsChecked != true) throw new InvalidOperationException("Game mode default");
        var priorOptions = prefs.Options;
        FpsGame.IsChecked = false;
        FpsGame.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options != (priorOptions with { FpsGame = false })) throw new InvalidOperationException("Mode changed user options");
        FpsGame.IsChecked = true;
        FpsGame.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options != priorOptions) throw new InvalidOperationException("Mode did not restore");
        if (prefs.Options.Fps != 120) throw new InvalidOperationException("FPS");
        SmartFps.IsChecked = true;
        SmartFps.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (!SmartFps.IsEnabled || !prefs.Options.SmartFps) throw new InvalidOperationException("Auto FPS opt-in");
        SmartFps.IsChecked = false;
        SmartFps.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options != priorOptions) throw new InvalidOperationException("Auto FPS opt-out");
        SuperSharp.IsChecked = true;
        Nav.SelectedIndex = 2;
        SuperSharp.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        ShowAdapters(true);
        if (adapters.Length == 0 || AdapterPicker.Items.Count < 2)
            throw new InvalidOperationException("Missing Direct3D adapter");
        AdapterPicker.SelectedIndex = 1;
        if (prefs.Options.SharpAdapter != adapters[0].Key) throw new InvalidOperationException("GPU selection");
        LookChoice.SelectedIndex = 1;
        if (prefs.Options.ColorGrade.Saturation != 6 || prefs.Options.SharpLevel != 20)
            throw new InvalidOperationException("FPS preset");
        ResetGrade(this, new RoutedEventArgs());
        SharpStrength.Value = 65;
        gradeSliders[0].Value = 14;
        if (prefs.Options.ColorGrade.Contrast != 14) throw new InvalidOperationException("Studio colour");
        UpdateLayout();
        if (!prefs.Options.ProtectSharp || SharpStrength.ActualWidth < 100 || SharpPanel.ActualHeight < 80)
            throw new InvalidOperationException("Super Sharp panel layout");
        Scroll.ScrollToTop();
        await Task.Delay(320);
        UpdateLayout();
        if (StudioPreview.Source == null || Nav.SelectedIndex != 2) throw new InvalidOperationException("Missing preview");
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(target, "super-sharp.png"));
        foreach (bool allow in new[] { false, true })
        {
            AllowScale.IsChecked = allow;
            AllowScale.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
            if (prefs.Options.SharpUpscale != allow || prefs.Options.SharpLevel != 65 ||
                prefs.Options.ColorGrade.Contrast != 14 || !prefs.Options.ProtectSharp)
                throw new InvalidOperationException("Scale switch changed the grade or FPS guard");
        }
        ProtectSharp.IsChecked = false;
        ProtectSharp.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options.ProtectSharp) throw new InvalidOperationException("Sharp protection preference");
        ProtectSharp.IsChecked = true;
        ProtectSharp.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (!PlayerMode.Pick(prefs.Options.ForSharpPlayback()).Sharp || SharpSettings.Visibility != Visibility.Visible || prefs.Options.SharpLevel != 65)
            throw new InvalidOperationException("GPU Super Sharp options");
        LookChoice.SelectedIndex=Array.FindIndex(SharpLook.Presets,p=>p.Name=="Super Sharp Lite")+1;
        if (!prefs.Options.SharpLite || AllowScale.IsEnabled || prefs.Options.SharpLevel!=18)
            throw new InvalidOperationException("Lite preset");
        ProtectSharp.IsChecked=false;
        ProtectSharp.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        LookChoice.SelectedIndex=Array.FindIndex(SharpLook.Presets,p=>p.Name=="Adaptive · Wi-Fi")+1;
        if (prefs.Options.SharpLite || !prefs.Options.CleanEdges || !prefs.Options.ProtectSharp ||
            prefs.Options.SharpLevel!=24 || !AllowScale.IsEnabled)
            throw new InvalidOperationException("Adaptive Wi-Fi preset");
        foreach(var (quick,mode) in new[]{(QuickUltra,SharpMode.Ultra),(QuickOriginal,SharpMode.Original),
            (QuickLite,SharpMode.Lite),
            (QuickCompetitive,SharpMode.Competitive),(QuickAdaptive,SharpMode.Adaptive)})
        {
            quick.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if(SharpModes.Current(prefs.Options)!=mode || SuperSharp.IsChecked!=prefs.Options.SuperSharp ||
                SharpStrength.Value!=prefs.Options.SharpLevel || Denoise.IsChecked!=prefs.Options.CleanEdges)
                throw new InvalidOperationException("Quick GPU mode "+mode);
        }
        GlassSmoke.Capture((FrameworkElement)Content, Path.Combine(target, "sharp-adaptive.png"));
        if (WatchFilter.IsEnabled || WatchFilter.IsChecked==true || FilterStudy.Text.Length!=0)
            throw new InvalidOperationException("GPU comparison must be off without a live GPU player");
        GlassSmoke.Evidence(this,target);
        ResetSharpOptions(this, new RoutedEventArgs());
        if (prefs.Options.SharpAdapter != null || prefs.Options.SuperSharp || prefs.Options.SharpLevel != 20 || prefs.Options.ColorGrade != default ||
            !prefs.Options.ProtectSharp || !prefs.Options.SharpUpscale || prefs.Options.SharpLite ||
            prefs.Options.CleanEdges || StudioSplit.Value != 50)
            throw new InvalidOperationException("GPU reset");
        SharpStrength.Value = priorOptions.SharpLevel;
        gradeSliders[0].Value = 0;
        SuperSharp.IsChecked = false;
        SuperSharp.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options.SuperSharp || prefs.Options.ForSharpPlayback() != prefs.Options ||
            PlayerMode.Pick(prefs.Options) != PlayerMode.Pick(priorOptions))
            throw new InvalidOperationException("Sharp off must restore playback");
        if (prefs.Options.Hardware != priorOptions.Hardware || prefs.Options.Integrated != priorOptions.Integrated)
            throw new InvalidOperationException("Sharp changed the saved video mode");
        DockVideo.IsChecked = true;
        DockVideo.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        BufferChoice.SelectedIndex = 1;
        if (PlayerMode.Pick(prefs.Options).BufferMs != 4) throw new InvalidOperationException("Short buffer");
        BufferChoice.SelectedIndex = 3;
        if (!BufferChoice.IsEnabled || PlayerMode.Pick(prefs.Options) != new PlayerMode(true, 16)) throw new InvalidOperationException("Video buffer");
        PresetPicker.SelectedIndex = 1;
        if (BufferChoice.IsEnabled || BufferChoice.SelectedIndex != 0 || prefs.Options.VideoBuffer != 16)
            throw new InvalidOperationException("Competitive zero buffer");
        PresetPicker.SelectedIndex = (int)VideoPreset.Esports;
        if (prefs.Options.Preset != VideoPreset.Esports || BufferChoice.IsEnabled || BufferChoice.SelectedIndex != 0)
            throw new InvalidOperationException("Esports buffer");
        PresetPicker.SelectedIndex = (int)VideoPreset.Ultra;
        if (prefs.Options.Preset != VideoPreset.Ultra || BufferChoice.IsEnabled || BufferChoice.SelectedIndex != 0)
            throw new InvalidOperationException("Ultra buffer");
        PresetPicker.SelectedIndex = 0;
        if (BufferChoice.SelectedIndex != 3) throw new InvalidOperationException("Restore video buffer");
        InputMode.SelectedIndex = 2;
        if (BufferChoice.IsEnabled) throw new InvalidOperationException("UHID must use classic video");
        if (!prefs.Options.Uhid || prefs.Options.UseOverlay) throw new InvalidOperationException("UHID");
        InputMode.SelectedIndex = 1;
        if (prefs.Options.Uhid || prefs.Options.UseOverlay) throw new InvalidOperationException("SDK");
        InputMode.SelectedIndex = 0;
        if (!prefs.Options.UseOverlay || !BufferChoice.IsEnabled) throw new InvalidOperationException("Touch");
        BufferChoice.SelectedIndex = 0;
        DockVideo.IsChecked = false;
        DockVideo.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (prefs.Options != priorOptions) throw new InvalidOperationException("Video defaults");
        SampleRatio.SelectedIndex = 0;
        if (Math.Abs(SampleScreen.Height - 506.25) > .01) throw new InvalidOperationException("Aspect preview");
        SampleRatio.SelectedIndex = 2; SampleRatio.SelectedIndex = 1;
        Nav.SelectedIndex = 3; UpdateLayout(); Editor.ExerciseGroup();
        Insert(new(), "Kiểm tra"); Editor.Add("Z"); Editor.Map.SensitivityX = 1.5; Editor.Change();
        Editor.AddLinkedTouch(.2, .7);
        if (Editor.Map.TouchCount(Editor.Selected!) != 2) throw new InvalidOperationException("Link touches");
        Editor.History(false);
        if (Editor.Map.Nodes.Any(n => n.Together)) throw new InvalidOperationException("Undo group");
        Editor.Place("Zoom", .5, .4);
        Editor.History(false);
        if (Editor.Map.Nodes.Any(n => n.Tool == "Zoom")) throw new InvalidOperationException("Undo");
        Editor.History(true);
        if (!Editor.Map.Nodes.Any(n => n.Tool == "Zoom")) throw new InvalidOperationException("Redo");
        if (prefs.Active.SensitivityX != 1.5 || !prefs.Active.Has("Z")) throw new InvalidOperationException("Map");
        Editor.ShowInspector();
        foreach (var tool in Layout.Tools)
        {
            Editor.Place(tool, .4, .5);
            if (Editor.Selected?.Tool != tool) throw new InvalidOperationException("Control: " + tool);
            Editor.ShowInspector();
        }
        Editor.Map.CopyFrom(Layout.Read(Editor.Map.Export()));
        Nav.SelectedIndex = 4;
        TogglePlayCheck(this,new RoutedEventArgs());
        if (playCheck==null) throw new InvalidOperationException("Manual check did not start");
        TogglePlayCheck(this,new RoutedEventArgs());
        if (playCheck!=null || !PlayCheckInfo.Text.Contains("hủy")) throw new InvalidOperationException("Cancel play check");
        for (int i = 0; i < 65; i++) LiveData(new(new Plan(120, 1920, 40, "h264", true, true), new Sample(60 + i, 0), "1920 × 864", 35, "d3d11va"));
        if (PlotFrames([1, 2, 3])?.P95 != 3 || FrameLine.Points.Count != 3 || PlotFrames([]) != null ||
            FrameChart.Visibility != Visibility.Collapsed) throw new InvalidOperationException("HWUI chart");
        FrameInfo.Text = "";
        var collection = new SchemeFile(SchemeFile.Backup(prefs), "Collection");
        var (choose, checks) = BuildPicker(this, collection);
        if (checks.Count < 2 || checks.Count(c => c.IsChecked == true) != 1 || !choose.Accept.IsEnabled)
            throw new InvalidOperationException("Backup picker");
        foreach (var option in checks) option.IsChecked = false;
        checks[0].RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Primitives.ButtonBase.ClickEvent));
        if (choose.Accept.IsEnabled) throw new InvalidOperationException("Empty import");
        choose.Close();
        var preview = samples.Last().Value with { KeyTime = new(32, 0.025, 0.08), MouseTime = new(215, 4.7, 8.3), QueueTime = new(256, 0.09, 0.25) };
        if (DiagnosticCsv(preview) != ",,,motion,,,,,," ||
            DiagnosticCsv(preview with { Transport = "wifi", Wifi = new(31, 5, 8), WifiAge = 6 }) != ",,,motion,wifi,31,5.0000,8.0000,6.00,3.0000" ||
            !DiagnosticCsv(preview with { ResponseGaps = new(31, 5, 8) }).StartsWith("31,5.0000,8.0000,"))
            throw new InvalidOperationException("Latency advice columns");
        if (!TimingCsv(preview).EndsWith("256,0.0900,0.2500,,,") || TimingCsv(preview).Split(',').Length != 12 ||
            !TimingText(preview).Contains("p95")) throw new InvalidOperationException("Timing report");
        if (!WindowStats.Text.Contains("60 mẫu") || !WindowStats.Text.Contains("p10") ||
            ResourceCsv(preview) != ",,,,," || ResourceCsv(preview with { Pc = new(1.2, null, 1), Usb = new(31, 1, 3) }) != "1.200,,31,1.000,3.000,")
            throw new InvalidOperationException("Rolling range or resource CSV fields");
        if (samples.Count != 65 || Chart.Points.Count != 60) throw new InvalidOperationException("Chart");
        await Task.Yield();
        using var proc = Android.Start("scrcpy", ["--version"]);
        var version = await proc.StandardOutput.ReadToEndAsync();
        await proc.WaitForExitAsync();
        if (proc.ExitCode != 0 || !version.Contains("scrcpy 5.1")) throw new IOException("scrcpy 5.1");
    }
}
