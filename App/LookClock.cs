using System.Diagnostics;
using BDuong;
using System.Runtime.InteropServices;
using System.Windows.Threading;
using Microsoft.Win32.SafeHandles;

namespace BDuongStacks;

// One high-resolution wakeup per pending frame, none when the mouse is idle.
internal sealed class LookClock : IDisposable
{
    [DllImport("kernel32.dll")]
    static extern SafeWaitHandle CreateWaitableTimerExW(nint attributes, nint name, uint flags, uint access);
    [DllImport("kernel32.dll")]
    static extern bool SetWaitableTimer(SafeWaitHandle timer, ref long due, int period, nint callback, nint arg, bool resume);
    sealed class TimerHandle : WaitHandle
    {
        internal TimerHandle()
        {
            const uint synchronizeAndModify = 0x100002;
            SafeWaitHandle = CreateWaitableTimerExW(0, 0, 2, synchronizeAndModify);
            if (SafeWaitHandle.IsInvalid) SafeWaitHandle = CreateWaitableTimerExW(0, 0, 0, synchronizeAndModify);
        }
    }
    readonly TimerHandle timer = new();
    readonly RegisteredWaitHandle? registration;
    readonly Action tick;
    readonly Func<bool>? hasWork;
    readonly FrameCadence cadence;
    readonly Dispatcher dispatcher;
    // Timer callbacks can consume camera work without invoking WPF. This lock is
    // also taken by the UI before committing a button, changing the map or releasing.
    readonly System.Threading.Lock? directGate;
    long dueAt;
    readonly Action flush;
    bool scheduled, disposed, consumedByRaw;
    long posted;
    internal Action<double>? OnDispatch { get; init; }
    void Post()
    {
        if (directGate != null)
        {
            lock (directGate)
            {
                if (disposed || !scheduled) return;
                if (consumedByRaw)
                {
                    // This callback belongs to a tick already delivered by the
                    // receiver. Only re-arm if new input arrived in the meantime.
                    consumedByRaw = scheduled = false;
                    if (hasWork?.Invoke() == false || Schedule(true)) return;
                }
                Flush();
            }
            return;
        }
        Volatile.Write(ref posted, Stopwatch.GetTimestamp());
        dispatcher.BeginInvoke(DispatcherPriority.Input, flush);
    }
    public LookClock(int rate, Dispatcher ui, Action tick, Func<bool>? hasWork = null, System.Threading.Lock? direct = null)
    {
        directGate = direct;
        this.tick = tick;
        this.hasWork = hasWork;
        dispatcher = ui;
        flush = Flush;
        cadence = new(rate, Stopwatch.Frequency);
        if (!timer.SafeWaitHandle.IsInvalid)
            registration = ThreadPool.RegisterWaitForSingleObject(timer, (_, _) =>
                Post(), null, Timeout.Infinite, false);
    }

    // Called once per already buffered burst, under the same gate as Post.
    // Leave the one-shot timer registered until its callback acknowledges us.
    internal bool TryDispatchPending()
    {
        if (directGate == null || disposed || !scheduled || hasWork?.Invoke() != true) return false;
        long now = Stopwatch.GetTimestamp();
        if (!cadence.TryTick(now)) return false;
        consumedByRaw = true;
        OnDispatch?.Invoke(Stopwatch.GetElapsedTime(dueAt, now).TotalMilliseconds);
        dueAt = now + cadence.Delay(now);
        tick();
        return true;
    }

    public bool Schedule(bool immediate = false)
    {
        if (scheduled) return true;
        if (registration == null || disposed) return false;
        long now = Stopwatch.GetTimestamp();
        var remaining = cadence.Delay(now);
        dueAt = now + remaining;
        // A foreground raw receiver already owns the gate. Avoid an extra
        // timer and ThreadPool hop for an idle, due, unfiltered camera.
        if (immediate && directGate != null && remaining == 0)
        {
            cadence.OnTick(now);
            OnDispatch?.Invoke(Stopwatch.GetElapsedTime(dueAt).TotalMilliseconds);
            tick();
            return true;
        }
        if (remaining == 0 && directGate == null)
        {
            scheduled = true;
            Post();
            return true;
        }
        long due = -Math.Max(1, remaining * TimeSpan.TicksPerSecond / Stopwatch.Frequency);
        return scheduled = SetWaitableTimer(timer.SafeWaitHandle, ref due, 0, 0, 0, false);
    }

    void Flush()
    {
        if (disposed) return;
        scheduled = false;
        // A button edge can consume all queued movement before this wake-up.
        if (hasWork?.Invoke() == false) return;
        long now = Stopwatch.GetTimestamp();
        OnDispatch?.Invoke(Math.Max(0, Stopwatch.GetElapsedTime(directGate == null ? Volatile.Read(ref posted) : dueAt, now).TotalMilliseconds));
        cadence.OnTick(now);
        tick();
    }

    public void Dispose()
    {
        disposed = true;
        registration?.Unregister(null);
        timer.Dispose();
    }
}
