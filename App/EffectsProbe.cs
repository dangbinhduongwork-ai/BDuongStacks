using BDuong;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace BDuongStacks;

// A transparent, non-activating overlay with no touch transport. Both arms use identical controls.
internal sealed class EffectsProbe : Window
{
    [StructLayout(LayoutKind.Sequential)] struct Bounds { public int L, T, R, B; }
    [StructLayout(LayoutKind.Sequential)] struct Position { public int X, Y; }
    [DllImport("user32")] static extern bool GetClientRect(nint hwnd, out Bounds bounds);
    [DllImport("user32")] static extern bool ClientToScreen(nint hwnd, ref Position point);
    [DllImport("user32")] static extern bool IsIconic(nint hwnd);
    [DllImport("user32")] static extern nint GetForegroundWindow();
    [DllImport("user32")] static extern bool SetWindowPos(nint hwnd, nint after, int x, int y, int width, int height, uint flags);

    readonly PlaybackToolbar rail = new(() => { }, () => { }, () => { }, () => { }, () => { }, () => { }, () => { }, () => { });
    readonly PlaybackBadge phase = new();
    readonly nint video, handle;
    readonly Bounds original;
    WaterFace? previous;
    int index;

    EffectsProbe(nint owner)
    {
        video = owner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = ShowActivated = Focusable = IsHitTestVisible = false;
        Background = Brushes.Transparent;
        Width = Height = 1;
        Title = "BDuongStacks · Đo chỉ đọc";
        var scene = new Grid();
        var labels = new Surface { Preview = true, Focusable = false, IsHitTestVisible = false };
        labels.Load(new Layout(), false);
        scene.Children.Add(labels);
        scene.Children.Add(phase);
        scene.Children.Add(rail);
        Content = scene;
        handle = new WindowInteropHelper(this) { Owner = owner }.EnsureHandle();
        if (!GetClientRect(video, out original) || original.R < 50 || original.B < 50)
            throw new IOException("Chưa có vùng chiếu.");
    }

    bool Align()
    {
        Position point = new();
        if (!IsVisible || IsIconic(video) || !GetClientRect(video, out var r) || !ClientToScreen(video, ref point)) return false;
        return SetWindowPos(handle, 0, point.X, point.Y, r.R, r.B, 0x14) &&
            r.R == original.R && r.B == original.B && GetForegroundWindow() == video;
    }

    void Animate(bool enabled)
    {
        previous?.Transition(false, false, enabled);
        if (!enabled) { previous = null; return; }
        var b = rail.Actions[index++ % rail.Actions.Count];
        var p = b.TranslatePoint(new Point(b.ActualWidth / 2, b.ActualHeight / 2), rail.Group);
        rail.Group.Move(p, b.ActualHeight, previous != null);
        previous = (WaterFace)b.Template.FindName("Drop", b);
        previous.Transition(false, true, true);
    }

    async Task<EffectPeriod> Measure(int number, bool motion, string serial, Stopwatch time,
        ConcurrentQueue<(double Time, Sample Value)> samples, List<Sample> arm, CancellationToken token)
    {
        phase.Text = $"Đo {number}/4  ·  {(motion ? "Bật" : "Tắt")} chuyển động  ·  Chỉ đọc";
        Animate(false);
        int ticks = 0;
        bool visible = true;
        double start = time.Elapsed.TotalSeconds;
        Task<Latency?>? echo = null;
        while (time.Elapsed.TotalSeconds - start < 8)
        {
            token.ThrowIfCancellationRequested();
            if (!IsVisible) throw new IOException("Đã đóng cửa sổ đo.");
            if (!Align()) visible = false;
            var elapsed = time.Elapsed.TotalSeconds - start;
            if (elapsed >= 2) echo ??= Diagnostics.Echo(serial, token);
            if (motion && elapsed >= ticks * .35) { Animate(true); ticks++; }
            await Task.Delay(80, token);
        }
        double end = time.Elapsed.TotalSeconds;
        // Skip the first two seconds, including the previous rolling scrcpy FPS window.
        var valid = samples.Where(s => s.Time >= start + 2 && s.Time < end).Select(s => s.Value).ToArray();
        arm.AddRange(valid);
        return EffectPeriod.From(motion, end - start, valid, echo == null ? null : await echo, ticks, visible);
    }

