// Test double isolated in the Integration build. Never distributed with the app.
using System.Buffers.Binary;
using System.Net;
using System.Net.Sockets;

var dir = AppContext.BaseDirectory;
string file(string name) => Path.Combine(dir, name);
if (!File.Exists(file("fixture-only"))) return 4;
var command = string.Join(" ", args);
for (int retry = 0; ; retry++)
{
    try { File.AppendAllText(file("bridge.log"), command + Environment.NewLine); break; }
    catch (IOException) when (retry < 30) { await Task.Delay(15); }
}
// Probe starts five shells concurrently. Only getprop sdk should touch the
// delayed-boot marker. An unrelated reader can otherwise block its write on Windows.
bool wirelessCommand = command is "mdns services" or "devices -l" or "pair 192.168.7.9:33001" or "connect 192.168.7.9:33002"
    || command.EndsWith(" shell getprop persist.adb.wifi.guid");
if (wirelessCommand && File.Exists(file("test-link")) && File.ReadAllText(file("test-link")) is { } wireless && wireless.StartsWith("wifi-"))
{
    if (command == "mdns services")
    {
        if (wireless == "wifi-slow") await Task.Delay(4000);
        if (wireless == "wifi-manual") return 1;
        Console.WriteLine("adb-lab _adb-tls-pairing._tcp 192.168.7.9:33001");
        Console.WriteLine(wireless == "wifi-roamed" ? "adb-lab _adb-tls-connect._tcp. 192.168.7.19:44002" :
            "adb-lab _adb-tls-connect._tcp. 192.168.7.9:33002");
        return 0;
    }
    if (command.EndsWith(" shell getprop persist.adb.wifi.guid"))
    {
        if (wireless != "wifi-unknown") Console.WriteLine(wireless == "wifi-changed" ? "adb-another" : "adb-lab");
        return 0;
    }
    if (command == "pair 192.168.7.9:33001")
    {
        if (Console.ReadLine() != "012345") { Console.Error.WriteLine("fixture-secret-error"); return 1; }
        File.WriteAllText(file("test-link"), "wifi-paired");
        Console.WriteLine("Enter pairing code: Successfully paired to 192.168.7.9:33001 [guid=adb-lab]");
        return 0;
    }
    if (command == "connect 192.168.7.9:33002")
    {
        if (wireless == "wifi-manual") File.WriteAllText(file("test-link"), "wifi-ip");
        Console.WriteLine("connected to 192.168.7.9:33002");
        return 0;
    }
    if (command == "devices -l")
    {
        Console.WriteLine("List of devices attached\nfixture-device device model:USB");
        if (wireless == "wifi-paired") Console.WriteLine("adb-lab._adb-tls-connect._tcp device model:Wireless");
        if (wireless == "wifi-ip") Console.WriteLine("192.168.7.9:33002 device model:Wireless");
        if (wireless == "wifi-roamed") Console.WriteLine("192.168.7.19:44002 device model:Wireless");
        return 0;
    }
}
if (command is ("devices -l" or "-s fixture-device reconnect" or "-s fixture-device shell getprop ro.build.version.sdk") && File.Exists(file("test-link")))
{
    var mode = File.ReadAllText(file("test-link"));
    if (command == "devices -l")
    {
        if (mode == "adb-failed") { Console.Error.WriteLine("private-error"); return 1; }
        Console.WriteLine("List of devices attached");
        if (mode == "empty") return 0;
        if (mode == "multiple") Console.WriteLine("fixture-second\toffline");
        string state = mode is "offline" or "multiple" ? "offline" : mode == "unauthorized" ? mode : "device";
        Console.WriteLine($"fixture-device\t{state} model:Local_Display transport_id:1");
        return 0;
    }
    if (command == "-s fixture-device reconnect" && mode == "offline")
    {
        File.WriteAllText(file("test-link"), "device");
        return 0;
    }
    if (command == "-s fixture-device shell getprop ro.build.version.sdk" && mode is "delayed" or "not-ready")
    {
        if (mode == "delayed") File.WriteAllText(file("test-link"), "device");
        return 1;
    }
}
if (command == "devices -l")
{
    Console.WriteLine("List of devices attached\nfixture-device\tdevice product:fixture model:Local_Display transport_id:1\n");
    return 0;
}
if (command.Contains("reverse localabstract:")) File.WriteAllText(file("video-port"), args.Last()[4..]);
if (command.Contains("forward tcp:0"))
{
    var ephemeral = new TcpListener(IPAddress.Loopback, 0);
    ephemeral.Start();
    var port = ((IPEndPoint)ephemeral.LocalEndpoint).Port;
    File.WriteAllText(file("control-port"), port.ToString());
    Console.WriteLine(port);
    ephemeral.Stop();
}
if (command.Contains("dumpsys window"))
    Console.WriteLine($"mCurrentFocus=Window{{1a2b u0 {(File.Exists(file("front-app")) ? File.ReadAllText(file("front-app")) : "demo.example")}/.Home}}");
