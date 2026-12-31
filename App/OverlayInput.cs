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

internal partial class Overlay
{
    internal string FocusOwner => GetForegroundWindow() switch { 0 => "none", var fg when fg == owner => "video", var fg when fg == handle => "controls", _ => "other" };
    internal bool HasInputFocus => !ending && !waiting && IsActive && surface.IsKeyboardFocused && GetForegroundWindow() == handle;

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
    internal JournalTimings JournalTimes => new(uiTime,link.WriteTime,link.RawToWrite,link.QueueDelay);
    internal InputHealth InputStats()
    {
        var totals = link.Totals();
        // Session publication runs on the dispatcher. Sort the bounded timing
        // windows before taking the gate shared with the raw mouse worker.
        var ui = uiTime.Snapshot();
        var write = link.WriteTime.Snapshot();
        var path = link.RawToWrite.Snapshot();
        long observed=0;
        var scoped=link.ScopedWindow?.Snapshot(out observed);
        lock (surface.InputGate)
        {
            var activity=new InputActivity(studyEpoch,rawIntervals,activeTicks,intervals,dispatchTicks);
            return new(ui, write, path, frames.Rate, peakBurst, late, ticks)
            {
                ScopedWindow=scoped, ScopedSamples=observed,
                Session = totals, CurrentScope = link.CurrentScope(), CameraResets = Math.Max(0, surface.Engine.CameraResets - initialResets),
                ReducedMoves = Math.Max(0, link.ReducedMoves - initialReduced),
                ClippedSweeps = Math.Max(0, surface.Engine.ClippedSweeps - initialClipped),
                Setup = setup, Activity=activity, PacketHz=activity.PacketHz, DispatchHz=activity.DispatchHz
            };
        }
    }
    internal void ResetStudy()
    {
        lock (surface.InputGate) ResetStudyLocked();
    }
    void ResetStudyLocked()
    {
        studyEpoch++;
        link.BeginScope();
        rateWatch.Reset();
        initialReduced = link.ReducedMoves;
        initialResets = surface.Engine.CameraResets;
        initialClipped = surface.Engine.ClippedSweeps;
        uiTime.Reset(); ticks = late = peakBurst = 0;
        MouseTime.Reset(); link.RawToWrite.Reset(); link.ScopedWindow?.Reset();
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
            if (!direction && (key is "Mouse1" or "Mouse2" || modified!=engine.ModifiedLook || key==surface.Map.Fps.DpiKey))
                frames.EndGainAdjustment();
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
        if (!surface.Locked || ending || waiting || GetForegroundWindow() != handle)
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
            foreach (var report in reports) AppendMotion(report.X, report.Y, report.At, true,report.Batch);
            if (motionStart != 0 && surface.Map.Fps.DispatchOnDue()) clock?.TryDispatchPending();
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
    void AppendMotion(int dx, int dy, long now, bool independent = false,int batch = 0)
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
        if (worker != null) worker.Add(dx, dy, surface.Map.Aim, now, surface.Engine.EffectiveDpi, surface.Map.Fps.Feel,batch);
        else frames.AddTimed(dx, dy, surface.Map.Aim, now, surface.Engine.EffectiveDpi, surface.Map.Fps.Feel,batch);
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
}
