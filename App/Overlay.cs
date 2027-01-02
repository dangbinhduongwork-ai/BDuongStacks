using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using BDuong;

namespace BDuongStacks;

internal partial class Overlay : Window
{
    [StructLayout(LayoutKind.Sequential)] struct RectI { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct XY { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RawDevice { public ushort Page, Usage; public uint Flags; public nint Target; }
    [StructLayout(LayoutKind.Sequential)] struct Monitor { public int Size; public RectI Bounds, Work; public int Flags; }
    [DllImport("user32")] static extern bool GetClientRect(nint hwnd, out RectI r);
    [DllImport("user32")] static extern bool GetWindowRect(nint hwnd, out RectI r);
    [DllImport("user32")] static extern bool ClientToScreen(nint hwnd, ref XY p);
    [DllImport("user32")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int w, int h, uint flags);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32")] static extern bool RegisterRawInputDevices(RawDevice[] devices, uint count, int size);
    [DllImport("user32")] static extern uint GetRawInputData(nint raw, uint command, byte[] data, ref uint size, uint header);
    [DllImport("user32")] static extern bool ClipCursor(ref RectI bounds);
    [DllImport("user32", EntryPoint = "ClipCursor")] static extern bool Unclip(nint empty);
    [DllImport("user32")] static extern int GetWindowLongW(nint hwnd, int index);
    [DllImport("user32")] static extern int SetWindowLongW(nint hwnd, int index, int value);
    [DllImport("user32")] static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32")] static extern bool GetMonitorInfoW(nint monitor, ref Monitor data);
    readonly nint video, handle, owner;
    readonly PlayerWindow? player;
    readonly Surface surface = new();
    readonly DispatcherTimer tracker = new() { Interval = TimeSpan.FromMilliseconds(33) };
    readonly PlaybackBadge badge = new();
    readonly CombatHud hud = new();
    bool detailed, metricsHidden, railCollapsed;
    string detail = "";
    void ToggleDetails()
    {
        detailed = !detailed;
        if (detailed) { hidden = metricsHidden = false; rail.SetMetricsHidden(false); }
        else hud.Refresh(surface, false);
        until = DateTime.MinValue;
    }
    readonly Grid host = new();
    readonly Phone phone;
    TouchLink link;
    volatile bool waiting;
    // Keep the player, the layout and any unsaved draft while the session
    // replaces a dead control socket. Every finger lifts and nothing is replayed.
    internal void Suspend()
    {
        if (ending || waiting) return;
        waiting = true;
        // A channel that died while Android was still making the arrow may have died of it.
        if (pointer is { Created: true, Worked: false }) pointerRefused = true;
        DropPointer();
        CancelDrill(); EndResponse(); surface.Release();
        hud.Refresh(surface, false);
        until = DateTime.MinValue;
    }
    internal void Resume(TouchLink next)
    {
        if (ending) return;
        lock (surface.InputGate)
        {
            link = next;
            ResetStudyLocked();
        }
        waiting = false;
        Notify("Đã mở lại kênh cảm ứng · Nhấn F1 để chơi tiếp.");
    }
    readonly bool stretch;
    readonly byte[] rawData = new byte[64];
    LookFrames frames;
    MotionWorker? worker;
    [DllImport("user32")] static extern int GetMessageTime();
    long lockedSince;
    readonly MotionSource motionSource = new();
    RawMousePump? rawPump, standby;
    void PrepareReceiver()
    {
        if (!ending && IsLoaded && standby == null)
            standby = new RawMousePump(ReceiveIndependent);
    }
    internal bool DedicatedReceiver => rawPump != null;
    internal bool StandbyReady => standby?.Available == true;
    internal bool UnregisterMouse() => RegisterMouse(0);
    // Unregistering stops future WM_INPUT, but a pump may have already
    // dequeued its last packet and still be waiting for InputGate.
    volatile bool rawRegistered;
    bool RegisterMouse(nint target)
    {
        bool ok = RegisterRawInputDevices(
            [new() { Page = 1, Usage = 2, Flags = target == 0 ? 1u : 0u, Target = target }], 1, Marshal.SizeOf<RawDevice>());
        rawRegistered = ok && target != 0;
        return ok;
    }
    internal bool SmartRate { get; set; }
    internal Func<MouseSetup, int, bool, MouseDecision>? SelectRate;
    readonly RateWatch rateWatch = new();
    readonly HashSet<MouseSetup> rejected = [];
    MouseDecision? decision;
    MouseSetup? requested;
    internal WifiAim? WirelessAim;
    internal void MonitorRate(InputHealth sample, int rendered, double temperature, int skipped=0,
        Latency? queue=null, bool pressure=false)
    {
        if (surface.Locked && WirelessAim?.Observe(sample,new(rendered,skipped),temperature,queue,pressure)==true)
            Notify("Wi-Fi · 240 Hz chưa có lợi thế. Trở lại 120 Hz khi nhấn F1 lần sau.");
        if (surface.Locked && requested != null && decision is { Learned: true } learned &&
            !rejected.Contains(requested) && rateWatch.Observe(learned, sample, videoRate, rendered, temperature))
        {
            rejected.Add(requested);
            Notify("Nhịp Auto không còn ổn định. Trở về mức gốc khi nhấn F1 lần sau.");
        }
    }
    internal void ResetGame()
    {
        EndResponse();
        rejected.Clear(); decision = null; rateWatch.Reset();
        WirelessAim?.Reset();
        ResetStudy(); ClearTurn();
    }
    MouseSetup? setup;
    TurnMeter? turn;
    bool modified;
    long clippedAtLock;
    internal void ClearTurn() { turn = null; surface.LastTurn = null; }
    bool labelHint;
    void ToggleGame()
    {
        lock (surface.InputGate) ToggleFocused();
        if (surface.GameMode) { gameReads = 3; nextGameRead = 0; }
        if (!surface.GameMode || surface.LabelsOn || labelHint) return;
        labelHint = true;
        Notify("Đã bật phím nhưng nhãn đang ẩn · Ctrl + Shift + H để hiện.");
    }
    void ToggleFocused()
    {
        if (surface.Locked && !surface.Suspended && HasInputFocus && turn != null && setup != null)
        {
            // On manual unlock only, account for unapplied movement before lifting.
            if (motionStart != 0 || frames.HasTail)
            {
                batching = true; batchLength = 0;
                long start;
                try { start = DrainLook(); }
                finally { batching = false; }
                SendBatch(start);
            }
            surface.LastTurn = surface.Engine.ClippedSweeps == clippedAtLock ?
                turn.Finish(setup, InputStats()) : null;
        }
        surface.ToggleGame();
    }
    long previousRaw, activeTicks, rawIntervals;
    long lastDispatch, dispatchTicks, intervals;
    long studyEpoch;
    readonly int videoRate;
    LookClock? clock;
    readonly Contact[] batch = new Contact[96 + 10]; // up to 32 re-anchors followed by a linked button group
    int batchLength;
    bool batching, clipped;
    int width, height, style;
    RectI original, last;
    bool fullscreen, hidden, wasActive;
    readonly ToolbarIdle toolbarIdle=new();
    volatile bool ending;
    DateTime until;
    string message = "", metrics = "";
    public event Action? RequestStop;

    internal SharpControl? Sharp { get; }
    public Overlay(nint target, Phone device, Preferences prefs, TouchLink channel, bool fill, Action save, int fps, PlayerWindow? player = null, SharpControl? sharp = null)
    {
        Sharp = sharp;
        videoRate = fps;
        frames = new(prefs.Active.Fps.ResolveHz(fps));
        surface.MotionRate = Math.Clamp(fps, 60, 120);
        surface.FpsGame = prefs.Options.FpsGame;
        profiles = prefs; persist = save; video = target; phone = device; link = channel; stretch = fill;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        Background = Brushes.Transparent;
        Width = 10; Height = 10;
        Title = "BDuongStacks • Điều khiển";
        host.Children.Add(surface); host.Children.Add(hud); host.Children.Add(badge); rail = CreateToolbar();
        Content = host;
        this.player = player;
        PlaceTools();
        owner = player?.Handle ?? target;
        var interop = new WindowInteropHelper(this) { Owner = owner };
        handle = interop.EnsureHandle();
        HwndSource.FromHwnd(handle)?.AddHook(Raw);
        surface.Load(prefs.Active, false);
        hidden = prefs.Options.MinimalHud;
        surface.CommitRequested += () => ClosePanel(true);
        surface.Note += Notify;
        surface.LockChanged += Lock;
        surface.Control += data => { if (HasInputFocus) link.Queue(data); };
        PreviewMouseDown += (_, e) =>
        {
            if (!surface.Editing && surface.IsMouseOver && surface.Map.SwitchKey == Surface.MouseName(e.ChangedButton))
            { ToggleTyping(); e.Handled = true; }
        };
        var contacts = new ContactGate();
        surface.InputActive = () => HasInputFocus;
        surface.DispatchKey = DispatchKey;
        surface.DispatchFrame = DispatchFrame;
        surface.Pointed += PointAt;
        surface.Entering += DropPointer;
        surface.Send += c =>
        {
            if (width <= 0 || !contacts.Accept(c, batching || HasInputFocus, width, height)) return;
            if (c.Action == 0 && response is { State: ProbeState.Ready or ProbeState.Settling })
            {
                responsePressedAt=Stopwatch.GetTimestamp();
                response.Press(responseWatch.Elapsed.TotalMilliseconds);
            }
            if (!batching)
            {
                link.QueueContacts([c], width, height);
                return;
            }
            if (batchLength == batch.Length) SendBatch();
            batch[batchLength++] = c;
        };
        Deactivated += (_, _) => { CancelDrill(); EndResponse(); surface.Release(); hud.Refresh(surface, false); };
        Activated += (_, _) => surface.Focus();
        Loaded += (_, _) => PrepareReceiver();
        PreviewKeyDown += Shortcut;
        if (player != null) player.LayoutReady += Follow;
        tracker.Tick += (_, _) => { Follow(); GuidePointer(); };
        Closing += (_, e) => { if (!ending) { e.Cancel = true; Dispatcher.BeginInvoke(() => RequestStop?.Invoke()); } };
        Closed += (_, _) =>
        {
            standby?.Dispose(); standby = null;
            tracker.Stop();
            EndResponse();
            surface.Release();
            if (player?.ToolSlot.Child == rail) player.ToolSlot.Child = null;
        };
        Notify("Đang dùng chuột  ·  Nhấn F1 để chơi bằng phím  ·  Ctrl + Shift + A sửa phím  ·  Ctrl + Shift + T gõ chữ");
    }

    public void Display(int w, int h)
    {
        CancelDrill(); EndResponse(); surface.Release();
        (width, height) = phone.Oriented(w, h);
        surface.TouchPixels = (width, height);
        surface.Redraw();
        player?.Display(w, h);
        if (width == 0) return;
        last = default;
        Follow();
        if (!IsVisible) { Show(); last = default; Follow(); Activate(); surface.Focus(); tracker.Start(); }
    }
    void Follow()
    {
        if (ending || width == 0) return;
        if (!GetClientRect(video, out var r) || IsIconic(owner)) { if (Busy) surface.Release(); return; }
        XY p = new();
        if (!ClientToScreen(video, ref p)) { if (Busy || surface.Locked) surface.Release(); return; }
        int w = r.R, h = r.B;
        if (w <= 0 || h <= 0) { if (Busy || surface.Locked) surface.Release(); return; }
        if (player == null && !stretch)
        {
            double factor = Math.Min(w / (double)width, h / (double)height);
            int a = (int)Math.Round(width * factor), b = (int)Math.Round(height * factor);
            p.X += (w - a) / 2; p.Y += (h - b) / 2; w = a; h = b;
        }
        if (last.L != p.X || last.T != p.Y || last.R != w || last.B != h)
        {
            last = new() { L = p.X, T = p.Y, R = w, B = h };
            SetWindowPos(handle, 0, p.X, p.Y, w, h, 0x14);
            if (surface.Locked && !Confine()) surface.Release();
        }
        var fg = GetForegroundWindow();
        bool reclaim = fg == owner && (player == null || Mouse.LeftButton != MouseButtonState.Pressed);
        // Only reclaim from our own video window, never from another foreground app.
        if (!reclaim) wasActive = false;
        else if (IsVisible && !wasActive && Activate()) wasActive = surface.Focus();
        if (surface.Locked && fg != handle) surface.Release();
        if (ending) return;
        bool showDetails = detailed && !metricsHidden && !hidden && !surface.Editing && !surface.Typing && fg == handle && response == null;
        if (showDetails || hud.Count > 0) hud.Refresh(surface, showDetails);
        player?.SetMetricsHidden(metricsHidden);
        rail.Indicate(surface.Typing, !surface.LabelsOn, fullscreen, detailed && !metricsHidden && !hidden);
        bool atTop=fullscreen && fg==handle && !surface.Locked && host.IsMouseOver &&
            Mouse.GetPosition(host).Y is >=0 and <=16;
        bool reveal=toolbarIdle.Show(fullscreen,hidden || rail.IsMouseOver || rail.IsKeyboardFocusWithin ||
            surface.Editing || surface.Locked || detailed || surface.Typing,atTop,Environment.TickCount64);
        var visibility = hidden || surface.Locked || surface.Editing || !reveal ? Visibility.Collapsed : Visibility.Visible;
        if (rail.Visibility!=visibility) rail.Visibility=visibility;
        var text = waiting ? "Mất kênh cảm ứng · Đang mở lại…" : DrillPrompt(showDetails) ?? (DateTime.UtcNow < until ? message : surface.Editing ?
            "Sửa · Bấm vị trí rồi gán phím hoặc nút chuột · Gán trùng để ghép điểm" :
            surface.Typing ? "Đang gõ chữ    •    " + TypingShortcut + " để chơi" :
            hidden || metricsHidden ? "" : showDetails && detail != "" ? hud.Display(detail) : surface.FpsGame && surface.Locked ? metrics : metrics + (surface.Suspended ? $"   •   Thả {(surface.Map.Shortcuts?.Suspend is { Length: > 0 } k ? k : "Ctrl")} để lia" : surface.GameMode ? "   •   F1 hiện chuột" : "   •   F1 chơi bằng phím   Ctrl + Shift + A sửa"));
        if (badge.Text != text) badge.Text = text;
        badge.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
    }

    internal bool Busy => surface.Playing || response != null;
    long lastInput;
    internal bool RecentInput
    {
        get { lock (surface.InputGate) return lastInput != 0 && Stopwatch.GetElapsedTime(lastInput).TotalSeconds < 3; }
    }
    // The scheduler owns the quiet period. Include raw motion even when it
    // rounded to the same Android pixel and never reached the socket.
    internal (bool Free, long Input) WifiRest
    {
        get
        {
            lock (surface.InputGate)
                return (!ending && response == null && !surface.ProbeBlocked && motionStart == 0 && tailStart == 0, lastInput);
        }
    }
    internal bool InputIdle => WifiRest is { Free: true } rest &&
        (rest.Input == 0 || Stopwatch.GetElapsedTime(rest.Input).TotalSeconds >= 3);
    internal void Deferred() => Notify("Đang bỏ khung · Nhấn F1 để hiện chuột và nghỉ tay 3 giây, Auto sẽ kiểm tra lại.");
    public void Stats(Live value)
    {
        if (Sharp != null && !ending) rail.SetSharp(Sharp);
        metrics = $"{value.Stats?.Rendered.ToString() ?? "–"} FPS   •   trần {value.Plan.Fps}   •   {value.Size}   •   {value.Plan.Mbps} Mbps";
        if (Sharp?.Comparison is { } study && !hidden && !metricsHidden) metrics += "   •   " + study.Progress;
        detail = detailed && !hidden ? CombatHud.Summary(value) : "";
    }
    internal void ShowHeat(string text) => Notify(text);
    internal void SharpPaused()
    {
        if (Sharp == null || ending) return;
        rail.SetSharp(Sharp);
        Notify(Sharp.Label);
    }
    void Notify(string value) { message = value; until = DateTime.UtcNow.AddSeconds(4); }
    string TypingShortcut => surface.Map.SwitchKey switch
    {
        "Oem3" => "`",
        "Mouse1" => "Chuột trái",
        "Mouse2" => "Chuột phải",
        "Mouse3" => "Chuột giữa",
        "" => surface.Engine.Uses("F4") ? "Ctrl + Shift + T" : "F4",
        var key => key
    };
    bool resumeGame;
    void ToggleTyping()
    {
        bool playing = surface.GameMode;
        surface.ToggleTyping();
        surface.Focus();
        until = DateTime.MinValue;
        if (surface.Typing) { resumeGame = playing; return; }
        // A chat message opened while playing ends back in the game.
        if (resumeGame && HasInputFocus) ToggleGame();
        else Notify("Đã tắt gõ chữ · Nhấn F1 để chơi.");
        resumeGame = false;
    }
    void ToggleHud()
    {
        // The cursor shows no labels, so there it only toggles the toolbar and numbers.
        bool show = surface.GameMode ? !surface.LabelsOn : hidden;
        hidden = !show;
        if (surface.GameMode) { surface.Labels = show; surface.Redraw(); }
        until = DateTime.MinValue;
    }
    void Shortcut(object sender, KeyEventArgs e)
    {
        if (!surface.Editing && !surface.Typing && e.Key == Key.G && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            if (!e.IsRepeat) ToggleDrill();
            e.Handled = true; return;
        }
        if (!surface.Editing && !surface.Typing && e.Key == Key.P && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            if (!e.IsRepeat) ToggleDetails();
            e.Handled = true; return;
        }
        if (e.Key == Key.L && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift))
        {
            if (!e.IsRepeat) ToggleResponse();
            e.Handled = true; return;
        }
        if (response != null && e.Key == Key.Escape) { EndResponse("Đã hủy đo."); e.Handled = true; return; }
        if (!surface.Editing && e.Key is Key.F2 or Key.F3 && surface.Map.GameFunctions && surface.Engine.Uses(e.Key.ToString())) return;
        if (e.Key is Key.F1 or Key.F2 or Key.F3 or Key.F11) EndResponse();
        string toggle = surface.Map.SwitchKey;
        if (!surface.Editing && (e.Key == Key.T && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)
            || Keyboard.Modifiers == ModifierKeys.None && (toggle.Length == 0 ?
                e.Key == Key.F4 && !surface.Engine.Uses("F4") : toggle == e.Key.ToString() || toggle == "Oem3" && e.Key == Key.Oem3)))
        {
            e.Handled = true; if (!e.IsRepeat) ToggleTyping(); return;
        }
        if (!surface.Editing && !surface.Typing && HasInputFocus && surface.Map.Shortcuts?.Toggle is { Length: > 0 } hotkey
            && e.Key.ToString()==hotkey && (Keyboard.Modifiers & (ModifierKeys.Control | ModifierKeys.Alt | ModifierKeys.Windows)) == 0)
        {
            if (!e.IsRepeat) { EndResponse(); ToggleGame(); }
            e.Handled = true;
            return;
        }
        if (e.IsRepeat) return;
        if (EditorChord(e)) { TogglePanel(); e.Handled = true; return; }
        if (e.Key == Key.Q && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) { NextProfile(); e.Handled = true; return; }
        switch (e.Key)
        {
            case Key.F1: ToggleGame(); break;
            case Key.F2: TogglePanel(); break;
            case Key.H when Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift):
            case Key.F3: ToggleHud(); break;
            case Key.F11: Full(); break;
            case Key.Escape:
                if (surface.Editing) { if (!surface.CancelPlacement()) ClosePanel(false); }
                else if (surface.CancelMacros()) Notify("Đã dừng macro.");
                else if (surface.Typing) ToggleTyping();
                else if (surface.GameMode) surface.Release();
                else if (fullscreen) Full();
                else if (HasInputFocus) link.Queue(ControlMessages.Press(4));
                break;
            default: return;
        }
        e.Handled = true;
    }
    void PlaceTools()
    {
        if (player != null && !player.Fullscreen)
        {
            host.Children.Remove(rail);
            rail.Margin = new Thickness(0);
            player.ToolSlot.Child = rail;
        }
        else
        {
            if (player != null) player.ToolSlot.Child = null;
            rail.Margin = new Thickness(8, 6, 8, 0);
            host.Children.Add(rail);
        }
    }

    void Full()
    {
        if (player != null)
        {
            player.ToggleFullscreen();
            fullscreen = player.Fullscreen;
            PlaceTools();
            Follow();
            return;
        }
        RectI bounds;
        if (!fullscreen)
        {
            Monitor m = new() { Size = Marshal.SizeOf<Monitor>() };
            if (!GetMonitorInfoW(MonitorFromWindow(video, 2), ref m) || !GetWindowRect(video, out original)) return;
            bounds = m.Bounds;
            style = GetWindowLongW(video, -16);
            SetWindowLongW(video, -16, style & ~0x00CF0000);
        }
        else { bounds = original; SetWindowLongW(video, -16, style); }
        SetWindowPos(video, 0, bounds.L, bounds.T, bounds.R - bounds.L, bounds.B - bounds.T, 0x34);
        fullscreen = !fullscreen;
        Follow();
    }
    internal void ReleaseInput() => surface.Release();
    public void Finish()
    {
        if (ending) return;
        ending = true;
        DropPointer();
        EndResponse(); ClosePanel(false);
        tracker.Stop();
        surface.Release();
        if (player != null) player.LayoutReady -= Follow;
        else if (fullscreen) Full();
        Close();
    }
}
