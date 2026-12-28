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
    [DllImport("user32")] static extern bool GetCursorPos(out XY point);
    [DllImport("user32")] static extern bool SetCursorPos(int x, int y);
    XY? fireCursor;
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
    readonly TouchLink link;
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
    TouchEngine? setupOwner;
    MouseSetup? cachedSetup;
    internal WifiAim? WirelessAim;
    internal void MonitorRate(InputHealth sample, int rendered, double temperature, int skipped=0,
        Latency? queue=null, bool pressure=false)
    {
        if (surface.Locked && WirelessAim?.Observe(sample,new(rendered,skipped),temperature,queue,pressure)==true)
            Notify("Wi-Fi · 240 Hz chưa có lợi thế. Trở lại 120 Hz khi khóa chuột lần sau.");
        if (surface.Locked && requested != null && decision is { Learned: true } learned &&
            !rejected.Contains(requested) && rateWatch.Observe(learned, sample, videoRate, rendered, temperature))
        {
            rejected.Add(requested);
            Notify("Nhịp Auto không còn ổn định. Trở về mức gốc khi khóa F1 lần sau.");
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
    void ToggleMeasuredLook()
    {
        lock (surface.InputGate) ToggleFocused();
    }
    void ToggleFocused()
    {
        if (surface.Locked && !surface.FireLocked && !surface.Suspended && HasInputFocus && turn != null && setup != null)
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
        surface.ToggleLook();
    }
    long previousRaw, activeTicks, rawIntervals;
    long lastDispatch, dispatchTicks, intervals;
    int DispatchHz => intervals < 100 || dispatchTicks <= 0 ? 0 :
        (int)Math.Min(100000, Math.Round(intervals * (double)Stopwatch.Frequency / dispatchTicks));
    int PacketHz => rawIntervals < 100 || activeTicks <= 0 ? 0 :
        (int)Math.Min(100000, Math.Round(rawIntervals * (double)Stopwatch.Frequency / activeTicks));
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
        if (prefs.Options.MinimalHud)
        {
            hidden = true;
            surface.Labels = false;
            surface.Redraw();
        }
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
        surface.Send += c =>
        {
            if (width <= 0 || !contacts.Accept(c, batching || HasInputFocus, width, height)) return;
            if (c.Action == 0 && response is { State: ProbeState.Ready or ProbeState.Settling })
                response.Press(responseWatch.Elapsed.TotalMilliseconds);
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
        tracker.Tick += (_, _) => Follow();
        Closing += (_, e) => { if (!ending) { e.Cancel = true; Dispatcher.BeginInvoke(() => RequestStop?.Invoke()); } };
        Closed += (_, _) =>
        {
            standby?.Dispose(); standby = null;
            tracker.Stop();
            EndResponse();
            surface.Release();
            if (player?.ToolSlot.Child == rail) player.ToolSlot.Child = null;
        };
        Notify("F1 khóa chuột  ·  Ctrl + Shift + A sửa phím  ·  Ctrl + Shift + H ẩn HUD  ·  Ctrl + Shift + T gõ chữ");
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
        rail.Indicate(surface.Typing, !surface.Labels, fullscreen, detailed && !metricsHidden && !hidden);
        bool atTop=fullscreen && fg==handle && !surface.Locked && host.IsMouseOver &&
            Mouse.GetPosition(host).Y is >=0 and <=16;
        bool reveal=toolbarIdle.Show(fullscreen,hidden || rail.IsMouseOver || rail.IsKeyboardFocusWithin ||
            surface.Editing || surface.Locked || detailed || surface.Typing,atTop,Environment.TickCount64);
        var visibility = hidden || surface.Locked || surface.Editing || !reveal ? Visibility.Collapsed : Visibility.Visible;
        if (rail.Visibility!=visibility) rail.Visibility=visibility;
        var text = DrillPrompt(showDetails) ?? (DateTime.UtcNow < until ? message : surface.Editing ?
            "Sửa · Bấm vị trí rồi gán phím hoặc nút chuột · Gán trùng để ghép điểm" :
            surface.Typing ? "Đang gõ chữ    •    " + TypingShortcut + " để chơi" :
            hidden || metricsHidden ? "" : showDetails && detail != "" ? hud.Display(detail) : surface.FpsGame && surface.Locked ? metrics : metrics + (surface.Suspended ? $"   •   Thả {(surface.Map.Shortcuts?.Suspend is { Length: > 0 } k ? k : "Ctrl")} để lia" : surface.Locked ? "   •   F1 mở chuột" : "   •   F1 khóa chuột   Ctrl + Shift + A sửa"));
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
    internal void Deferred() => Notify("Đang bỏ khung · Auto kiểm tra lại sau khi nhả điều khiển và mở khóa chuột 3 giây.");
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
    void ToggleTyping()
    {
        surface.ToggleTyping();
        surface.Focus();
        until = DateTime.MinValue;
        if (!surface.Typing) Notify("Đã bật lại bộ phím.");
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
            if (!e.IsRepeat) { EndResponse(); ToggleMeasuredLook(); }
            e.Handled = true;
            return;
        }
        if (e.IsRepeat) return;
        if (EditorChord(e)) { TogglePanel(); e.Handled = true; return; }
        if (e.Key == Key.Q && Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift)) { NextProfile(); e.Handled = true; return; }
        switch (e.Key)
        {
            case Key.F1: ToggleMeasuredLook(); break;
            case Key.F2: TogglePanel(); break;
            case Key.H when Keyboard.Modifiers == (ModifierKeys.Control | ModifierKeys.Shift):
            case Key.F3: hidden = !hidden; surface.Labels = !hidden; surface.Redraw(); until = DateTime.MinValue; break;
            case Key.F11: Full(); break;
            case Key.Escape:
                if (surface.Editing) { if (!surface.CancelPlacement()) ClosePanel(false); }
                else if (surface.CancelMacros()) Notify("Đã dừng macro.");
                else if (surface.Typing) ToggleTyping();
                else if (surface.Locked || surface.Suspended) surface.Release();
                else if (fullscreen) Full();
                else if (HasInputFocus) link.Queue(ControlMessages.Press(4));
                break;
            default: return;
        }
        e.Handled = true;
    }
    internal string FocusOwner => GetForegroundWindow() switch { 0 => "none", var fg when fg == owner => "video", var fg when fg == handle => "controls", _ => "other" };
    internal bool HasInputFocus => !ending && IsActive && surface.IsKeyboardFocused && GetForegroundWindow() == handle;

    bool Confine()
    {
        if (!HasInputFocus || last.R < 2 || last.B < 2) return false;
        int x = last.L + last.R / 2, y = last.T + last.B / 2;
        RectI center = new() { L = x, R = x + 1, T = y, B = y + 1 };
        if (!ClipCursor(ref center)) return false;
        return clipped = true;
    }
    void Lock()
    {
        bool on = surface.Locked;
        clock?.Dispose(); clock = null;
        worker?.Dispose(); worker = null;
        rawPump?.Dispose(); rawPump = null;
        motionSource.Reset();
        lockedSince = Environment.TickCount64;
        lastInput = Stopwatch.GetTimestamp();
        turn = null;
        lastDispatch = previousRaw = 0;
        frames.Clear(); motionStart = tailStart = 0; burst = 0;
        if (clipped) { Unclip(0); clipped = false; }
        if (!on)
        {
            UnregisterMouse();
            if (fireCursor is { } saved && surface.FireLocked && HasInputFocus)
                SetCursorPos(saved.X, saved.Y);
            fireCursor = null;
        }
        if (on)
        {
            fireCursor = surface.FireLocked && GetCursorPos(out var origin) ? origin : null;
            var config = surface.Map.Fps;
            int rate = config.ResolveHz(videoRate);
            if (setupOwner != surface.Engine || cachedSetup == null || !surface.FireLocked)
            {
                setupOwner = surface.Engine;
                cachedSetup = MouseSetup.From(surface.Map);
            }
            var current = cachedSetup;
            requested = current;
            decision = config.LookHz == 0 && (config.LearnRate || SmartRate) && SelectRate != null && !rejected.Contains(current)
                ? SelectRate(current, rate, config.LearnWorker || SmartRate) : new(rate, config.Worker, null, null);
            if (WirelessAim!=null)
            {
                if (config.LookHz==0)
                    decision=decision with { Rate=WirelessAim.Select(current,rate,videoRate) };
                else WirelessAim.Reset();
            }
            rate = decision.Rate;
            current = current with { Worker = decision.Worker };
            if (rate != frames.Rate || setup != current)
            {
                setup = current;
                frames = new(rate);
                ResetStudy();
            }
            if (current.Worker && standby is { } pump)
            {
                standby = null;
                var target = pump.Take(config.SingleMouse);
                if (target != 0 && RegisterMouse(target)) rawPump = pump;
                else pump.Dispose();
                Dispatcher.BeginInvoke(DispatcherPriority.Background, PrepareReceiver);
            }
            if ((rawPump != null || RegisterMouse(handle)) && Confine())
            {
                if (!surface.FireLocked) { surface.LastTurn = null; turn = new(); }
                modified = surface.Engine.ModifiedLook;
                clippedAtLock = surface.Engine.ClippedSweeps;
                if (current.Worker && rawPump == null) worker = new(frames);
                clock = new(frames.Rate, Dispatcher, current.Worker ? FlushIndependent : FlushLook,
                    () => motionStart != 0 || frames.HasTail, current.Worker ? surface.InputGate : null)
                { OnDispatch = MeasureUi };
                if (decision.Learned) Notify("Auto theo lịch sử game · " + decision.Label);
                else if (WirelessAim!=null && config.LookHz==0 && rate==240) Notify("Wi-Fi · đang so độ trễ PC ở 240 Hz.");
            }
            else { surface.Release(); Notify("Không khóa được chuột. Bấm vào khung hình rồi thử lại."); }
        }
        surface.Redraw();
    }
    // A single dispatch can start ten contacts or move the stick from its center.
    // Send them in one write immediately, without waiting for a mouse frame.
    internal readonly TimingWindow KeyTime = new(), MouseTime = new();
    long motionStart, tailStart, late, ticks;
    int peakBurst, burst;
    long initialReduced, initialClipped, initialResets;
    readonly TimingWindow uiTime = new();
    internal InputHealth InputStats()
    {
        var totals = link.Totals();
        // Session publication runs on the dispatcher. Sort the bounded timing
        // windows before taking the gate shared with the raw mouse worker.
        var ui = uiTime.Snapshot();
        var write = link.WriteTime.Snapshot();
        var path = link.RawToWrite.Snapshot();
        lock (surface.InputGate)
            return new(ui, write, path, frames.Rate, peakBurst, late, ticks)
            {
                Session = totals, CameraResets = Math.Max(0, surface.Engine.CameraResets - initialResets),
                ReducedMoves = Math.Max(0, link.ReducedMoves - initialReduced),
                ClippedSweeps = Math.Max(0, surface.Engine.ClippedSweeps - initialClipped),
                Setup = setup, PacketHz = PacketHz, DispatchHz = DispatchHz
            };
    }
    internal void ResetStudy()
    {
        lock (surface.InputGate) ResetStudyLocked();
    }
    void ResetStudyLocked()
    {
        rateWatch.Reset();
        initialReduced = link.ReducedMoves;
        initialResets = surface.Engine.CameraResets;
        initialClipped = surface.Engine.ClippedSweeps;
        uiTime.Reset(); ticks = late = peakBurst = 0;
        MouseTime.Reset(); link.RawToWrite.Reset();
        activeTicks = rawIntervals = previousRaw = 0;
        lastDispatch = dispatchTicks = intervals = 0;
    }
    void MeasureUi(double ms)
    {
        long now = Stopwatch.GetTimestamp();
        if (lastDispatch > 0 && now > lastDispatch && now - lastDispatch <= 3 * Stopwatch.Frequency / frames.Rate)
        {
            intervals++;
            dispatchTicks += now - lastDispatch;
        }
        lastDispatch = now;
        uiTime.Observe(ms);
        ticks++;
        if (InputHealth.Late(ms, frames.Rate)) late++;
    }
    bool DispatchKey(string key, bool down)
    {
        long start = Stopwatch.GetTimestamp();
        lock (surface.InputGate) return CommitKey(key, down, start);
    }
    bool CommitKey(string key, bool down, long start)
    {
        lastInput = start;
        if (!HasInputFocus)
        {
            // Key(false) can arm a tap-on-release. Losing focus cancels the whole gesture.
            surface.Release();
            return false;
        }
        batching = true; batchLength = 0;
        long motion = 0;
        bool sentEdge;
        var engine = surface.Engine;
        bool direction = engine.Uses("WASD") && surface.Map.Pad.Contains(key);
        InputContext context = direction ? InputContext.Steer : InputContext.None;
        try
        {
            // Drain pre-click movement in the SAME write. WASD never forces an extra camera tick.
            if ((motionStart != 0 || frames.HasTail) && surface.Locked &&
                !direction)
                motion = DrainLook();
            if (motion != 0) exercise?.Observe(true, link.TouchBacklog);
            bool combat = engine.Combat;
            if (motion != 0 && combat) context |= InputContext.MovingShot;
            if (motion != 0 && engine.ScopedCombat) context |= InputContext.ScopedShot;
            bool fire = engine.HoldingFire(key);
            int before = batchLength;
            engine.Key(key, down);
            exercise?.Observe();
            sentEdge = batchLength > before;
            if (fire || engine.HoldingFire(key)) context |= InputContext.Fire;
            if (combat || engine.Combat) context |= InputContext.Combat;
            modified = surface.Engine.ModifiedLook;
            if (down && key == surface.Map.Fps.DpiKey)
                Notify($"Bù DPI · {surface.Engine.EffectiveDpi}");
        }
        finally { batching = false; }
        SendBatch(motion, sentEdge ? start : 0, down ? SessionLatency.Button(key) : SessionLatency.Lift(key), context);
        long queued = Stopwatch.GetTimestamp();
        KeyTime.Observe(Stopwatch.GetElapsedTime(start, queued).TotalMilliseconds);
        if (motion != 0) MouseTime.Observe(Stopwatch.GetElapsedTime(motion, queued).TotalMilliseconds);
        return true;
    }
    void SendBatch(long raw = 0, long press = 0, InputPath path = default, InputContext? context = null)
    {
        if (batchLength > 0)
        {
            var flags = context ?? (raw != 0 && surface.Engine.Combat ? InputContext.MovingShot : InputContext.None);
            if (context == null && raw != 0 && surface.Engine.ScopedCombat) flags |= InputContext.ScopedShot;
            link.QueueContacts(batch.AsSpan(0, batchLength), width, height, raw, press, path, flags);
        }
        batchLength = 0;
    }
    // The pointer, active swipes and macro transitions share one tick. Check foreground
    // before advancing any of them. Release outside the batch when focus has changed.
    void DispatchFrame()
    {
        lock (surface.InputGate) CommitFrame();
    }
    void CommitFrame()
    {
        if (!HasInputFocus) { surface.Release(); return; }
        batching = true; batchLength = 0;
        try { surface.AdvanceFrame(); }
        finally { batching = false; }
        SendBatch();
    }
    long DrainLook(bool smooth = false)
    {
        long start = tailStart != 0 ? tailStart : motionStart;
        long current = motionStart;
        peakBurst = Math.Max(peakBurst, burst);
        burst = 0;
        motionStart = tailStart = 0;
        worker?.Synchronize();
        frames.Flush(surface.Engine, smooth ? surface.Map.Fps.Filter() : 0,
            surface.Map.Fps.CompactLook && link.TouchBacklog);
        if (frames.HasTail)
        {
            tailStart = current;
            if (clock?.Schedule() != true) { frames.Clear(); motionStart = tailStart = 0; }
        }
        return batchLength > 0 ? start : 0;
    }
    internal long IndependentTicks { get; private set; }
    // Called under InputGate on a timer thread. Only plain engine data and the
    // socket queue are used here. The UI closes this gate on keyboard focus loss.
    void FlushIndependent()
    {
        if (!surface.Locked || ending || GetForegroundWindow() != handle)
        {
            worker?.Synchronize();
            frames.Clear(); burst = 0; motionStart = tailStart = 0;
            return;
        }
        IndependentTicks++;
        CommitLook();
    }
    void FlushLook()
    {
        if (!surface.Locked || !HasInputFocus) { surface.Release(); return; }
        CommitLook();
    }
    void CommitLook()
    {
        batching = true; batchLength = 0;
        long start;
        try { start = DrainLook(true); }
        finally { batching = false; }
        SendBatch(start);
        if (start != 0) exercise?.Observe(true, link.TouchBacklog);
        if (start != 0) MouseTime.Observe(Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }
    nint Raw(nint h, int message, nint w, nint data, ref bool handled)
    {
        // WM_MOUSEACTIVATE can focus the surface before WPF sees MouseDown.
        // Consume the activation click instead of sending it to the game.
        if (message == 0x21 && !IsActive && !surface.Editing && surface.IsMouseOver)
        {
            handled = true;
            return 2; // MA_ACTIVATEANDEAT
        }
        // x64 RAWINPUTHEADER = 24 bytes; RAWMOUSE.lLastX and lLastY are at offsets 12 and 16.
        if (message == 0xff && rawRegistered && rawPump == null && surface.Locked && HasInputFocus)
        {
            uint n = (uint)rawData.Length;
            long nowMs = Environment.TickCount64;
            if (!MotionSource.Current(GetMessageTime(), unchecked((int)nowMs), nowMs - lockedSince)) return 0;
            uint got = GetRawInputData(data, 0x10000003, rawData, ref n, 24);
            if (got == 48 && motionSource.Read(rawData, surface.Map.Fps.SingleMouse, out int dx, out int dy)) AccumulateMotion(dx, dy);
        }
        return 0;
    }
    void ReceiveIndependent(RawMousePump source, ReadOnlySpan<RawMousePump.Delta> reports)
    {
        lock (surface.InputGate)
        {
            if (!rawRegistered || source != rawPump || ending || !surface.Locked || GetForegroundWindow() != handle) return;
            foreach (var report in reports) AppendMotion(report.X, report.Y, report.At, true);
        }
    }
    internal void RelativeMotion(int dx, int dy)
    {
        if (surface.Locked && HasInputFocus) AccumulateMotion(dx, dy);
    }
    void AccumulateMotion(int dx, int dy)
    {
        if (dx == 0 && dy == 0) return;
        long now = Stopwatch.GetTimestamp();
        lock (surface.InputGate) AppendMotion(dx, dy, now);
    }
    void AppendMotion(int dx, int dy, long now, bool independent = false)
    {
        lastInput = now;
        burst++;
        turn?.Add(dx, dy, modified);
        if (previousRaw > 0 && now > previousRaw && now - previousRaw <= Stopwatch.Frequency / 40)
        {
            rawIntervals++;
            activeTicks += now - previousRaw;
        }
        previousRaw = now;
        if (worker != null) worker.Add(dx, dy, surface.Map.Aim, now, surface.Engine.EffectiveDpi, surface.Map.Fps.Feel);
        else frames.AddTimed(dx, dy, surface.Map.Aim, now, surface.Engine.EffectiveDpi, surface.Map.Fps.Feel);
        if (motionStart != 0) return;
        motionStart = now;
        if (clock?.Schedule(independent && surface.Map.Fps.DispatchOnDue()) != true)
        {
            var failed = clock;
            long priorLock = lockedSince;
            void Cancel()
            {
                if (clock != failed || lockedSince != priorLock) return;
                surface.Release(); Notify("Không khởi động được bộ đếm nhịp chuột.");
            }
            if (Dispatcher.CheckAccess()) Cancel();
            else Dispatcher.BeginInvoke(Cancel);
        }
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
    public void Finish()
    {
        if (ending) return;
        ending = true;
        EndResponse(); ClosePanel(false);
        tracker.Stop();
        surface.Release();
        if (player != null) player.LayoutReady -= Follow;
        else if (fullscreen) Full();
        Close();
    }
}
