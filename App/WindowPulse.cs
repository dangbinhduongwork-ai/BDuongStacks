using BDuong;
using System.Runtime.InteropServices;
using Windows.Graphics.Capture;
using Windows.Graphics.DirectX;
using Windows.Graphics.DirectX.Direct3D11;
using WinRT;

namespace BDuongStacks;

internal static class WindowPulse
{
    [ComImport, Guid("3628E81B-3CAC-4C60-B7F4-23CE0E0C3356"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IItemFactory
    {
        [PreserveSig] int CreateForWindow(nint hwnd, in Guid iid, out nint result);
    }

    [DllImport("user32")] static extern uint GetWindowThreadProcessId(nint hwnd, out int id);
    [DllImport("user32")] static extern bool IsIconic(nint hwnd);
    [DllImport("d3d11")]
    static extern int D3D11CreateDevice(nint adapter, uint type, nint software, uint flags,
        nint levels, int count, uint version, out nint device, out int level, nint context);
    [DllImport("d3d11")] static extern int CreateDirect3D11DeviceFromDXGIDevice(nint dxgi, out nint device);

    static IDirect3DDevice CreateDevice()
    {
        nint device = 0, dxgi = 0, abi = 0;
        try
        {
            Marshal.ThrowExceptionForHR(D3D11CreateDevice(0, 1, 0, 32, 0, 0, 7, out device, out _, 0));
            var iid = new Guid("54EC77FA-1377-44E6-8C32-88FD5F44C84C");
            Marshal.ThrowExceptionForHR(Marshal.QueryInterface(device, in iid, out dxgi));
            Marshal.ThrowExceptionForHR(CreateDirect3D11DeviceFromDXGIDevice(dxgi, out abi));
            return MarshalInterface<IDirect3DDevice>.FromAbi(abi);
        }
        finally
        {
            if (abi != 0) Marshal.Release(abi);
            if (dxgi != 0) Marshal.Release(dxgi);
            if (device != 0) Marshal.Release(device);
        }
    }

    static GraphicsCaptureItem Open(nint hwnd, int pid)
    {
        if (!GraphicsCaptureSession.IsSupported()) throw new NotSupportedException();
        var factory = GraphicsCaptureItem.As<IItemFactory>();
        if (hwnd == 0 || pid <= 0 || GetWindowThreadProcessId(hwnd, out int owner) == 0 || pid != owner || IsIconic(hwnd))
            throw new InvalidOperationException("Window unavailable");
        Guid iid = new("79C3F95B-31F7-4EC2-A464-632EF5D30760");
        Marshal.ThrowExceptionForHR(factory.CreateForWindow(hwnd, in iid, out var ptr));
        try { return GraphicsCaptureItem.FromAbi(ptr); }
        finally { Marshal.Release(ptr); }
    }

    // Explicit short probe only. Discard each frame as soon as its QPC timestamp is read.
    // Never map, copy, inspect or save the image surface.
    internal static Task<WindowCadence?> Measure(nint hwnd, int pid, TimeSpan duration, CancellationToken token)
        => Task.Run(async () =>
        {
            token.ThrowIfCancellationRequested();
            if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041)) throw new NotSupportedException();
            var item = Open(hwnd, pid);
            var size = item.Size;
            if (size.Width < 2 || size.Height < 2 || (long)size.Width * size.Height > 16_000_000)
                throw new InvalidOperationException();
            using var device = CreateDevice();
            using var pool = Direct3D11CaptureFramePool.CreateFreeThreaded(device,
                DirectXPixelFormat.B8G8R8A8UIntNormalized, 2, size);
            using var capture = pool.CreateCaptureSession(item);
            capture.IsCursorCaptureEnabled = false;
            var samples = new WindowTicks();
            // DWM can include invisible resize borders in item.Size. Compare frame
            // content against the first delivered frame, not the allocation size.
            long observedSize = 0;
            var aborted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            void Receive(Direct3D11CaptureFramePool source, object unused)
            {
                try
                {
                    using var frame = source.TryGetNextFrame();
                    if (frame == null) return;
                    var content = frame.ContentSize;
                    long dimensions = (long)content.Width << 32 | (uint)content.Height;
                    long prior = Interlocked.CompareExchange(ref observedSize, dimensions, 0);
                    if (content.Width < 2 || content.Height < 2 || (prior != 0 && dimensions != prior) || IsIconic(hwnd))
                    { aborted.TrySetResult(); return; }
                    samples.Observe(frame.SystemRelativeTime.Ticks);
                }
                catch (Exception) { aborted.TrySetResult(); }
            }
            void Closed(GraphicsCaptureItem source, object unused) => aborted.TrySetResult();
            item.Closed += Closed;
            pool.FrameArrived += Receive;
            try
            {
                capture.StartCapture();
                await Task.WhenAny(aborted.Task, Task.Delay(duration, token)).ConfigureAwait(false);
                token.ThrowIfCancellationRequested();
                if (aborted.Task.IsCompleted || IsIconic(hwnd) || GetWindowThreadProcessId(hwnd, out int current) == 0 || current != pid)
                    return null;
                return samples.Finish();
            }
            finally
            {
                pool.FrameArrived -= Receive;
                item.Closed -= Closed;
            }
        }, token);
}