    internal static async Task<EffectsReport> Run(Device device, Phone phone, Options options, CancellationToken cancel)
    {
        if (!Glass.Motion) throw new InvalidOperationException("Windows đang giảm chuyển động. Chọn Đo 15 giây để đo riêng FPS.");
        var readOnly = options with { Record = false, ScreenOff = false, Mapped = false, Uhid = false, Audio = false };
        var plan = Plan.Pick(phone, readOnly.ForTransport(device));
        var args = plan.Arguments(device.Serial, readOnly, null).Where(a => !a.StartsWith("--window-title=")).ToList();
        int buffer=PlayerMode.Pick(options).BufferMs;
        if(buffer>0) args.Add($"--video-buffer={buffer}");
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        limit.CancelAfter(TimeSpan.FromSeconds(55));
        var token = limit.Token;
        var time = Stopwatch.StartNew();
        using var process = Android.Start("scrcpy", [..args, "--no-control", "--no-power-on", "--time-limit=39",
            "--window-title=BDuongStacks · So sánh giọt nước · Giữ cùng cảnh chuyển động"]);
        await using var pc = new PcSampler(process.Id);
        var samples = new ConcurrentQueue<(double, Sample)>();
        var textures = new ConcurrentQueue<string>();
        string? decoder = null;
        void Read(object sender, DataReceivedEventArgs e)
        {
            if (e.Data is not string line) return;
            if (line.Contains("Video decoding:")) Interlocked.Exchange(ref decoder, line.Split(':').Last().Trim());
            if (Sample.Parse(line) is { } fps) samples.Enqueue((time.Elapsed.TotalSeconds, fps));
            var size = Regex.Match(line, @"Texture(?: \([^)]+\))?: (\d+x\d+)");
            if (size.Success) textures.Enqueue(size.Groups[1].Value);
        }
        process.OutputDataReceived += Read;
        process.ErrorDataReceived += Read;
        process.BeginOutputReadLine(); process.BeginErrorReadLine();
        EffectsProbe? test = null;
        try
        {
            while (!process.HasExited && time.Elapsed.TotalSeconds < 12)
            {
                process.Refresh();
                if (!textures.IsEmpty && process.MainWindowHandle != 0) break;
                await Task.Delay(100, token);
            }
            if (process.HasExited || !textures.TryPeek(out var texture) || process.MainWindowHandle == 0)
                throw new IOException("Không khởi động được phép đo.");
            test = new(process.MainWindowHandle);
            test.Show(); test.Align(); test.UpdateLayout();
            await Task.Delay(650, token);
            var periods = new List<EffectPeriod>();
            var on = new List<Sample>(14);
            var off = new List<Sample>(14);
            var begin = time.Elapsed;
            foreach (bool enabled in new[] { false, true, true, false })
            {
                var phase = await test.Measure(periods.Count + 1, enabled, device.Serial, time, samples, enabled ? on : off, token);
                periods.Add(phase with { Pc = pc.Mean(5) });
                if (process.HasExited || textures.Any(t => t != texture))
                    throw new IOException("Phiên chiếu kết thúc hoặc thay đổi độ phân giải giữa các lượt.");
            }
            string model = device.Model == device.Serial ? "Android" : device.Model;
            return new(model, texture, plan.Codec, plan.Fps, (time.Elapsed - begin).TotalSeconds, periods.ToArray())
            {
                Environment = MeasurementContext.From(phone, plan, device), BufferMs = buffer,
                Decoder = Volatile.Read(ref decoder),
                P10On = PlaybackStats.Calculate(on, null, null)?.P10Fps,
                P10Off = PlaybackStats.Calculate(off, null, null)?.P10Fps
            };
        }
        finally
        {
            limit.Cancel();
            if (test?.IsVisible == true) test.Close();
            await Android.Stop(process);
        }
    }
}