if (command == "-s fixture-device shell dumpsys gfxinfo demo.example framestats")
{
    Console.WriteLine("Flags,IntendedVsync,FrameCompleted,");
    Console.WriteLine("0,1000,4001000,");
    if (File.Exists(file("hwui-read")))
        Console.WriteLine("0,2000,8002000,\n0,3000,9003000,");
    else File.WriteAllText(file("hwui-read"), "");
}
// Two processes write this log: the control server and the watcher of the virtual pointer.
void Record(string line)
{
    for (int retry = 0; ; retry++)
    {
        try { File.AppendAllText(file("packet.log"), line + "\n"); return; }
        catch (IOException) when (retry < 200) { Thread.Sleep(2); }
    }
}
// Stands in for the shell that watches the virtual pointer. A file replaces the kernel's event node.
if (command.Contains("/dev/uhid"))
{
    var echo = Console.OpenStandardOutput();
    void Say(ReadOnlySpan<byte> text) { echo.Write(text); echo.Flush(); }
    if (File.Exists(file("no-uhid"))) { Say("no\n"u8); return 0; }
    File.Delete(file("pointer-node"));
    Say("ok\n"u8);
    long until = Environment.TickCount64 + 50_000;
    while (!File.Exists(file("pointer-node")))
    {
        if (Environment.TickCount64 > until) { Say("none\n"u8); return 0; }
        await Task.Delay(5);
    }
    Say("ready arm64-v8a\n"u8);
    using var node = new FileStream(file("pointer-node"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
    var point = new byte[5];
    ushort[] axes = [0, 0];
    while (Environment.TickCount64 < until)
    {
        if (node.Length - node.Position < 5 || File.Exists(file("hold-echo"))) { await Task.Delay(1); continue; }
        node.ReadExactly(point);
        if (point[0] == 0) return 1; // The device is gone.
        // Like the kernel, repeat only what changed.
        var events = new MemoryStream();
        void Event(ushort kind, ushort code, int value)
        {
            var record = new byte[24];
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(16), kind);
            BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(18), code);
            BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(20), value);
            events.Write(record);
        }
        for (ushort axis = 0; axis < 2; axis++)
        {
            ushort value = BinaryPrimitives.ReadUInt16LittleEndian(point.AsSpan(1 + 2 * axis));
            if (value == axes[axis]) continue;
            axes[axis] = value;
            Event(3, axis, value);
        }
        if (events.Length == 0) continue;
        Event(0, 0, 0);
        await Task.Delay(8);
        Record("uhid heard");
        Say(events.ToArray());
    }
    return 0;
}
if (command is "-s fixture-device shell -T cat" or "-s adb-lab._adb-tls-connect._tcp shell -T cat")
{
    await Console.OpenStandardInput().CopyToAsync(Console.OpenStandardOutput());
    return 0;
}
if (command.Contains("getprop")) Console.WriteLine("34");
if (command.Contains("wm size")) Console.WriteLine("Physical size: 1080x2160");
if (command.Contains("dumpsys display")) Console.WriteLine("modes: [{fps=60}, {fps=120}]");
if (command.Contains("meminfo")) Console.WriteLine("MemTotal: 8192000 kB");
if (command.Contains("dumpsys battery")) Console.WriteLine("temperature: 360");
if (!command.Contains("app_process")) return 0;
if (command.Contains("list_encoders=true"))
{
    Console.WriteLine("[server] INFO: List of video encoders:\n    --video-codec=h264 --video-encoder=mock\n    --video-codec=h265 --video-encoder=mock2");
    return 0;
}
using var life = new CancellationTokenSource(TimeSpan.FromSeconds(52));
try
{
    if (command.Contains("video=false"))
    {
        if (File.Exists(file("refuse-control"))) return 1;
        // Kill only this control server. The video process keeps running.
        _ = Task.Run(async () =>
        {
            while (!File.Exists(file("drop-control"))) await Task.Delay(20);
            File.Delete(file("drop-control"));
            Environment.Exit(0);
        });
        var listener = new TcpListener(IPAddress.Loopback, int.Parse(File.ReadAllText(file("control-port"))));
        listener.Start();
        using var channel = await listener.AcceptTcpClientAsync(life.Token);
        listener.Stop();
        var stream = channel.GetStream();
        stream.WriteByte(0);
        var bytes = new byte[32];
        while (true)
        {
            await stream.ReadExactlyAsync(bytes.AsMemory(0, 1), life.Token);
            string summary;
            if (bytes[0] == 2)
            {
                await stream.ReadExactlyAsync(bytes.AsMemory(1, 31), life.Token);
                summary = Convert.ToHexString(bytes);
            }
            else if (bytes[0] == 0)
            {
                await stream.ReadExactlyAsync(bytes.AsMemory(1, 13), life.Token);
                summary = "key " + bytes[1];
            }
            else if (bytes[0] == 1)
            {
                await stream.ReadExactlyAsync(bytes.AsMemory(1, 4), life.Token);
                int length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(1));
                if (length is < 1 or > 300) throw new InvalidDataException();
                await stream.ReadExactlyAsync(new byte[length], life.Token);
                summary = "text " + length;
            }
            else if (bytes[0] == 12)
            {
                await stream.ReadExactlyAsync(bytes.AsMemory(1, 7), life.Token);
                var name = new byte[bytes[7]];
                await stream.ReadExactlyAsync(name, life.Token);
                await stream.ReadExactlyAsync(bytes.AsMemory(0, 2), life.Token);
                var descriptor = new byte[BinaryPrimitives.ReadUInt16BigEndian(bytes)];
                await stream.ReadExactlyAsync(descriptor, life.Token);
                File.WriteAllBytes(file("pointer-node"), []);
                summary = $"uhid create {System.Text.Encoding.UTF8.GetString(name)} {descriptor.Length}";
            }
            else if (bytes[0] is 13 or 14)
            {
                bool point = bytes[0] == 13;
                await stream.ReadExactlyAsync(bytes.AsMemory(1, point ? 4 : 2), life.Token);
                var report = new byte[5];
                if (point) await stream.ReadExactlyAsync(report, life.Token);
                summary = point ? "uhid point " + Convert.ToHexString(report) : "uhid destroy";
                // Record first. The watcher may answer as soon as the node has the report.
                Record(summary);
                using var node = new FileStream(file("pointer-node"), FileMode.Append, FileAccess.Write, FileShare.ReadWrite | FileShare.Delete);
                node.Write(report);
                continue;
            }
            else throw new InvalidDataException();
            Record(summary);
        }
    }
    if (File.Exists(file("reject-video-once")))
    {
        File.Delete(file("reject-video-once"));
        return 1;
    }
    using var client = new TcpClient();
    using var touch = new TcpClient();
    var tcp = int.Parse(File.ReadAllText(file("video-port")));
    await client.ConnectAsync(IPAddress.Loopback, tcp, life.Token);
    if (!command.Contains("control=false")) await touch.ConnectAsync(IPAddress.Loopback, tcp, life.Token);
    var output = client.GetStream();
    byte[] device = new byte[64];
    "Test display"u8.CopyTo(device);
    output.Write(device);
    output.Write("h264"u8);
    byte[] header = new byte[12];
    BinaryPrimitives.WriteUInt32BigEndian(header, 0x80000000);
    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(4), 480);
    BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(8), 240);
    output.Write(header);
    // One synthetic solid-color 480x240 keyframe encoded with OpenH264.
    byte[] data = Convert.FromBase64String("AAAAAWdCwBWMjUDw+YCA8IhGoAAAAAFozjyAAAAAAWW4AAQAABXiMUAAQf44ABaOAAIAsnJycnJycnJycnJycnJycnJycnJycnJycnJycnJ1111111111111111111111111111114AAAAABZQeuAAEAAAV4jFAAEH+OAAWjgACALJycnJycnJycnJycnJycnJycnJycnJycnJycnJyddddddddddddddddddddddddddddddeAAAAABZQPLgABAAAFeIxQABB/jgAFo4AAgCycnJycnJycnJycnJycnJycnJycnJycnJycnJycnXXXXXXXXXXXXXXXXXXXXXXXXXXXXXXgAAAABZQFq4AAQAABXiMUAAQf44ABaOAAIAsnJycnJycnJycnJycnJycnJycnJycnJycnJycnJ1111111111111111111111111111114AAAABZQHi4AAQAABXiMUAAQf44ABaOAAIAsnJycnJycnJycnJycnJycnJycnJycnJycnJycnJ1111111111111111111111111111114AAAABZQCWuAAEAAAV4jFAAEH+OAAWjgACALJycnJycnJycnJycnJycnJycnJycnJycnJycnJyddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddddeA==");
    for (long i = 0; !life.IsCancellationRequested; i++)
    {
        long meta = i == 0 ? 1L << 62 : (1L << 61) | ((i - 1) * 33333);
        var packet = i == 0 ? data[..27] : data[27..];
        BinaryPrimitives.WriteInt64BigEndian(header, meta);
        BinaryPrimitives.WriteInt32BigEndian(header.AsSpan(8), packet.Length);
        output.Write(header);
        output.Write(packet);
        if (i > 0) await Task.Delay(32, life.Token);
        if (File.Exists(file("drop-stream"))) break;
    }
}
catch (Exception e) when (e is IOException or OperationCanceledException) { }
return 0;
