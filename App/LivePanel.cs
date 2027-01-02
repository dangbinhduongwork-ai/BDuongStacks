using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;
using BDuong;

namespace BDuongStacks;

internal partial class Overlay
{
    readonly Preferences profiles;
    readonly Action persist;
    internal Func<bool>? SaveLive { get; init; }
    readonly PlaybackToolbar rail;
    Window? panel;
    ToolsPanel? tools;
    ComboBox? schemes;
    bool closingPanel;
    string? lastPackage, currentPackage;
    Dictionary<string, string>? pendingLinks;
    readonly Dictionary<string, Layout> drafts = [];
    string? draftName;
    string ActiveName => draftName ?? profiles.Selected;

    void EditScheme(string name)
    {
        if (!drafts.TryGetValue(name, out var copy))
            drafts[name] = copy = Layout.Read(profiles.Maps[name].Export());
        draftName = name;
        surface.Load(copy, true);
    }
    Button? appLink;
    internal bool TrackPackage => !ending && (EditorVisible || profiles.AppMaps.Count > 0 && HasInputFocus && !surface.Typing);

    // The game decides which finger turns the camera during a shot. Read it when the
    // session starts and again on each F1, never on a timer while playing.
    int gameReads = 3;
    long nextGameRead;
    internal bool NeedsGame => gameReads > 0 && Environment.TickCount64 >= nextGameRead && !ending &&
        HasInputFocus && !surface.Typing && surface.Map.Has("Look");

    internal void ObserveGame(string? package)
    {
        nextGameRead = Environment.TickCount64 + 1000;
        if (package == null) { gameReads = Math.Max(0, gameReads - 1); return; }
        gameReads = 0;
        if (!ending) surface.OneThumb = ForegroundApp.OneThumb(package);
    }

    internal void ObservePackage(string? package)
    {
        if (ending || surface.Typing) return;
        currentPackage = package;
        if (EditorVisible) { UpdateLinkButton(); return; }
        if (package == null || package == lastPackage) return;
        if (lastPackage != null) surface.Release();
        lastPackage = package;
        if (!profiles.Pinned && profiles.AppMaps.TryGetValue(package, out var scheme)) SelectScheme(scheme);
    }

    void UpdateLinkButton()
    {
        if (appLink == null || pendingLinks == null) return;
        appLink.IsEnabled = currentPackage != null;
        string? scheme = currentPackage == null ? null : pendingLinks.GetValueOrDefault(currentPackage);
        string verb = scheme == ActiveName ? "Bỏ liên kết" : scheme == null ? "Gắn với" : "Gắn lại";
        appLink.Content = new TextBlock
        {
            Text = currentPackage == null ? "Chưa nhận diện ứng dụng" : $"{verb} · {currentPackage}",
            TextTrimming = TextTrimming.CharacterEllipsis,
            MaxWidth = 248
        };
        appLink.ToolTip = currentPackage == null ? "Mở ứng dụng trên điện thoại. Một số máy giới hạn đọc cửa sổ đang mở." :
            $"{currentPackage}\nBộ phím tự động · {scheme ?? "Chưa gắn"}\nBấm Lưu để áp dụng.";
    }

    internal void ToggleAppLink()
    {
        if (currentPackage == null || pendingLinks == null) return;
        if (pendingLinks.GetValueOrDefault(currentPackage) == ActiveName) pendingLinks.Remove(currentPackage);
        else pendingLinks[currentPackage] = ActiveName;
        UpdateLinkButton();
    }
    internal bool EditorVisible => panel?.IsVisible == true;

    PlaybackToolbar CreateToolbar()
    {
        Action WithFocus(Action run) => () =>
        {
            if (ending) return;
            if (player?.IsActive == true && !IsActive) Activate();
            run();
            if (!ending) surface.Focus();
        };
        return new(WithFocus(TogglePanel), WithFocus(ToggleTyping),
            WithFocus(ToggleLabels),
            WithFocus(NextProfile), WithFocus(Full), WithFocus(ToggleDetails),
            WithFocus(() => { metricsHidden = !metricsHidden; rail.SetMetricsHidden(metricsHidden); until = DateTime.MinValue; }),
            WithFocus(() => { railCollapsed = !railCollapsed; rail.SetCollapsed(railCollapsed); }), WithFocus(ToggleDrill),
            Sharp == null ? null : WithFocus(() =>
            {
                Sharp.Toggle();
                rail.SetSharp(Sharp);
                Notify(Sharp.Label);
            }));
    }

    void ToggleLabels()
    {
        surface.Labels = !surface.LabelsOn;
        surface.Redraw();
        // The cursor hides the labels, so say what the next F1 will do.
        if (!surface.GameMode) Notify(surface.LabelsOn ? "Nhãn phím sẽ hiện khi nhấn F1." : "Nhãn phím sẽ ẩn khi chơi.");
    }

    internal void NextProfile()
    {
        var all = profiles.Maps.Keys.ToList();
        if (all.Count < 2) { Notify("Chỉ có một bộ phím. Thêm bộ mới ở trang Bộ phím."); return; }
        SelectScheme(all[(all.IndexOf(ActiveName) + 1) % all.Count]);
    }

    void SelectScheme(string key)
    {
        if (ActiveName == key || !profiles.Maps.ContainsKey(key)) return;
        if (draftName != null)
        {
            EditScheme(key);
            if (schemes != null) schemes.SelectedItem = key;
            UpdateLinkButton();
        }
        else
        {
            bool playing = surface.GameMode;
            profiles.Selected = key;
            surface.Load(profiles.Active, false);
            persist();
            // Changing keys while playing keeps playing.
            if (playing && HasInputFocus) ToggleGame();
            // A camera without room has just explained itself.
            if (surface.GameMode && !surface.Locked && surface.Map.Has("Look")) return;
        }
        Notify("Bộ phím · " + key);
    }

