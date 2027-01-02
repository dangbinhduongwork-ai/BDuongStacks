using System.Buffers;
using System.Diagnostics;
using System.IO;
using System.Net.Sockets;
using System.Reflection;
using System.Text;
using System.Threading.Channels;
using BDuong;

namespace BDuongStacks;

internal static class Android
{
    // Never probe a previous install's flat engine or resolve ADB from PATH.
    internal static readonly string Folder = Path.Combine(AppContext.BaseDirectory, "engine",
        typeof(Android).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>()
            .Single(a => a.Key == "EngineDirectory").Value!);
    internal static string Tool(string name) => Path.Combine(Folder, name);
    internal static Process Start(string name, IEnumerable<string> args, bool input = false, string? sharpMap = null, string? adapter = null)
    {
        var psi = new ProcessStartInfo(Tool(name + ".exe"))
        {
            WorkingDirectory = Folder,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = input,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        psi.Environment["ADB"] = Tool("adb.exe");
        if (name == "BDSharp" && sharpMap != null) psi.Environment["BD_SHARP_MAP"] = sharpMap;
        else psi.Environment.Remove("BD_SHARP_MAP");
        psi.Environment.Remove("BD_DXGI_LUID");
        if (name == "BDSharp" && adapter != null &&
            BDuong.GraphicsAdapter.Resolve(GraphicsDevices.List(), adapter) is { } selected)
            psi.Environment["BD_DXGI_LUID"] = selected.Luid;
        psi.Environment["SCRCPY_SERVER_PATH"] = Tool("scrcpy-server");
        // Keep synthetic playback away from the desktop centre where
        // the preceding pointer-lock test releases the system cursor.
        if (name is "scrcpy" or "BDSharp" && File.Exists(Tool("fixture-only")) &&
            !args.Any(a => a.StartsWith("--window-x") || a.StartsWith("--window-y") || a.StartsWith("--list-")))
        {
            psi.ArgumentList.Add("--window-x=24");
            psi.ArgumentList.Add("--window-y=48");
        }
        foreach (var arg in args) psi.ArgumentList.Add(arg);
        return Process.Start(psi) ?? throw new IOException("Không chạy được " + name);
    }

    internal static Task<string> Adb(CancellationToken cancel, params string[] args) => RunAdb(cancel, args, null);

    internal static async Task<bool> PairWifi(string address, string code, CancellationToken token)
    {
        if (!LocalEndpoint.TryParse(address, out var endpoint) || !WifiService.ValidCode(code)) return false;
        // Never expose the short-lived secret in argv or in the connection report.
        var output = await RunAdb(token, ["pair", endpoint], code);
        return output.Contains("Successfully paired to " + endpoint, StringComparison.OrdinalIgnoreCase);
    }

    static async Task<string> RunAdb(CancellationToken cancel, string[] args, string? input)
    {
        cancel.ThrowIfCancellationRequested();
        using var proc = Start("adb", args, input != null);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var output = proc.StandardOutput.ReadToEndAsync();
        var err = proc.StandardError.ReadToEndAsync();
        try
        {
            if (input != null)
            {
                proc.StandardInput.NewLine = "\n";
                await proc.StandardInput.WriteLineAsync(input.AsMemory(), timeout.Token);
                proc.StandardInput.Close();
            }
            await proc.WaitForExitAsync(timeout.Token);
        }
        catch (OperationCanceledException)
        {
            try { proc.Kill(); } catch (InvalidOperationException) { }
            cancel.ThrowIfCancellationRequested();
            throw new TimeoutException("ADB không phản hồi sau 10 giây.");
        }
        var error = (await err).Trim();
        if (proc.ExitCode != 0) throw new IOException(input != null || error.Length == 0 ? "ADB không thể kết nối thiết bị." : error);
        return (await output).Trim();
    }

    internal static async Task<Phone> Probe(string serial, CancellationToken token)
    {
        async Task<string> Read(params string[] command)
        {
            try { return await Adb(token, ["-s", serial, "shell", .. command]); }
            catch (IOException) { return ""; }
            catch (TimeoutException) { return ""; }
        }
        var a = await Task.WhenAll(Read("getprop", "ro.build.version.sdk"), Read("wm", "size"),
            Read("dumpsys", "display"), Read("cat", "/proc/meminfo"), Read("dumpsys", "battery"));
        if (!int.TryParse(a[0], out int api) || api <= 0) throw new IOException("Thiết bị chưa sẵn sàng. Kiểm tra quyền USB và kết nối lại.");
        return Phone.Parse(a[0], a[1], a[2], a[3], a[4]);
    }

    internal static async Task Screenshot(string serial, string target, CancellationToken cancel)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        timeout.CancelAfter(TimeSpan.FromSeconds(15));
        using var p = Start("adb", ["-s", serial, "exec-out", "screencap", "-p"]);
        var err = p.StandardError.ReadToEndAsync();
        var tmp = target + "." + Guid.NewGuid() + ".tmp";
        try
        {
            await using (var file = new FileStream(tmp, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 81920, true))
            {
                await p.StandardOutput.BaseStream.CopyToAsync(file, timeout.Token);
                await p.WaitForExitAsync(timeout.Token);
                if (p.ExitCode != 0) throw new IOException(await err);
                file.Position = 0;
                var png = new byte[8];
                await file.ReadExactlyAsync(png, timeout.Token);
                if (!png.SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 })) throw new InvalidDataException("Dữ liệu PNG không hợp lệ.");
            }
            File.Move(tmp, target, true);
        }
        finally
        {
            if (!p.HasExited) p.Kill();
            if (File.Exists(tmp)) File.Delete(tmp);
        }
    }

    internal static async Task Stop(Process p)
    {
        if (p.HasExited) return;
        try
        {
            p.CloseMainWindow();
            await p.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(3));
        }
        catch (TimeoutException) { if (!p.HasExited) p.Kill(); await p.WaitForExitAsync(); }
        catch (InvalidOperationException) { }
    }
}

