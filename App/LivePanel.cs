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
    readonly StackPanel rail = new() { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    Window? panel;
    ToolsPanel? tools;
    ComboBox? schemes;
    bool closingPanel;
    string? lastPackage, currentPackage;
    Dictionary<string, string>? pendingLinks;
    Button? appLink;
    internal bool TrackPackage => !ending && (EditorVisible || profiles.AppMaps.Count > 0 && HasInputFocus && !surface.Typing);

    internal void ObservePackage(string? package)
    {
        if (ending || surface.Typing) return;
        currentPackage = package;
        if (EditorVisible) { UpdateLinkButton(); return; }
        if (package == null || package == lastPackage) return;
        if (lastPackage != null) surface.Release();
        lastPackage = package;
        if (profiles.AppMaps.TryGetValue(package, out var scheme)) SelectScheme(scheme);
    }

    void UpdateLinkButton()
    {
        if (appLink == null || pendingLinks == null) return;
        appLink.IsEnabled = currentPackage != null;
        string? scheme = currentPackage == null ? null : pendingLinks.GetValueOrDefault(currentPackage);
        string verb = scheme == profiles.Selected ? "Bỏ liên kết" : scheme == null ? "Gắn với" : "Gắn lại";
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
        if (pendingLinks.GetValueOrDefault(currentPackage) == profiles.Selected) pendingLinks.Remove(currentPackage);
        else pendingLinks[currentPackage] = profiles.Selected;
        UpdateLinkButton();
    }
    internal bool EditorVisible => panel?.IsVisible == true;

    void AddRail()
    {
        var stack = new StackPanel();
        var frame = new Border
        {
            Background = Surface.Ink("#DC191C39"),
            CornerRadius = new(11),
            Padding = new(3),
            BorderBrush = Surface.Ink("#55C1CFEF"),
            BorderThickness = new(1),
            Margin = new(0, 0, 6, 0),
            Child = stack
        };
        rail.Children.Add(frame);
        void Tool(string glyph, string title, Action run)
        {
            var b = new Button
            {
                FontFamily = new FontFamily("Segoe MDL2 Assets"),
                FontSize = 16,
                Padding = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = Brushes.White,
                Width = 31,
                Height = 33,
                Margin = new(1),
                Content = glyph,
                ToolTip = title,
                Focusable = false
            };
            b.Click += (_, _) => { run(); if (!ending) surface.Focus(); };
            stack.Children.Add(b);
            if (stack.Children.Count == 1) b.PreviewMouseRightButtonDown += (_, e) => { e.Handled = true; TogglePanel(); };
        }
        Tool("\uE765", "Trình điều khiển · Ctrl + Shift + A", TogglePanel);
        Tool("\uE8D2", "Gõ chữ / chơi · Ctrl + Shift + T", ToggleTyping);
        Tool("\uE7B3", "Ẩn hoặc hiện phím · Ctrl + Shift + H", () => { surface.Labels = !surface.Labels; surface.Redraw(); });
        Tool("\uE8AB", "Đổi bộ phím · Ctrl + Shift + Q", NextProfile);
        Tool("\uE740", "Toàn màn hình · F11", Full);
        host.Children.Add(rail);
    }

    internal void NextProfile()
    {
        var all = profiles.Maps.Keys.ToList();
        if (all.Count < 2) { Notify("Chỉ có một bộ phím. Thêm bộ mới ở trang Bộ phím."); return; }
        SelectScheme(all[(all.IndexOf(profiles.Selected) + 1) % all.Count]);
    }

    void SelectScheme(string key)
    {
        if (profiles.Selected == key || !profiles.Maps.ContainsKey(key)) return;
        surface.Release();
        profiles.Selected = key;
        surface.Load(profiles.Active, panel != null);
        if (schemes != null) schemes.SelectedItem = key;
        UpdateLinkButton();
        persist(); Notify("Bộ phím · " + key);
    }

    internal void TogglePanel()
    {
        if (panel != null) { ClosePanel(true); return; }
        if (ending) return;
        surface.Load(profiles.Active, true);
        tools = new ToolsPanel();
        tools.Attach(surface);
        tools.Saved += () => ClosePanel(true);
        tools.Cancelled += () => ClosePanel(false);
        var root = new DockPanel { Background = Surface.Ink("#D019203C") };
        var head = new TextBlock { Text = "Bộ phím", FontWeight = FontWeights.SemiBold, FontSize = 15, Foreground = Brushes.White, VerticalAlignment = VerticalAlignment.Center };
        var close = new Button { Content = "×", Width = 32, Height = 30, Padding = new Thickness(0), FontSize = 17 };
        close.Click += (_, _) => ClosePanel(true);
        var bar = new DockPanel { Margin = new(14, 5, 10, 4), Height = 34 };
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
            Width = 310,
            Height = 726,
            Background = Surface.Ink("#151830"),
            WindowStartupLocation = WindowStartupLocation.Manual
        };
        WindowChrome.SetWindowChrome(panel, new WindowChrome { CaptionHeight = 40, ResizeBorderThickness = new(0), GlassFrameThickness = new(-1), UseAeroCaptionButtons = false });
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
        closingPanel = true;
        tools?.Detach();
        if (!apply) surface.Revert();
        else
        {
            if (pendingLinks != null) profiles.AppMaps = pendingLinks;
            surface.SavePoint();
            persist();
        }
        if (currentPackage != null) lastPackage = currentPackage;
        pendingLinks = null; appLink = null;
        surface.Edit(false);
        panel.Close();
        panel = null; tools = null; schemes = null; closingPanel = false;
        wasActive = false; // Allow Follow to reclaim focus if Windows activates the video owner on close.
        if (!ending) { Activate(); surface.Focus(); Notify(apply ? "Đã áp dụng bộ phím." : "Đã hoàn nguyên bộ phím."); }
    }

    static bool EditorChord(KeyEventArgs e) => e.Key == Key.A && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift);
}
