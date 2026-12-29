using BDuong;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;

namespace BDuongStacks;

internal static class Diagnostics
{
    // One raw ADB stream. No process startup or shell command parsing in each timed sample.
    internal static async Task<Latency?> Echo(string serial, CancellationToken token, int count = 31,
        Func<bool>? interrupted = null)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(9));
        using var p = Android.Start("adb", ["-s", serial, "shell", "-T", "cat"], input: true);
        p.BeginErrorReadLine();
        List<double> milliseconds = [];
        try
        {
            byte[] data = new byte[32], response = new byte[32];
            for (int i = 0; i < count + 3; i++)
            {
                if (interrupted?.Invoke() == true) return null;
                data[0] = (byte)i;
                var start = Stopwatch.GetTimestamp();
                await p.StandardInput.BaseStream.WriteAsync(data, timeout.Token).ConfigureAwait(false);
                await p.StandardInput.BaseStream.FlushAsync(timeout.Token).ConfigureAwait(false);
                await p.StandardOutput.BaseStream.ReadExactlyAsync(response, timeout.Token).ConfigureAwait(false);
                var elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                if (!data.AsSpan().SequenceEqual(response)) return null;
                if (i >= 3) milliseconds.Add(elapsed);
                await Task.Delay(40, timeout.Token).ConfigureAwait(false);
            }
            return interrupted?.Invoke() == true ? null : Latency.Measure(milliseconds);
        }
        catch (Exception e) when (e is IOException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
        finally
        {
            try { if (!p.HasExited) p.Kill(); } catch (InvalidOperationException) { }
        }
    }

    public static bool IsUsb(Device d) => d.Online && d.UsbCandidate;

    public static async Task<bool> PhysicalPhone(Device d, CancellationToken token, bool allowWifi = false)
    {
        if (!(IsUsb(d) || allowWifi && d.Online && d.Wireless) || File.Exists(Android.Tool("fixture-only")) || d.Serial == "fixture-device") return false;
        foreach (string prop in new[] { "ro.kernel.qemu", "ro.boot.qemu" })
            if (await Android.Adb(token, "-s", d.Serial, "shell", "getprop", prop) == "1") return false;
        var hw = await Android.Adb(token, "-s", d.Serial, "shell", "getprop", "ro.hardware");
        return hw.Length > 0 && hw is not ("ranchu" or "goldfish" or "vbox86" or "cuttlefish");
    }

    internal static async Task<string[]> Encoders(Device device, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(12));
        using var list = Android.Start("scrcpy", [$"--serial={device.Serial}", "--no-control", "--no-power-on", "--list-encoders"]);
        var stdout = list.StandardOutput.ReadToEndAsync();
        var stderr = list.StandardError.ReadToEndAsync();
        try
        {
            await list.WaitForExitAsync(limit.Token);
            return list.ExitCode == 0 ? Benchmark.Encoders(await stdout + "\n" + await stderr) : [];
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { return []; }
        finally { if (!list.HasExited) await Android.Stop(list); }
    }

    public static async Task<Benchmark> Run(Device device, Phone phone, Options options, CancellationToken token,
        VideoTrial? trial = null, Action<WindowCadence?>? cadence = null, SharpControl? sharp = null, int viewport=0)
    {
        var o = options with { Record = false, ScreenOff = false, Audio = false, Mapped = false, Uhid = false };
        var plan = Plan.Pick(phone, o.ForTransport(device));
        var args = plan.Arguments(device.Serial, o, null).Where(a => !a.StartsWith("--window-title=")).ToList();
        int buffer=trial?.Buffer ?? PlayerMode.Pick(options).BufferMs;
        if (trial==null && buffer>0) args.Add($"--video-buffer={buffer}");
        if (trial != null)
        {
            if (trial.Buffer is not (0 or 4 or 8 or 16) || trial.Codec != plan.Codec || trial.Hardware != plan.Hardware)
                throw new ArgumentException(nameof(trial));
            args.Add("--render-driver=direct3d11");
            if (sharp!=null && viewport!=0)
            {
                args.Add($"--window-width={viewport >>> 16}");
                args.Add($"--window-height={viewport & 65535}");
            }
            args.Add($"--video-buffer={trial.Buffer}");
        }
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(40));
        if (sharp != null && trial is not { Hardware: true }) throw new ArgumentException(nameof(sharp));
        string title = sharp == null ? "" : sharp.Enabled ? "GPU Super Sharp · " : "Hình gốc · ";
        bool fixture = File.Exists(Android.Tool("fixture-only"));
        using var video = Android.Start(sharp == null ? "scrcpy" : "BDSharp", [..args, "--no-control", "--no-power-on", "--time-limit=15",
            "--window-title=BDuongStacks · " + title + (trial?.Label ?? "Đo FPS trong 15 giây")], sharpMap: sharp?.Name, adapter: options.SharpAdapter);
        await using var pc = new PcSampler(video.Id);
        var watch = Stopwatch.StartNew();
        var streaming = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var records = new System.Collections.Concurrent.ConcurrentQueue<(TimeSpan At, string Line)>();
        void Read(object sender, DataReceivedEventArgs e)
        {
            if (e.Data is string line && (line.Contains("Texture") || line.Contains(" fps") || line.Contains("Video decoding:")))
            {
                records.Enqueue((watch.Elapsed, line));
                if (line.Contains("Texture")) streaming.TrySetResult(true);
            }
            else if (fixture && e.Data is { } diagnostic &&
                (diagnostic.StartsWith("ERROR:") || diagnostic.StartsWith("WARN:") || diagnostic.Contains("Time limit reached")))
                Console.WriteLine("Fixture player · " + diagnostic);
        }
        video.OutputDataReceived += Read;
        video.ErrorDataReceived += Read;
        video.BeginOutputReadLine();
        video.BeginErrorReadLine();
        async Task<Latency?> UnderLoad()
        {
            if (!await streaming.Task.ConfigureAwait(false)) return null;
            await Task.Delay(1000, limit.Token).ConfigureAwait(false);
            return video.HasExited ? null : await Echo(device.Serial, limit.Token).ConfigureAwait(false);
        }
        async Task<WindowCadence?> SampleWindow()
        {
            if (trial == null || !await streaming.Task.ConfigureAwait(false)) return null;
            try
            {
                await Task.Delay(2000, limit.Token).ConfigureAwait(false);
                video.Refresh();
                if (video.HasExited) return null;
                return await WindowPulse.Measure(video.MainWindowHandle, video.Id, TimeSpan.FromSeconds(9), limit.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException or UnauthorizedAccessException
                or System.Runtime.InteropServices.COMException or System.ComponentModel.Win32Exception) { return null; }
        }
        var pulses = SampleWindow();
        var roundTrip = UnderLoad();
        try
        {
            await video.WaitForExitAsync(limit.Token).ConfigureAwait(false);
            watch.Stop();
            if (fixture) Console.WriteLine($"Fixture exit {video.ExitCode} after {watch.Elapsed.TotalSeconds:0.00} s");
            streaming.TrySetResult(false);
            if (cadence != null) cadence(await pulses.ConfigureAwait(false));
            var started = records.FirstOrDefault(r => r.Line.Contains("Texture")).At;
            var lines = records.Select(r => r.Line).ToArray();
            var samples = lines.Select(Sample.Parse).OfType<Sample>().ToArray();
            var sizes = lines.Select(s => Regex.Match(s, @"Texture(?: \([^)]+\))?: (\d+x\d+)"))
                .Where(m => m.Success).Select(m => m.Groups[1].Value).Distinct().ToArray();
            string size = sizes.Length == 0 ? "—" : string.Join(" / ", sizes);
            return Benchmark.From(device, plan, size, watch.Elapsed - started,
                samples, await roundTrip.ConfigureAwait(false), video.ExitCode == 0 && sizes.Length > 0) with
            {
                Pc = pc.Mean(Math.Max(0, (watch.Elapsed - started).TotalSeconds - 1)),
                Environment = MeasurementContext.From(phone, plan, device), BufferMs = buffer,
                Decoder = lines.LastOrDefault(s => s.Contains("Video decoding:"))?.Split(':').Last().Trim()
            };
        }
        finally
        {
            streaming.TrySetCanceled();
            limit.Cancel();
            if (!video.HasExited) await Android.Stop(video).ConfigureAwait(false);
            await ((Task)roundTrip).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
            await ((Task)pulses).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
        }
    }
}
