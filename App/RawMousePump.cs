using BDuong;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BDuongStacks;

// One foreground-only raw mouse target per active independent F1 lock.
// A message-only STATIC owns its queue on a background thread. No keyboard, hooks or INPUTSINK.
internal sealed class RawMousePump : IDisposable
{
    [StructLayout(LayoutKind.Sequential)]
    struct Msg { public nint Window; public uint Id; public nuint Param; public nint Data; public uint Time; public int X, Y; public uint Private; }
    [DllImport("user32", CharSet = CharSet.Unicode)]
    static extern nint CreateWindowExW(uint ex, string type, string title, uint style, int x, int y, int width, int height,
        nint parent, nint menu, nint instance, nint param);
    [DllImport("user32")] static extern bool DestroyWindow(nint hwnd);
    [DllImport("user32")] static extern bool PostMessageW(nint hwnd, uint msg, nuint w, nint l);
    [DllImport("user32")] static extern int GetMessageW(out Msg msg, nint window, uint first, uint last);
    [DllImport("user32")] static extern nint DispatchMessageW(in Msg msg);
    [DllImport("user32")] static extern uint GetRawInputData(nint raw, uint command, [Out] byte[] data, ref uint size, uint header);
    [DllImport("user32")] static extern uint GetRawInputBuffer([Out] byte[] data, ref uint size, uint header);

    readonly TaskCompletionSource<nint> ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    internal readonly record struct Delta(int X, int Y, long At, int Batch = 0);
    internal delegate void Receiver(RawMousePump source, ReadOnlySpan<Delta> reports);
    readonly Receiver receive;
    volatile bool closing, single;
    public RawMousePump(Receiver receive)
    {
        this.receive = receive;
        new Thread(Run) { IsBackground = true, Name = "BDuong raw mouse" }.Start();
    }
    // The standby window is never registered for input. If it isn't ready yet
    // the caller uses the foreground window for this lock, without blocking.
    public bool Available => !closing && ready.Task.IsCompletedSuccessfully && ready.Task.Result != 0;
    public nint Take(bool singleDevice)
    {
        single = singleDevice;
        return Available ? ready.Task.Result : 0;
    }
    void Run()
    {
        nint hwnd = CreateWindowExW(0, "STATIC", "", 0, 0, 0, 0, 0, -3, 0, 0, 0);
        ready.SetResult(hwnd);
        if (hwnd == 0) return;
        try
        {
            byte[] first = new byte[64], buffer = new byte[48 * 64];
            Span<Delta> reports = stackalloc Delta[65];
            while (!closing && GetMessageW(out var msg, 0, 0, 0) > 0)
            {
                if (!closing && msg.Window == hwnd && msg.Id == 0xff && msg.Param == 0)
                {
                    uint size = (uint)first.Length;
                    uint bytes = GetRawInputData(msg.Data, 0x10000003, first, ref size, 24);
                    int count = bytes == 48 && Read(first, out reports[0]) ? 1 : 0;
                    // The current message was removed by GetMessage. Drain at most one
                    // additional batch so shutdown cannot be starved by high polling.
                    size = (uint)buffer.Length;
                    uint records = GetRawInputBuffer(buffer, ref size, 24);
                    if (records is > 0 and <= 64)
                    {
                        // Use one input gate per small burst already in the OS
                        // queue. Never wait for a batch or merge X/Y samples.
                        int offset = 0;
                        for (int i = 0; i < records && !closing && offset <= buffer.Length - 24; i++)
                        {
                            uint length = BitConverter.ToUInt32(buffer, offset + 4);
                            if (length < 24 || length > buffer.Length - offset) break;
                            if (Read(buffer.AsSpan(offset, (int)length), out reports[count])) count++;
                            offset += ((int)length + 7) & ~7;
                        }
                    }
                    // This is one already available OS batch. Preserve each
                    // receipt time for latency and keep input-gate slices small.
                    for (int i=0;i<count;i++) reports[i]=reports[i] with { Batch=i==0 ? count : -1 };
                    for (int i=0;!closing && i<count;i+=8)
                        receive(this, reports.Slice(i,Math.Min(8,count-i)));
                }
                DispatchMessageW(in msg);
            }
        }
        finally { DestroyWindow(hwnd); }
    }
    readonly MotionSource motion = new();
    bool Read(ReadOnlySpan<byte> packet, out Delta report)
    {
        bool valid = motion.Read(packet, single, out int x, out int y);
        report = valid ? new(x, y, Stopwatch.GetTimestamp()) : default;
        return valid;
    }
    public void Dispose()
    {
        closing = true;
        // Never wait under InputGate for a callback waiting to acquire the same gate.
        if (ready.Task.IsCompletedSuccessfully && ready.Task.Result != 0)
            PostMessageW(ready.Task.Result, 0, 0, 0);
    }
}
