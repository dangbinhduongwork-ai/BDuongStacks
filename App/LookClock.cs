using System.Diagnostics;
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
    readonly long interval;
    long last;
    bool scheduled, disposed;
    public LookClock(int rate, Dispatcher ui, Action tick)
    {
        this.tick = tick;
        interval = (Stopwatch.Frequency + rate - 1) / rate;
        if (!timer.SafeWaitHandle.IsInvalid)
            registration = ThreadPool.RegisterWaitForSingleObject(timer, (_, _) =>
                ui.BeginInvoke(DispatcherPriority.Input, new Action(Flush)), null, Timeout.Infinite, false);
    }

    public bool Schedule()
    {
        if (scheduled) return true;
        if (registration == null || disposed) return false;
        var remaining = Math.Max(1, last + interval - Stopwatch.GetTimestamp());
        long due = -Math.Max(1, remaining * TimeSpan.TicksPerSecond / Stopwatch.Frequency);
        return scheduled = SetWaitableTimer(timer.SafeWaitHandle, ref due, 0, 0, 0, false);
    }

    void Flush()
    {
        if (disposed) return;
        scheduled = false;
        last = Stopwatch.GetTimestamp();
        tick();
    }

    public void Dispose()
    {
        disposed = true;
        registration?.Unregister(null);
        timer.Dispose();
    }
}