// One private control-only scrcpy session. No clipboard, hooks or input when our surface lacks focus.
internal sealed class TouchLink(string serial, SessionLatency session, Action<string> error, bool wireless, bool fastUsb) : IAsyncDisposable
{
    readonly string id = Random.Shared.Next(1, int.MaxValue).ToString("x8");
    // A snapshot of the actual contact coordinates and orientation at the input edge.
    // Binary encoding runs on the existing single socket writer, off the UI dispatcher.
    internal readonly record struct Queued(byte[]? Data, int Length, long At, Contact[]? Points = null,
        int Width = 0, int Height = 0, long Raw = 0, long Press = 0, InputPath Path = default, InputContext Context = default)
    {
        internal long CombatRaw => (Context & InputContext.MovingShot) != 0 ? Raw : 0;
        internal long ScopedRaw => (Context & InputContext.ScopedShot) != 0 ? Raw : 0;
        internal bool CanJoin(long now,bool early) => Points != null && MovePressure.CanJoin(
            Points.AsSpan(0, Length / 32), Raw, Press, Stopwatch.GetElapsedTime(At, now).TotalMilliseconds,
            early && ScopedRaw!=0);
        // End this write at a button boundary. Never move a shot ahead of its aim.
        internal bool EndsWrite
        {
            get
            {
                if (Press != 0 || Points == null) return true;
                foreach (var c in Points.AsSpan(0, Length / 32))
                    if (c.Action != 2) return true;
                return false;
            }
        }
        internal bool StartsWithRelease => Points != null ? Points[0].Action == 1 : Data is [2, 1, ..];
        internal bool ButtonNext(ChannelReader<Queued> pending) =>
            Raw>0 && Press==0 && pending.TryPeek(out var edge) &&
            edge.Width==Width && edge.Height==Height && edge.Points is { Length:>0 } points &&
            (points[0].Action==1 || points[0].Action==0 && edge.Press>0 &&
                ((edge.Context & InputContext.Fire)!=0 || edge.Path is InputPath.Left or InputPath.Right));
        internal int Write(Span<byte> output, int backlog, bool wifi, bool burst, ChannelReader<Queued> pending)
        {
            if (Points == null) { Data.AsSpan().CopyTo(output); return Length; }
            int count = Length / 32;
            if (Raw != 0 && Press != 0 && (CombatRaw != 0 || (Context & InputContext.Fire)!=0) && count >= 4)
                count = MovePressure.BeforeButton(Points.AsSpan(0,count),Width,Height,backlog,
                    Stopwatch.GetElapsedTime(At).TotalMilliseconds,burst);
            else if (count>=3 && backlog>0 && ButtonNext(pending))
                count = MovePressure.BeforeQueuedButton(Points.AsSpan(0,count),Width,Height,
                    Stopwatch.GetElapsedTime(At).TotalMilliseconds,burst);
            else if (Raw != 0 && backlog >= (burst || wifi && ScopedRaw != 0 ? 1 : 2) && Press == 0 && !EndsWrite)
            {
                var moves = Points.AsSpan(0,count);
                double age = Stopwatch.GetElapsedTime(At).TotalMilliseconds;
                if (wifi)
                    count = MovePressure.Wifi(moves,backlog,age,Width,Height,CombatRaw!=0,ScopedRaw!=0,burst);
                else
                    count = MovePressure.Usb(moves,backlog,age,Width,Height,CombatRaw!=0,ScopedRaw!=0,burst);
            }
            for (int i = 0; i < count; i++) Points[i].Write(output[(i * 32)..], Width, Height);
            return count * 32;
        }
        internal void Return()
        {
            if (Points != null) ArrayPool<Contact>.Shared.Return(Points, clearArray: true);
        }
    }
    internal bool TouchBacklog => frames.Reader.CanCount && frames.Reader.Count >= 2;
    // Only WriteLoop drains the channel. Never run the socket continuation
    // on the producer while it still holds the mouse/keyboard input gate.
    readonly Channel<Queued> frames = Channel.CreateBounded<Queued>(new BoundedChannelOptions(256)
        { SingleReader=true, AllowSynchronousContinuations=false });
    internal SessionStats Totals() => session.Snapshot();
    internal SessionStats? CurrentScope() => session.CurrentScope();
    internal void BeginScope() => session.BeginScope(Stopwatch.GetTimestamp());
    internal readonly TimingWindow QueueDelay = new(), WriteTime = new(), RawToWrite = new();
    internal TimingWindow? ScopedWindow { get; init; }
    long reducedMoves;
    internal long ReducedMoves => Interlocked.Read(ref reducedMoves);
    internal void ResetTiming()
    {
        BeginScope();
        QueueDelay.Reset(); WriteTime.Reset(); RawToWrite.Reset(); ScopedWindow?.Reset(); Interlocked.Exchange(ref reducedMoves, 0);
    }
    readonly CancellationTokenSource life = new();
    TcpClient? socket;
    Process? server;
    Task? writer, reader;
    string? port;
    string PathOnPhone => "/data/local/tmp/bduong-" + id + ".jar";
    bool uploadStarted;
    volatile bool closing;
    int failed;
    readonly LostContacts contacts = new();
    internal bool Failed => Volatile.Read(ref failed) != 0;
    // Android refused injection. Opening another channel cannot help.
    internal bool Blocked { get; private set; }
    internal (Contact[] Points, int Width, int Height) Unlifted() => (contacts.Release(), contacts.Width, contacts.Height);
    void Track(in Queued item)
    {
        if (item.Points != null) contacts.Track(item.Points.AsSpan(0, item.Length / 32), item.Width, item.Height);
        else pointer?.Writing(item.Data);
    }
    volatile PhonePointer? pointer;
    internal PhonePointer OpenPointer()
    {
        var arrow = new PhonePointer(serial, this);
        pointer = arrow;
        arrow.Start();
        return arrow;
    }
    internal bool Idle => frames.Reader.Count == 0;
    public async Task Open(CancellationToken cancel)
    {
        using var setup = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        setup.CancelAfter(TimeSpan.FromSeconds(15));
        var token = setup.Token;
        uploadStarted = true;
        await Android.Adb(token, "-s", serial, "push", Android.Tool("scrcpy-server"), PathOnPhone);
        port = await Android.Adb(token, "-s", serial, "forward", "tcp:0", "localabstract:scrcpy_" + id);
        if (!int.TryParse(port, out int tcp) || tcp is <= 0 or > 65535) throw new IOException("ADB không cấp được cổng điều khiển.");
        server = Android.Start("adb", ["-s",serial,"shell","CLASSPATH="+PathOnPhone,"app_process","/",
            "com.genymobile.scrcpy.Server","5.1","scid="+id,"video=false","audio=false","control=true",
            "tunnel_forward=true","send_device_meta=false","clipboard_autosync=false","cleanup=false","power_on=false"]);
        void Check(object s, DataReceivedEventArgs e)
        {
            if (e.Data?.Contains("INJECT_EVENTS") == true || e.Data?.Contains("SecurityException") == true)
            {
                Blocked = true;
                Fail("Android chặn điều khiển. Kiểm tra quyền gỡ lỗi USB (Cài đặt bảo mật) trên điện thoại.");
            }
        }
        server.OutputDataReceived += Check;
        server.ErrorDataReceived += Check;
        server.BeginOutputReadLine();
        server.BeginErrorReadLine();
        while (!server.HasExited)
        {
            token.ThrowIfCancellationRequested();
            socket?.Dispose();
            socket = new TcpClient { NoDelay = true };
            try
            {
                await socket.ConnectAsync("127.0.0.1", tcp, token);
                byte[] hello = new byte[1];
                if (await socket.GetStream().ReadAsync(hello, token) == 1 && hello[0] == 0)
                {
                    writer = WriteLoop(socket.GetStream());
                    reader = ReadLoop(socket.GetStream());
                    return;
                }
            }
            catch (Exception e) when (e is IOException or SocketException) { }
            await Task.Delay(90, token);
        }
        throw new IOException("Không khởi động được kênh cảm ứng.");
    }
    void Fail(string message)
    {
        if (closing || Interlocked.Exchange(ref failed, 1) != 0) return;
        error(message);
    }
    async Task ReadLoop(NetworkStream stream)
    {
        var buffer = new byte[256];
        try { while (await stream.ReadAsync(buffer, life.Token).ConfigureAwait(false) > 0) { } }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException) { }
        Fail("Đã mất kênh cảm ứng.");
    }
    internal async Task WriteLoop(Stream stream)
    {
        try
        {
            var buffer = new byte[4096];
            var shortMoves = new Contact[128];
            var pending = frames.Reader;
            var pressure = new MovePressure.Burst();
            double previousWrite = 0;
            while (!life.IsCancellationRequested)
            {
                // Drain existing work without a second readiness check. Wait
                // only when empty, including completion without a final item.
                if (!pending.TryRead(out var first))
                {
                    if (!await pending.WaitToReadAsync(life.Token).ConfigureAwait(false)) break;
                    continue;
                }
                try
                {
                    long queuedAt = first.At;
                    // Nothing else can be ahead of this press: no report is queued while a finger is down.
                    if (pointer is { Unheard: true } arrow && first.Points != null && first.EndsWrite)
                    {
                        long held = Stopwatch.GetTimestamp();
                        if (await arrow.BeforePress().ConfigureAwait(false) is { } removal)
                            await stream.WriteAsync(removal, life.Token).ConfigureAwait(false);
                        // This wait is ours, not a slow link.
                        queuedAt += Stopwatch.GetTimestamp() - held;
                    }
                    long raw = first.Raw, combatRaw = first.CombatRaw, scopedRaw = first.ScopedRaw;
                    long scopedAt = first.At;
                    // EndsWrite makes an edge the last packet in a write. Retain only its timing.
                    long edgeAt = first.Press;
                    InputPath edgePath = first.Path;
                    InputContext edgeContext = first.Context;
                    ReadOnlyMemory<byte> output = first.Data;
                    if (first.EndsWrite) Track(first);
                    if (first.Points != null || (pending.TryPeek(out _) && first.Length <= buffer.Length))
                    {
                        int backlog = pending.Count;
                        // Bound this write to the backlog seen when it began.
                        // A continuous stream of fresh input cannot extend it.
                        int remaining = backlog;
                        long now = wireless || fastUsb || backlog>=4 ? Stopwatch.GetTimestamp() : 0;
                        bool burst = (wireless || fastUsb) && pressure.Update(backlog, Stopwatch.GetElapsedTime(0,now).TotalMilliseconds,
                            Stopwatch.GetElapsedTime(first.At,now).TotalMilliseconds,previousWrite);
                        int length, saved;
                        bool early=burst && first.ScopedRaw!=0;
                        long stamp = backlog >= 4 || early ? now : 0;
                        if (stamp != 0 && first.CanJoin(stamp,early))
                        {
                            // Coalesce only stale motion, never pass a press, lift or display change.
                            int n = first.Length / 32;
                            long newest = first.At;
                            first.Points.AsSpan(0, n).CopyTo(shortMoves);
                            while (remaining>0 && pending.TryPeek(out var point) && point.Width == first.Width && point.Height == first.Height &&
                                point.Context == first.Context && point.Points?[0].Id == shortMoves[0].Id &&
                                point.CanJoin(stamp,early) && n + point.Length / 32 <= shortMoves.Length && pending.TryRead(out var item))
                            {
                                remaining--;
                                newest = item.At;
                                item.Points.AsSpan(0, item.Length / 32).CopyTo(shortMoves.AsSpan(n));
                                if (item.CombatRaw != 0 && (combatRaw == 0 || item.CombatRaw < combatRaw)) combatRaw = item.CombatRaw;
                                if (item.ScopedRaw != 0 && (scopedRaw == 0 || item.ScopedRaw < scopedRaw))
                                    (scopedRaw,scopedAt) = (item.ScopedRaw,item.At);
                                if (item.Raw != 0 && (raw == 0 || item.Raw < raw)) raw = item.Raw;
                                n += item.Length / 32;
                                item.Return();
                            }
                            double age=Stopwatch.GetElapsedTime(newest,stamp).TotalMilliseconds;
                            // Only collapse exact straight interior points before the normal threshold.
                            // A queued button edge still ends this write, after every preceding turn.
                            int used = remaining>0 && first.ButtonNext(pending)
                                ? MovePressure.BeforeQueuedButton(shortMoves.AsSpan(0,n),first.Width,first.Height,age,burst)
                                : wireless
                                ? MovePressure.Wifi(shortMoves.AsSpan(0,n),backlog,age,first.Width,first.Height,combatRaw!=0,scopedRaw!=0,burst)
                                : MovePressure.Usb(shortMoves.AsSpan(0,n),backlog,age,first.Width,first.Height,combatRaw!=0,scopedRaw!=0,burst);
                            for (int i = 0; i < used; i++) shortMoves[i].Write(buffer.AsSpan(32 * i), first.Width, first.Height);
                            saved = 32 * (n - used);
                            length = 32 * used;
                        }
                        else
                        {
                            length = first.Write(buffer, backlog, wireless, burst, pending);
                            saved = first.Length - length;
                        }
                        bool boundary = first.EndsWrite;
                        while (remaining>0 && !boundary && pending.TryPeek(out var peek) && length + peek.Length <= buffer.Length && pending.TryRead(out var next))
                        {
                            remaining--;
                            boundary = next.EndsWrite;
                            if (boundary) Track(next);
                            if (next.Press > 0) (edgeAt, edgePath, edgeContext) = (next.Press, next.Path, next.Context);
                            if (next.CombatRaw != 0 && (combatRaw == 0 || next.CombatRaw < combatRaw)) combatRaw = next.CombatRaw;
                            if (next.ScopedRaw != 0 && (scopedRaw == 0 || next.ScopedRaw < scopedRaw))
                                (scopedRaw,scopedAt) = (next.ScopedRaw,next.At);
                            if (next.Raw != 0 && (raw == 0 || next.Raw < raw)) raw = next.Raw;
                            try
                            {
                                int size = next.Write(buffer.AsSpan(length), wireless || fastUsb ? remaining : backlog, wireless, burst, pending);
                                length += size;
                                saved += next.Length - size;
                            }
                            finally { next.Return(); }
                        }
                        if (saved > 0) Interlocked.Add(ref reducedMoves, saved / 32);
                        output = buffer.AsMemory(0, length);
                    }
                    long begin = Stopwatch.GetTimestamp();
                    await stream.WriteAsync(output, life.Token).ConfigureAwait(false);
                    long end = Stopwatch.GetTimestamp();
                    double queued = Stopwatch.GetElapsedTime(queuedAt, begin).TotalMilliseconds;
                    double write = Stopwatch.GetElapsedTime(begin, end).TotalMilliseconds;
                    previousWrite = write;
                    // Cursor reports are not play. Keep them out of the numbers that tune it.
                    if (first.Data is not [13, ..])
                    {
                        QueueDelay.Observe(queued); WriteTime.Observe(write);
                        session.Observe(InputPath.Queue, queued);
                        session.Observe(InputPath.Write, write);
                    }
                    if (edgeAt > 0) session.Edge(edgePath, Stopwatch.GetElapsedTime(edgeAt, end).TotalMilliseconds, edgeContext);
                    if (combatRaw > 0) session.Observe(InputPath.CombatMotion, Stopwatch.GetElapsedTime(combatRaw, end).TotalMilliseconds);
                    if (scopedRaw > 0)
                    {
                        session.Scoped(scopedRaw, scopedAt, begin, end);
                        if (scopedRaw<=scopedAt && scopedAt<=begin)
                            ScopedWindow?.Observe(Stopwatch.GetElapsedTime(scopedRaw,end).TotalMilliseconds);
                    }
                    if (raw != 0)
                    {
                        double age = Stopwatch.GetElapsedTime(raw, end).TotalMilliseconds;
                        RawToWrite.Observe(age);
                        session.Observe(InputPath.Motion, age);
                    }
                }
                finally { first.Return(); }
            }
        }
        catch (Exception e) when (e is IOException or OperationCanceledException or ObjectDisposedException)
        { Fail("Không gửi được thao tác chạm."); }
        finally
        {
            frames.Writer.TryComplete();
            while (frames.Reader.TryRead(out var item)) item.Return();
        }
    }
    public void Queue(byte[] data) => Enqueue(new(data, data.Length, Stopwatch.GetTimestamp()));
    public void QueueContacts(ReadOnlySpan<Contact> points, int width, int height, long raw = 0, long press = 0, InputPath path = default,
        InputContext context = default)
    {
        if (points.Length is < 1 or > 128) throw new ArgumentOutOfRangeException(nameof(points));
        var snapshot = ArrayPool<Contact>.Shared.Rent(points.Length);
        points.CopyTo(snapshot);
        Enqueue(new(null, points.Length * 32, Stopwatch.GetTimestamp(), snapshot, width, height, raw, press, path, context));
    }
    long activity;
    internal long Activity => Volatile.Read(ref activity);
    void Enqueue(Queued item)
    {
        // A tap may begin and end between two session polls.
        Volatile.Write(ref activity,item.At);
        // Reserve room for all ten contact releases if the writer stalls.
        if (Volatile.Read(ref failed) != 0 && !item.StartsWithRelease) { item.Return(); return; }
        if (!frames.Writer.TryWrite(item))
        {
            item.Return();
            Fail("Kênh cảm ứng bị nghẽn.");
        }
        else if (frames.Reader.Count >= 240) Fail("Kênh cảm ứng bị nghẽn.");
    }
    internal void CompleteInput() => frames.Writer.TryComplete();
    public async ValueTask DisposeAsync()
    {
        if (closing) return;
        closing = true;
        pointer?.Stop();
        CompleteInput();
        if (writer != null) await Task.WhenAny(writer, Task.Delay(300));
        life.Cancel();
        socket?.Dispose();
        if (server != null)
        {
            try { await server.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(1)); }
            catch (TimeoutException) { if (!server.HasExited) server.Kill(); }
            server.Dispose();
        }
        using var end = new CancellationTokenSource(TimeSpan.FromSeconds(3));
        try { if (int.TryParse(port, out _)) await Android.Adb(end.Token, "-s", serial, "forward", "--remove", "tcp:" + port); }
        catch (Exception) { /* Device may already be gone. */ }
        try { if (uploadStarted) await Android.Adb(end.Token, "-s", serial, "shell", "rm", "-f", PathOnPhone); }
        catch (Exception) { /* Only remove our unique transient server. */ }
        life.Dispose();
    }
}
