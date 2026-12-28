using BDuong;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Shell;

namespace BDuongStacks;

// The bundled SDL client still owns its swap chain and all frame presentation.
// WPF only arranges its child HWND. Never read back frames or forward global input.
internal partial class PlayerWindow : Window
{
    [StructLayout(LayoutKind.Sequential)] struct Bounds { public int Left, Top, Right, Bottom; }
    [StructLayout(LayoutKind.Sequential)] struct Pixel { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct Monitor { public int Size; public Bounds Screen, Work; public int Flags; }
    [DllImport("user32")] static extern nint MonitorFromWindow(nint window, uint flags);
    [DllImport("user32")] static extern bool GetMonitorInfoW(nint monitor, ref Monitor info);
    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint window, out int id);
    [DllImport("user32")] static extern nint GetWindowDpiAwarenessContext(nint window);
    [DllImport("user32")] static extern bool AreDpiAwarenessContextsEqual(nint a, nint b);
    [DllImport("user32")] static extern nint GetParent(nint window);
    [DllImport("user32")] static extern nint SetParent(nint window, nint parent);
    [DllImport("user32")] static extern int GetWindowLongW(nint window, int index);
    [DllImport("user32", SetLastError = true)] static extern int SetWindowLongW(nint window, int index, int value);
    [DllImport("user32")] static extern bool GetWindowRect(nint window, out Bounds rect);
    [DllImport("user32")] static extern bool ScreenToClient(nint window, ref Pixel pixel);
    [DllImport("user32")] static extern bool SetWindowPos(nint window, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32")] static extern bool EnableWindow(nint window, bool enable);
    [DllImport("user32")] static extern bool IsWindowEnabled(nint window);

    internal nint Handle { get; private set; }
    internal nint Child { get; private set; }
    int processId, style, tw, th;
    Bounds saved;
    bool ending, stretch, arranging, changed;
    WindowChrome? chrome;
    WindowState previous;
    internal bool Fullscreen { get; private set; }
    internal bool Attached => OwnsChild && GetParent(Child) == Handle;
    bool OwnsChild => Child != 0 && GetWindowThreadProcessId(Child, out int id) != 0 && id == processId;
    internal event Action? LayoutReady;

    internal PlayerWindow(Action stop)
    {
        InitializeComponent();
        Closing += (_, e) => { if (!ending) { e.Cancel = true; stop(); } };
        StateChanged += (_, _) => MaxButton.Content = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";
        Stage.SizeChanged += (_, _) => ArrangeVideo();
        Caption.SizeChanged += (_, _) => FitCaption();
        ToolSlot.SizeChanged += (_, _) => FitCaption();
        Details.SizeChanged += (_, _) => FitDetails();
        DpiChanged += (_, _) => Dispatcher.BeginInvoke(() => ArrangeVideo());
    }

    bool metricsHidden;
    internal void SetMetricsHidden(bool value)
    {
        if (metricsHidden == value) return;
        metricsHidden = value;
        FitCaption();
    }

    void FitCaption()
    {
        double width = Caption.ActualWidth;
        bool expanded = ToolSlot.ActualWidth > 60;
        Brand.Visibility = width < (expanded ? 670 : 410) ? Visibility.Collapsed : Visibility.Visible;
        RateChip.Visibility = metricsHidden || expanded && width < 530 ? Visibility.Collapsed : Visibility.Visible;
        Details.Visibility = !metricsHidden && width >= (expanded ? 790 : 510) ? Visibility.Visible : Visibility.Collapsed;
    }

    internal bool Attach(nint window, int pid, int width, int height, bool fill)
    {
        Child = window; processId = pid;
        if (!OwnsChild || GetParent(window) != 0 || !IsWindowEnabled(window) ||
            !GetWindowRect(window, out saved) || !OperatingSystem.IsWindowsVersionAtLeast(10, 0, 15063)) return false;
        var launcher = Application.Current.MainWindow;
        Handle = new WindowInteropHelper(this).EnsureHandle();
        if (!AreDpiAwarenessContextsEqual(GetWindowDpiAwarenessContext(Handle), GetWindowDpiAwarenessContext(window))) return false;
        stretch = fill;
        tw = width; th = height;
        Show();
        var anchor = launcher != null && launcher != this ? new WindowInteropHelper(launcher).Handle : window;
        Monitor monitor = new() { Size = Marshal.SizeOf<Monitor>() };
        if (GetMonitorInfoW(MonitorFromWindow(anchor, 2), ref monitor))
        {
            var work = monitor.Work;
            int w = work.Right - work.Left, h = work.Bottom - work.Top;
            var fit = FrameArea.Fit((int)(w * .81), (int)(h * .78), width, height, false);
            var dpi = System.Windows.Media.VisualTreeHelper.GetDpi(this);
            int x = (int)Math.Max(MinWidth * dpi.DpiScaleX, fit.Width + 10 * dpi.DpiScaleX);
            int y = (int)Math.Max(MinHeight * dpi.DpiScaleY, fit.Height + 51 * dpi.DpiScaleY);
            SetWindowPos(Handle, 0, work.Left + (w - x) / 2, work.Top + (h - y) / 2, x, y, 0x14);
        }
        UpdateLayout();
        if (!OwnsChild) return false;
        style = GetWindowLongW(window, -16);
        if ((style & 0x40000000) != 0) return false;
        int childStyle = (style & 0x7F30FFFF) | 0x44000000; // WS_CHILD, WS_CLIPSIBLINGS, no popup or frame
        if (SetWindowLongW(window, -16, childStyle) == 0 && Marshal.GetLastWin32Error() != 0) return false;
        changed = true;
        SetParent(window, Handle);
        if (!Attached) return false;
        EnableWindow(window, false);
        return !IsWindowEnabled(window) && ArrangeVideo(true);
    }

    internal void Display(int width, int height)
    {
        tw = width; th = height;
        ArrangeVideo();
    }

    internal bool ArrangeVideo(bool force = false)
    {
        if (ending || arranging || !changed || WindowState == WindowState.Minimized || !Attached ||
            !Stage.IsLoaded || Stage.ActualWidth < 1 || Stage.ActualHeight < 1) return false;
        var start = Stage.PointToScreen(new Point());
        var end = Stage.PointToScreen(new Point(Stage.ActualWidth, Stage.ActualHeight));
        var frame = FrameArea.Fit((int)Math.Round(end.X - start.X), (int)Math.Round(end.Y - start.Y), tw, th, stretch);
        if (frame.Width < 1 || frame.Height < 1) return false;
        Pixel pt = new() { X = (int)Math.Round(start.X) + frame.X, Y = (int)Math.Round(start.Y) + frame.Y };
        if (!force && GetWindowRect(Child, out var old) && old.Left == pt.X && old.Top == pt.Y &&
            old.Right - old.Left == frame.Width && old.Bottom - old.Top == frame.Height) return true;
        if (!ScreenToClient(Handle, ref pt)) return false;
        arranging = true;
        try
        {
            if (!SetWindowPos(Child, 0, pt.X, pt.Y, frame.Width, frame.Height, force ? 0x70u : 0x14u)) return false;
            LayoutReady?.Invoke();
            return true;
        }
        finally { arranging = false; }
    }

    string resolution = "", videoInfo = "", fullInfo = "";

    void FitDetails()
    {
        Details.Text = Details.ActualWidth switch
        {
            < 205 => resolution,
            < 360 => videoInfo,
            _ => fullInfo
        };
    }

    internal void UpdateStats(int? fps, string size, string renderer, int buffer, string? link=null, int cap=0, BDuong.DisplayRate display=default)
    {
        Rate.Text = (fps?.ToString() ?? "–") + " FPS";
        Rate.ToolTip = cap>0 ? $"FPS hiển thị trên PC · trần {cap} FPS\n{display.Label}" : "FPS hiển thị trên PC";
        resolution = size;
        videoInfo = $"{size}   ·   {renderer}   ·   Đệm {buffer} ms";
        fullInfo = videoInfo + "   ·   F11 toàn màn hình";
        Details.ToolTip = link==null ? fullInfo : link+" · RTT là khứ hồi ADB, GPU là shader p95\n"+fullInfo;
        if (link!=null) { videoInfo=link; fullInfo=link+" · "+size; }
        FitDetails();
    }

    internal void ToggleFullscreen()
    {
        if (ending) return;
        if (!Fullscreen)
        {
            chrome = WindowChrome.GetWindowChrome(this);
            previous = WindowState;
            WindowState = WindowState.Normal;
            Caption.Visibility = Visibility.Collapsed;
            Stage.Margin = new Thickness(0);
            WindowChrome.SetWindowChrome(this, null);
            ResizeMode = ResizeMode.NoResize;
            WindowState = WindowState.Maximized;
        }
        else
        {
            WindowState = WindowState.Normal;
            ResizeMode = ResizeMode.CanResize;
            WindowChrome.SetWindowChrome(this, chrome);
            Caption.Visibility = Visibility.Visible;
            Stage.Margin = new Thickness(5, 0, 5, 5);
            WindowState = previous;
        }
        Fullscreen = !Fullscreen;
        UpdateLayout();
        ArrangeVideo();
    }

    void Minimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void Maximize(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void StopPlayback(object sender, RoutedEventArgs e) => Close();

    internal void Finish()
    {
        if (ending) return;
        ending = true;
        if (changed && OwnsChild)
        {
            if (Attached) SetParent(Child, 0);
            SetWindowLongW(Child, -16, style);
            EnableWindow(Child, true);
            SetWindowPos(Child, 0, saved.Left, saved.Top, saved.Right - saved.Left, saved.Bottom - saved.Top, 0x74);
        }
        Child = 0;
        Close();
    }
}
