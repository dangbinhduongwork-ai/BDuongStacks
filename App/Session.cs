using BDuong;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace BDuongStacks;

internal record Live(Plan Plan, Sample? Stats, string Size, double Temp, string Decoder,
    Latency? KeyTime = null, Latency? MouseTime = null, Latency? QueueTime = null, Latency? ResponseTime = null, PcLoad? Pc = null, Latency? Usb = null, double? UsbAge = null,
    PlayerMode Mode = default, string Renderer = "", long? ReadyMs = null, InputHealth? Input = null,
    StabilitySnapshot? Trend = null, bool Probing = false, StreamHealth? Health = null, Latency? ResponseGaps = null,
    Latency? Wifi = null, double? WifiAge = null, bool WifiPressure = false, string Transport = "", bool WritePressure = false,
    bool Editing = false, DisplayRate Display = default, int PlayerHz = 0, nint Monitor = 0,
    FilterState? Filter = null, string? FocusKey = null, SessionLatency.Cursor Start = default,
    SessionLatency.Cursor End = default, long StartTicks=0, long EndTicks=0, int VideoRun=0);

internal sealed partial class Session(Device device, Phone phone, Preferences prefs, Action save, Action<string> note, Action<Live> report,
    Func<bool>? measureUsb = null, Func<bool>? measureWifi = null, bool warmWifi = false, string? wifiPhone = null)
{
    readonly Dispatcher ui = Application.Current.Dispatcher;
    internal Device CurrentDevice => device;
    internal Func<bool>? SaveLive { get; init; }
    long checkGameUntil;
    internal bool CheckingPlayback { get; set; }
    internal void RequestComparison() => checkGameUntil = Environment.TickCount64 + 120000;
    internal int PlayerHz(out nint monitor) => MonitorRate.Read(pulseWindow, out monitor);
    internal SharpControl? CurrentSharp => overlay?.Sharp;
    internal string? SharpPackage { get; private set; }
    string? networkGame;
    GameFilter? networkFilter;
    Options GameGrade(string? name) => prefs.LookFor(name,device.Wireless,name==networkGame ? networkFilter : null);
    internal bool AdjustGrade(Options settings, bool switchPower, bool keepLook = false)
    {
        if (stopping || overlay?.Sharp is not { } sharp) return false;
        sharp.Adjust(settings, switchPower, keepLook);
        prefs.Options = prefs.Options with { ColorGrade = settings.ColorGrade, SharpStrength = settings.SharpLevel,
            SuperSharp = settings.SuperSharp, ProtectSharp = settings.ProtectSharp, SharpUpscale = settings.SharpUpscale,
            SharpLite=settings.SharpLite,CleanEdges=settings.CleanEdges };
        return true;
    }
    readonly CancellationTokenSource lifetime = new();
    readonly TimingWindow responseTimes = new(), responseGaps = new();
    void ClearResponses() { responseTimes.Reset(); responseGaps.Reset(); }
    readonly SessionLatency inputSession = new();
    internal Live FirstInputInterval(Live v) =>
        v.End.Epoch==v.Start.Epoch+1 && inputSession.StartsWithin(v.End,v.StartTicks,v.EndTicks)
            ? v with { Start=new(v.End.Epoch,0) } : v;
    internal TailStats? Window(Live first, Live last,out string? reason) =>
        inputSession.Between(first.Start,last.End,out reason);
    internal WifiProbeSchedule WifiSchedule { get; } = new();
    TouchLink? link;
    Overlay? overlay;
    PlayerWindow? player;
    bool classic;
    Process? video;
    Plan? next, restore;
    readonly CableFrameGuard cableFrames = new();
    string? learnedLink;
    WifiCeiling? wifiCeiling;
    readonly WifiRecovery wifiRecovery = new();
    readonly UsbRecovery usbRecovery = new();
    bool stopping, recovered, channelBroken;
    double temp = phone.BatteryC;
    readonly ThermalNotice heatWarning = new();
    void CheckTemperature(Options settings)
    {
        if (!heatWarning.Observe(temp)) return;
        string message = ThermalNotice.Describe(temp,settings.Fps!=0);
        note(message);
        overlay?.ShowHeat(message);
    }
    string size = "", decoder = "", lastError = "";
    int tw, th;
    public void Stop()
    {
        if (stopping) return;
        stopping = true;
        lifetime.Cancel();
    }
    readonly Guid sessionId = Guid.NewGuid();
    GameTuning.Choice? choice;
    int generation, videoRuns;
    public async Task Run()
    {
        var token = lifetime.Token;
        try
        {
            var resume = prefs.Options.Record ? null : await WifiResume.Capture(device, token);
            while (true)
            {
                reconnects.Opened(Environment.TickCount64);
                if (!await Connected(token) || token.IsCancellationRequested) return;
                if (prefs.Options.Record) throw new IOException("Đã ngắt kết nối. Bản ghi đã dừng.");
                if (!reconnects.Spend(Environment.TickCount64))
                    throw new IOException($"Kết nối đứt lại sau {reconnects.Limit} lần nối liên tiếp. " + (device.Wireless
                        ? "Kiểm tra mạng Wi-Fi và mở lại phiên." : "Kiểm tra cáp và mở lại phiên."));
                CrashGuard.Log?.Event("session", "reconnect", reconnects.Used);
                note($"Mất kết nối. Đợi đúng thiết bị trong 20 giây, lần {reconnects.Used}/{reconnects.Limit} · Bấm Dừng chiếu để hủy.");
                await FindAgain(resume, token);
                // Same verified identity, possibly a new address after a lease change.
                resume = resume?.At(device);
                channelBroken = false;
                temp = phone.BatteryC;
                note("Đã tìm lại điện thoại. Mở phiên mới, không phát lại thao tác cũ.");
            }
        }
        finally { Glass.QuietSession = false; stopping = true; lifetime.Dispose(); }
    }
    readonly RecoveryBudget reconnects = new(5, 120_000);
    async Task FindAgain(WifiResume? resume, CancellationToken token)
    {
        using var retry = CancellationTokenSource.CreateLinkedTokenSource(token);
        retry.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            while (!retry.IsCancellationRequested)
            {
                await Task.Delay(800, retry.Token);
                try
                {
                    var devices = Device.Parse(await Android.Adb(retry.Token, "devices", "-l"));
                    if (!devices.Contains(device))
                    {
                        if (resume == null || devices.Any(d => d.Serial == device.Serial && d.State != "offline") ||
                            await resume.Retry(Environment.TickCount64, retry.Token) is not { } matched) continue;
                        if (matched.Serial != device.Serial && unlifted.Remove(device.Serial, out var held)) unlifted[matched.Serial] = held;
                        device = matched;
                    }
                    else if (resume != null && !await resume.Matches(retry.Token))
                        throw new InvalidOperationException("Không xác nhận được đúng điện thoại. Mở Wi-Fi ADB và chọn lại thiết bị.");
                    var found = await Android.Probe(device.Serial, retry.Token);
                    if (found.Api <= 0 || found.Width <= 0) continue;
                    phone = found;
                    return;
                }
                catch (Exception e) when (e is IOException or TimeoutException) { }
            }
        }
        catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
        token.ThrowIfCancellationRequested();
        throw new IOException(device.Wireless
            ? "Mất kết nối Wi-Fi. Mở Wi-Fi ADB và tìm lại cổng gỡ lỗi hiện tại."
            : "Không tìm lại được điện thoại sau 20 giây.");
    }

    // After an unexpected UI error, lift every finger before anything else.
    internal void Abort()
    {
        try { overlay?.ReleaseInput(); }
        finally { Stop(); }
    }

    nint pulseWindow;
    int pulsePid;
    CancellationTokenSource? pulse;
    internal async Task<WindowCadence?> MeasureWindow(TimeSpan duration)
    {
        if (pulseWindow == 0 || stopping || pulse != null) return null;
        using var active = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        pulse = active;
        try { return await WindowPulse.Measure(pulseWindow, pulsePid, duration, active.Token); }
        finally { if (pulse == active) pulse = null; }
    }

    internal void StopProbe() => pulse?.Cancel();
    string? wirelessHistoryKey;

    void Detach()
    {
        pulseWindow = 0;
        StopProbe();
        overlay?.Finish(); overlay = null;
        player?.Finish(); player = null;
    }
}
