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
    readonly Action flush;
    bool scheduled, disposed;
    long posted;
    internal Action<double>? OnDispatch { get; init; }
    void Post()
    {
        Volatile.Write(ref posted, Stopwatch.GetTimestamp());
        dispatcher.BeginInvoke(DispatcherPriority.Input, flush);
    }
    public LookClock(int rate, Dispatcher ui, Action tick, Func<bool>? hasWork = null)
    {
        this.tick = tick;
        this.hasWork = hasWork;
        dispatcher = ui;
        flush = Flush;
        cadence = new(rate, Stopwatch.Frequency);
        if (!timer.SafeWaitHandle.IsInvalid)
            registration = ThreadPool.RegisterWaitForSingleObject(timer, (_, _) =>
                Post(), null, Timeout.Infinite, false);
    }

    public bool Schedule()
    {
        if (scheduled) return true;
        if (registration == null || disposed) return false;
        var remaining = cadence.Delay(Stopwatch.GetTimestamp());
        if (remaining == 0)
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
        OnDispatch?.Invoke(Stopwatch.GetElapsedTime(Volatile.Read(ref posted), now).TotalMilliseconds);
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