    internal void TogglePanel()
    {
        if (panel != null) { ClosePanel(true); return; }
        if (ending) return;
        EditScheme(profiles.Selected);
        tools = new ToolsPanel();
        tools.Attach(surface);
        tools.Saved += () => ClosePanel(true);
        tools.Cancelled += () => ClosePanel(false);
        var root = new DockPanel { Background = Glass.Brush("Pane") };
        tools.Margin = new Thickness(10, 2, 10, 10);
        var head = new TextBlock { Text = "Bộ phím · Esc hủy mọi sửa đổi", FontWeight = FontWeights.SemiBold, FontSize = 15, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        var close = new Button { Content = "×", Width = 32, Height = 32, Padding = new Thickness(0), FontSize = 17, ToolTip = "Lưu và đóng" };
        close.Click += (_, _) => ClosePanel(true);
        var bar = new DockPanel { Margin = new(19, 9, 12, 8), Height = 34 };
        DockPanel.SetDock(close, Dock.Right); bar.Children.Add(close); bar.Children.Add(head);
        WindowChrome.SetIsHitTestVisibleInChrome(close, true);
        DockPanel.SetDock(bar, Dock.Top); root.Children.Add(bar);
        schemes = new ComboBox { ItemsSource = profiles.Maps.Keys.ToArray(), SelectedItem = profiles.Selected, Margin = new(12, 2, 12, 8) };
        schemes.SelectionChanged += (_, _) => { if (schemes?.SelectedItem is string key) SelectScheme(key); };
        DockPanel.SetDock(schemes, Dock.Top); root.Children.Add(schemes);
        currentPackage = null; pendingLinks = new(profiles.AppMaps);
        appLink = new Button { Margin = new(12, 0, 12, 8), FontSize = 12 };
        appLink.Click += (_, _) => ToggleAppLink();
        UpdateLinkButton();
        DockPanel.SetDock(appLink, Dock.Top); root.Children.Add(appLink);
        root.Children.Add(tools);
        panel = new Window
        {
            Owner = this,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize,
            Title = "BDuongStacks • Bộ phím",
            Content = root,
            ShowInTaskbar = false,
            Width = 336,
            Height = 770,
            Background = Surface.Ink("#151830"),
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        WindowChrome.SetWindowChrome(panel, new WindowChrome { CaptionHeight = 45, ResizeBorderThickness = new(0), GlassFrameThickness = new(-1), UseAeroCaptionButtons = false });
        panel.SourceInitialized += (s, _) => Glass.Enable((Window)s!);
        panel.Closing += (_, e) =>
        {
            if (!ending && !closingPanel) { e.Cancel = true; Dispatcher.BeginInvoke(() => ClosePanel(true)); }
        };
        panel.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.F2 or Key.Escape || EditorChord(e))
            { e.Handled = true; ClosePanel(e.Key != Key.Escape); }
            else if (e.Key == Key.Q && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
            { e.Handled = true; NextProfile(); }
        };
        var area = SystemParameters.WorkArea;
        var dpi = VisualTreeHelper.GetDpi(this);
        Monitor m = new() { Size = System.Runtime.InteropServices.Marshal.SizeOf<Monitor>() };
        if (GetMonitorInfoW(MonitorFromWindow(video, 2), ref m))
            area = new Rect(m.Work.L / dpi.DpiScaleX, m.Work.T / dpi.DpiScaleY, (m.Work.R - m.Work.L) / dpi.DpiScaleX, (m.Work.B - m.Work.T) / dpi.DpiScaleY);
        panel.Height = Math.Min(panel.Height, area.Height - 12);
        panel.Width = Math.Min(panel.Width, area.Width - 12);
        var right = (last.L + last.R) / dpi.DpiScaleX + 8;
        panel.Left = Math.Clamp(right, area.Left, Math.Max(area.Left, area.Right - panel.Width - 6));
        panel.Top = Math.Clamp(last.T / dpi.DpiScaleY, area.Top, Math.Max(area.Top, area.Bottom - panel.Height - 6));
        panel.Show();
        until = DateTime.MinValue;
        rail.Visibility = Visibility.Collapsed;
        Activate(); surface.Focus();
    }

    internal void ClosePanel(bool apply)
    {
        if (panel == null || closingPanel) return;
        if (apply)
        {
            try { foreach (var draft in drafts.Values) draft.CheckBindings(); }
            catch (System.IO.InvalidDataException e) { Notify(e.Message); return; }
        }
        closingPanel = true;
        bool stored=true;
        tools?.Detach();
        if (apply && draftName != null)
        {
            foreach (var pair in drafts) profiles.Maps[pair.Key] = pair.Value;
            profiles.Selected = draftName;
            if (pendingLinks != null) profiles.AppMaps = pendingLinks;
            if (SaveLive!=null) stored=SaveLive();
            else persist();
        }
        draftName = null;
        drafts.Clear();
        if (currentPackage != null) lastPackage = currentPackage;
        pendingLinks = null; appLink = null;
        surface.Load(profiles.Active, false);
        panel.Close();
        panel = null; tools = null; schemes = null; closingPanel = false;
        wasActive = false; // Allow Follow to reclaim focus if Windows activates the video owner on close.
        if (!ending)
        {
            Activate(); surface.Focus();
            Notify(!stored ? "Đang dùng bản nháp. Chưa ghi được, mở trình sửa và bấm Lưu lại." :
                (apply ? "Đã áp dụng bộ phím" : "Đã hủy thay đổi của cả phiên sửa") + " · Nhấn F1 để chơi.");
        }
    }

    static bool EditorChord(KeyEventArgs e) => e.Key == Key.A && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift);
}
