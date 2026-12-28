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
    bool Editing = false, DisplayRate Display = default);

internal sealed class Session(Device device, Phone phone, Preferences prefs, Action save, Action<string> note, Action<Live> report,
    Func<bool>? measureUsb = null, Func<bool>? measureWifi = null, bool warmWifi = false, string? wifiPhone = null)
{
    readonly Dispatcher ui = Application.Current.Dispatcher;
    internal Device CurrentDevice => device;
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
    internal WifiProbeSchedule WifiSchedule { get; } = new();
    TouchLink? link;
    Overlay? overlay;
    PlayerWindow? player;
    bool classic;
    Process? video;
    Plan? next, restore;
    readonly CableFrameGuard cableFrames = new();
    string? learnedLink;
    Plan? wifiCeiling;
    readonly WifiRecovery wifiRecovery = new();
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
    int generation;
    public async Task Run()
    {
        var token = lifetime.Token;
        try
        {
            var resume = prefs.Options.Record ? null : await WifiResume.Capture(device, token);
            if (!await Connected(token) || token.IsCancellationRequested) return;
            if (prefs.Options.Record) throw new IOException("Đã ngắt kết nối. Bản ghi đã dừng.");
            note("Mất kết nối. Đợi đúng thiết bị trong 20 giây · Bấm Dừng chiếu để hủy.");
            using var retry = CancellationTokenSource.CreateLinkedTokenSource(token);
            retry.CancelAfter(TimeSpan.FromSeconds(20));
            bool found = false;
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
                            device = matched;
                        }
                        else if (resume != null && !await resume.Matches(retry.Token))
                            throw new InvalidOperationException("Không xác nhận được đúng điện thoại. Mở Wi-Fi ADB và chọn lại thiết bị.");
                        phone = await Android.Probe(device.Serial, retry.Token);
                        if (phone.Api <= 0 || phone.Width <= 0) continue;
                        found = true;
                        break;
                    }
                    catch (Exception e) when (e is IOException or TimeoutException) { }
                }
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            token.ThrowIfCancellationRequested();
            if (!found) throw new IOException(device.Wireless
                ? "Mất kết nối Wi-Fi. Mở Wi-Fi ADB và tìm lại cổng gỡ lỗi hiện tại."
                : "Không tìm lại được điện thoại sau 20 giây.");
            channelBroken = false;
            temp = phone.BatteryC;
            note("Đã tìm lại điện thoại. Mở phiên mới, không phát lại thao tác cũ.");
            if (await Connected(token)) throw new IOException(device.Wireless
                ? "Kết nối tiếp tục gián đoạn. Kiểm tra mạng Wi-Fi và mở lại phiên."
                : "Kết nối tiếp tục gián đoạn. Kiểm tra cáp và mở lại phiên.");
        }
        finally { Glass.QuietSession = false; stopping = true; lifetime.Dispose(); }
    }
    async Task<bool> Connected(CancellationToken token)
    {
        int current = ++generation;
        var display = MonitorRate.Current(Application.Current.MainWindow);
        // Refresh a known active mode once at launch, never poll during play.
        if (phone.CurrentHz>0 && prefs.Options.Fps==0)
        {
            using var refresh=CancellationTokenSource.CreateLinkedTokenSource(token);
            refresh.CancelAfter(1500);
            try
            {
                var snapshot=DisplayRate.Parse(await Android.Adb(refresh.Token,"-s",device.Serial,"shell","dumpsys","display"));
                if (snapshot.Current>0)
                    phone=phone with { CurrentHz=snapshot.Current, Hz=Math.Max(snapshot.Maximum,phone.Hz) };
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException)
            { token.ThrowIfCancellationRequested(); }
        }
        choice = await GameTuning.Resolve(device, phone, prefs.Options with { MonitorHz = display }, token);
        var o = choice.Settings.ForPlay(device).ForSharpPlayback();
        wirelessHistoryKey = null;
        if (device.Wireless && o.WifiPlayHistory && !o.Record && !o.SuperSharp && o.UseOverlay && o.Integrated)
        {
            string? key = WifiExperiment.Known(wifiPhone) ? await Task.Run(() => WifiStart.LinkKey(wifiPhone), token) : null;
            try
            {
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(2));
                if (WifiExperiment.Known(key) && await Diagnostics.PhysicalPhone(device, limit.Token, allowWifi:true))
                    wirelessHistoryKey = key;
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested) { }
            catch (Exception e) when (e is IOException or TimeoutException or System.ComponentModel.Win32Exception) { }
            if (wirelessHistoryKey == null) note("Chưa xác nhận được máy và mạng duy nhất. Bỏ qua lưu lịch sử Wi-Fi.");
        }
        if (choice.Settings.FastCable(device)) note("USB Ultra Low Latency · đệm 0 ms, ưu tiên GPU.");
        if (device.Wireless && warmWifi && WifiGuide.Eligible(o)) o = o with { Learned = 0 };
        restore = choice.Restore;
        Glass.QuietSession = o.Competition || VideoPolicy.LowDelay(o.Preset) || VideoPolicy.FpsProfile(o.Preset);
        if (choice.Hint.Length > 0) note(choice.Hint);
        if (display > 0) note($"Màn hình Windows · {display} Hz" + (Glass.QuietSession ? " · giảm chuyển động khi thi đấu" : ""));
        token.ThrowIfCancellationRequested();
        var plan = Plan.Pick(phone, o);
        networkGame=null;
        networkFilter=null;
        learnedLink = null;
        wifiCeiling = WifiGuide.Eligible(o) ? plan : null;
        if (device.Wireless && warmWifi && restore == null && current == 1)
        {
            if (wifiCeiling != null)
                (plan, learnedLink) = await WifiStart.Pick(device, phone, plan, o, wifiPhone, note, token);
            else note("Đo trước cần chế độ game FPS, cấu hình, bitrate và độ phân giải Tự động, trần tự động hoặc 120.");
        }
        token.ThrowIfCancellationRequested();
        if (device.Wireless && restore == null && o.SuperSharp && WifiGuide.Eligible(o) &&
            prefs.GameLooks.Values.Any(x=>x.WifiLimit != null && x.Networks is not { Length:>0 }))
        {
            string? game = await GameTuning.Focus(device,token);
            if (game != null && prefs.GameLooks.TryGetValue(game,out var look) && look.Networks is not { Length:>0 } &&
                look.WifiLimit is { } limit &&
                limit.Limit(o,plan,DateTimeOffset.UtcNow) is { } adjusted && adjusted != plan)
            {
                plan = adjusted;
                wifiCeiling = adjusted;
                learnedLink = null;
                note($"Đã dùng mức Wi-Fi đo riêng cho game · {plan.Mbps} Mbps.");
            }
        }
        if (device.Wireless)
            note($"Wi-Fi · trần {plan.Fps} FPS · {plan.Mbps} Mbps. Nếu hình bị giật, thử hạ bitrate hoặc dùng mạng 5 GHz gần bộ phát.");
        if (o.Suggestion != null)
            note($"Cấu hình từ bài đo · trần {plan.Fps} FPS · {plan.Codec.ToUpperInvariant()} · {plan.Mbps} Mbps.");
        if (o.UseOverlay && phone.Width > 0)
        {
            var channel = new TouchLink(device.Serial, inputSession, msg => ui.BeginInvoke(() =>
            {
                if (!stopping && current == generation)
                {
                    note(msg + " Đang dùng điều khiển mặc định.");
                    Detach();
                    channelBroken = true;
                }
            }), device.Wireless, choice.Settings.FastCable(device));
            try
            {
                await channel.Open(token);
                link = channel;
            }
            catch (Exception e)
            {
                await channel.DisposeAsync();
                if (!token.IsCancellationRequested) note("Chuyển sang điều khiển gốc. " + e.Message);
            }
        }
        else if (o.UseOverlay) note("Không đọc được kích thước Android. Dùng điều khiển gốc.");
        try
        {
            bool fallback = false;
            var startupHistory = choice.History;
            bool tryCable = restore==null && UsbPlayback.Eligible(device,choice.Settings,plan) &&
                prefs.GameLooks.Values.Any(look=>look.Cable!=null);
            bool cableApplied=false;
            bool tryNetwork=device.Wireless && restore==null && WifiExperiment.Eligible(o,plan) &&
                prefs.GameLooks.Values.Any(x=>x.Networks is { Length:>0 });
            Plan? originalWifi=null;
            var baseOptions=o;
            while (!token.IsCancellationRequested)
            {
                next = null;
                var mode = PlayerMode.Pick(o, !classic && !fallback && link != null && !channelBroken);
                if (tryNetwork && mode.Sharp)
                {
                    tryNetwork=false;
                    string? key=await Task.Run(()=>WifiStart.LinkKey(wifiPhone),token);
                    string? game=key==null ? null : await GameTuning.Focus(device,token);
                    token.ThrowIfCancellationRequested();
                    if (game!=null && (choice.Package==null || choice.Package==game) &&
                        prefs.GameLooks.TryGetValue(game,out var saved) && saved.Networks is { } list &&
                        list.FirstOrDefault(x=>x.Matches(key,saved.Apply(baseOptions),plan,DateTimeOffset.UtcNow)) is { } tested &&
                        GraphicsAdapter.ForTrial(GraphicsDevices.List(),o.SharpAdapter,tested.MeasuredGpu) is { } measured)
                    {
                        originalWifi=plan;
                        networkGame=game;
                        networkFilter=tested.Filter;
                        var setting=tested.Selected;
                        plan=plan with { Codec=setting.Codec, Size=setting.Size, Mbps=setting.Mbps };
                        o=o with { Codec=setting.Codec, VideoBuffer=setting.Buffer, SharpAdapter=measured.Key };
                        mode=PlayerMode.Pick(o);
                        wifiCeiling=plan;
                        learnedLink=null;
                        note($"Wi-Fi theo game và mạng · {setting.Label}.");
                    }
                }
                if (tryCable && mode.Sharp)
                {
                    tryCable=false;
                    var game=await GameTuning.Focus(device,token);
                    token.ThrowIfCancellationRequested();
                    if (game!=null && (choice.Package==null || choice.Package==game) &&
                        prefs.GameLooks.TryGetValue(game,out var look) && look.Cable is { } cable &&
                        cable.Apply(device,choice.Settings,plan,look.Usb,DateTimeOffset.UtcNow) is { } tested && tested!=plan &&
                        GraphicsAdapter.ForTrial(GraphicsDevices.List(),o.SharpAdapter,cable.MeasuredGpu) is { } measured)
                    {
                        restore=plan;
                        plan=tested;
                        cableApplied=true;
                        o=o with { Codec=plan.Codec, SharpAdapter=measured.Key };
                        note($"USB theo game · {plan.Codec.ToUpperInvariant()} · {plan.Size} px · {plan.Mbps} Mbps.");
                    }
                }
                if (o.Integrated && !mode.Integrated && !classic) note("Chiếu cửa sổ gốc · chế độ tích hợp cần bộ phím và phiên không ghi hình.");
                var (code, started) = await Play(plan, o, token, fallback, mode, startupHistory);
                startupHistory = null;
                if (token.IsCancellationRequested) break;
                var previousCable = cableFrames.CompleteStart(plan, !started && code==1);
                if (next != null)
                {
                    originalWifi=null;
                    plan = next;
                    o = o with { Codec = plan.Codec, Hardware = plan.Hardware };
                    continue;
                }
                if (previousCable != null)
                {
                    plan = previousCable;
                    note($"Không mở được mức USB nhẹ hơn. Quay về {plan.Size} px · trần {plan.Fps} FPS.");
                    continue;
                }
                if (!started && code == 1 && device.Wireless && wifiRecovery.FailedStart(plan) is { } known)
                {
                    plan = known;
                    o = o with { Codec = plan.Codec, Hardware = plan.Hardware };
                    note($"Mở mức Wi-Fi mới thất bại. Quay về {plan.Mbps} Mbps · {plan.Size} px · {plan.Fps} FPS.");
                    continue;
                }
                if (!started && code==1 && originalWifi!=null)
                {
                    plan=originalWifi;
                    wifiCeiling=plan;
                    originalWifi=null;
                    networkGame=null;
                    networkFilter=null;
                    o=baseOptions;
                    note("Không mở được cấu hình Wi-Fi đã đo. Thử lại với video gốc.");
                    continue;
                }
                if (!started && code==1 && cableApplied && restore!=null)
                {
                    plan=restore;
                    restore=null;
                    cableApplied=false;
                    o=o with { Codec=plan.Codec, SharpAdapter=baseOptions.SharpAdapter };
                    note("Không mở được cấu hình USB của game. Đang thử lại với video gốc.");
                    continue;
                }
                if (!started && mode.Integrated && code == 1)
                {
                    classic = true;
                    note("Không mở được cửa sổ tích hợp. Thử lại cửa sổ gốc với cùng cấu hình video.");
                    continue;
                }
                if (code == 0) break;
                if (started && code == 2) return true;
                if (!started && o.Uhid && code == 1)
                {
                    o = o with { Uhid = false, Mapped = false };
                    note("Không mở được phiên UHID. Thử lại với điều khiển gốc scrcpy.");
                    continue;
                }
                if (!started && code == 1 && restore != null)
                {
                    plan = restore;
                    restore = null;
                    o = o with { Codec = plan.Codec, Hardware = plan.Hardware };
                    note("Auto FPS · không mở được cấu hình thử. Trở về cấu hình đã đo.");
                    continue;
                }
                if (!started && !fallback && code == 1)
                {
                    fallback = true;
                    plan = plan.StartupFallback();
                    note($"Không mở được video. Thử lại H.264, cạnh dài tối đa {plan.Size} px, trần {plan.Fps} FPS, {plan.Mbps} Mbps, không âm thanh.");
                    continue;
                }
                throw new IOException(code == 2 ? "Đã ngắt kết nối điện thoại." : lastError.Length > 0 ? lastError : "Không thể mở video. Kiểm tra quyền USB hoặc đổi codec.");
            }
        }
        finally
        {
            generation++;
            Detach();
            if (link != null) await link.DisposeAsync();
            link = null;
        }
        return false;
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
    async Task<(int, bool)> Play(Plan plan, Options o, CancellationToken token, bool fallback, PlayerMode mode, PlayRun[]? initial)
    {
        string? path = null;
        if (o.Record)
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "BDuongStacks");
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".mkv");
        }
        var watch = Stopwatch.StartNew();
        long? readyMs = null;
        var args = mode.Launch(plan, device.Serial, o, path);
        using var sharp = mode.Sharp ? SharpControl.Create(o.SharpLevel) : null;
        SharpPackage = sharp != null && prefs.GameLooks.Count != 0
            ? choice?.Package ?? await GameTuning.Focus(device, token) : null;
        sharp?.ChangeGame(GameGrade(SharpPackage), true);
        if (mode.Sharp && sharp == null)
        {
            mode = mode with { Sharp = false };
            note("GPU Super Sharp · không tạo được kênh điều khiển. Dùng hình gốc.");
        }
        Process StartVideo()
        {
            if (mode.Sharp)
            {
                try { return Android.Start("BDSharp", args, sharpMap: sharp!.Name, adapter: o.SharpAdapter); }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException)
                {
                    note("GPU Super Sharp · không khởi động được, dùng video gốc.");
                    mode = mode with { Sharp = false };
                }
            }
            return Android.Start("scrcpy", args);
        }
        using var p = StartVideo();
        await using var pc = new PcSampler(p.Id);
        ClearResponses();
        link?.ResetTiming();
        video = p;
        tw = th = 0; size = decoder = lastError = "";
        bool visible = false, warned = false;
        nint displayWindow = 0;
        PlayJournal? journal = null;
        string? linkKey = wirelessHistoryKey;
        // Prime the first lock with the history already read for this foreground app.
        // Only the first playback attempt receives it. Re-read after any restart.
        string? ratePackage = initial != null ? choice?.Package : null;
        PlayRun[] rateHistory = initial ?? [];
        int rateMonitor = initial != null ? o.MonitorHz : 0;
        string renderer = "";
        var policy = new MonitorPolicy();
        var wifiPacing = new WifiPacing();
        cableFrames.ResetWindow();
        var wifiWatch = new WifiWatch();
        bool writePressure = false;
        bool savedWifi = false;
        double? lastFrameAt = null;
        bool silent = false;
        bool CheckWifi() => device.Wireless && measureWifi?.Invoke() == true;
        var stability = new Stability();
        var streamWindow = new StreamWindow();
        Sample? latest = null;
        Latency? latestUsb = null;
        double usbAt = 0;
        void Publish()
        {
            if (latest == null || pulse != null || overlay?.EditorVisible == true) stability.Reset();
            if (latest == null || pulse != null || overlay?.EditorVisible == true) streamWindow.Reset();
            var health = latest != null && pulse == null && overlay?.EditorVisible != true ?
                streamWindow.Add(watch.Elapsed.TotalSeconds, latest, pc.Latest) : null;
            var trend = latest != null && pulse == null && overlay?.EditorVisible != true ?
                stability.Add(watch.Elapsed.TotalSeconds, latest, temp) : null;
            if (device.Wireless)
                writePressure = wifiWatch.Add(link?.WriteTime.Snapshot(), link?.QueueDelay.Snapshot(),
                    trend == null ? null : latest, pc.Latest, watch.Elapsed.TotalSeconds);
            var value = new Live(plan, latest, size, temp, decoder, overlay?.KeyTime.Snapshot(), overlay?.MouseTime.Snapshot(),
                link?.QueueDelay.Snapshot(), responseTimes.Snapshot(), pc.Latest, latestUsb,
                latestUsb == null ? null : Math.Max(0, watch.Elapsed.TotalSeconds - usbAt),
                player == null ? default : mode, renderer, readyMs, overlay?.InputStats(), trend, pulse != null, health, responseGaps.Snapshot(),
                wifiPacing.Last, wifiPacing.Age(watch.Elapsed.TotalSeconds), wifiPacing.Persistent(watch.Elapsed.TotalSeconds),
                device.Wireless ? "wifi" : Diagnostics.IsUsb(device) ? "usb" : "other", writePressure, overlay?.EditorVisible==true, phone.Display);
            player?.UpdateStats(latest?.Rendered, size, renderer.Length == 0 ? "SDL" : renderer, mode.BufferMs,
                device.Wireless ? WifiSignals.Header(value.Wifi,value.WifiAge,sharp?.Enabled==true ? sharp.RecentCost : null) : null, plan.Fps, phone.Display);
            if (pulse != null || overlay?.EditorVisible == true) { journal?.Interrupt(); overlay?.ResetStudy(); }
            else if (!mode.Integrated || player != null) journal?.Add(value, watch.Elapsed.TotalSeconds);
            if (value.Input != null && !value.Probing && overlay?.EditorVisible != true && value.Stats != null)
                overlay?.MonitorRate(value.Input, value.Stats.Rendered, value.Temp, value.Stats.Skipped,
                    value.QueueTime, value.WritePressure || value.WifiPressure || value.Pc is { Cpu:>=80 } or { Gpu:>=90 });
            report(value);
            overlay?.Stats(value);
        }
        void Line(object sender, DataReceivedEventArgs e)
        {
            if (e.Data is not { } s ||
                !(s.Contains(" fps") || s.Contains("Texture") || s.Contains("Renderer:") || s.Contains("Video decoding:") || s.StartsWith("BDSharp: ") || s.Contains("ERROR:"))) return;
            var fps = s.Contains(" fps") ? Sample.Parse(s) : null;
            // Stream statistics must not jump ahead of input or the pending mouse timer.
            var priority = fps == null ? DispatcherPriority.Normal : DispatcherPriority.Background;
            ui.BeginInvoke(priority, () =>
            {
                if (video != p || stopping || next != null) return;
                if (s.Contains("ERROR:")) lastError = s;
                if (s == "BDSharp: sharpen") note("GPU Super Sharp · đang làm nét trên PC.");
                if (s == "BDSharp: bypass") note("GPU Super Sharp · định dạng hoặc GPU chưa hỗ trợ, dùng hình gốc.");
                if (s.Contains("Renderer:") && Regex.Match(s, @"Renderer:\s*([A-Za-z0-9_-]{1,32})") is { Success: true } rm)
                    renderer = rm.Groups[1].Value;
                if (s.Contains("Video decoding:")) decoder = s.Split(':').Last().Trim();
                if (s.Contains("Texture") && Regex.Match(s, @"Texture(?: \([^)]+\))?: (\d+)x(\d+)") is { Success: true } m)
                {
                    if (!int.TryParse(m.Groups[1].Value,out int width) || !int.TryParse(m.Groups[2].Value,out int height) ||
                        width<=0 || height<=0 || (tw==width && th==height)) return;
                    StopProbe();
                    tw=width; th=height;
                    overlay?.ResetGame(); ClearResponses(); policy.Reset(); streamWindow.Reset(); wifiPacing.Reset(); cableFrames.ResetWindow();
                    size = $"{tw} × {th}";
                    overlay?.Display(tw, th);
                    lastFrameAt = null;
                    silent = false;
                    latest = null;
                    Publish();
                }
                if (fps is not { } sample) return;
                if (sample.Rendered > 0)
                {
                    if (silent) note("Đã nhận lại khung hình.");
                    silent = false;
                    lastFrameAt = watch.Elapsed.TotalSeconds;
                }
                latest = sample;
                sharp?.ObservePlay(sample,watch.Elapsed.TotalSeconds,plan.Fps,size,
                    pulse!=null || overlay?.EditorVisible==true);
                Publish();
                if (o.Record || fallback || o.Fps != 0 && !(o.Fps == 120 && (CheckWifi() || learnedLink != null))) return;
                // A restart would dispose the editor and discard unsaved layouts.
                if (overlay?.EditorVisible == true) { policy.Reset(); wifiPacing.Reset(); cableFrames.ResetWindow(); return; }
                if (!CheckWifi() || pulse!=null) wifiPacing.Reset();
                var reason = policy.Observe(sample, temp, watch.Elapsed, plan.Fps, pulse != null, Glass.QuietSession || o.SmartFps && o.FpsGame, pc.Latest);
                if (!mode.Sharp && !savedWifi && !writePressure && learnedLink != null && policy.CanRecover && !wifiPacing.Persistent(watch.Elapsed.TotalSeconds))
                {
                    savedWifi = true;
                    var key = learnedLink;
                    _ = RememberLinkAsync(key);
                }
                bool slowFilter = device.Wireless && sharp?.Enabled == true &&
                    WifiRecovery.FilterBusy(sharp.RecentCost, plan.Fps);
                bool wifiLoss = CheckWifi() && pulse == null && overlay != null && restore == null &&
                    wifiPacing.Observe(sample, plan.Fps, pc.Latest, watch.Elapsed.TotalSeconds,
                        writePressure && plan.Mbps > (plan.Fps >= 90 ? o.UsesWifiProfile ? 12 : 14 : 10), slowFilter);
                // Re-evaluate each sample. Never act on a stale drop streak after unlocking.
                bool defer = policy.DeferRestart(o.FpsGame || Glass.QuietSession || CheckWifi(),
                    overlay?.Busy == true || (device.Wireless || o.UsbFast || o.Competition) && overlay?.RecentInput==true,
                    plan.Fps, watch.Elapsed);
                if (!device.Wireless && cableFrames.Observe(device, phone with { BatteryC=temp }, o, plan, sample,
                    pc.Latest, watch.Elapsed.TotalSeconds, pulse!=null || restore!=null || policy.ThermalLimit ||
                        sharp?.Enabled==true && WifiRecovery.FilterBusy(sharp.RecentCost,plan.Fps),
                    !defer && reason==null && overlay is { Busy:false, InputIdle:true, HasInputFocus:true }) is { } gentle)
                {
                    next = gentle;
                    note($"USB · PC tải cao kèm bỏ khung lặp lại. Mở lại lúc nghỉ ở {gentle.Size} px · giữ trần 120 FPS.");
                    return;
                }
                if (defer)
                {
                    if (reason != null && !warned) { overlay?.Deferred(); warned = true; }
                    return;
                }
                warned = false;
                if (CheckWifi() && !slowFilter && !policy.ThermalLimit && restore == null && pulse == null &&
                    (wifiLoss || reason != null) && wifiRecovery.RejectUnstable(plan,watch.Elapsed.TotalSeconds) is { } prior)
                {
                    next = prior;
                    note($"Mức thử Wi-Fi không ổn định. Trở về {prior.Mbps} Mbps · {prior.Size} px · {prior.Fps} FPS.");
                    return;
                }
                if (!policy.ThermalLimit && CheckWifi() && restore==null && pulse==null &&
                    wifiPacing.Confirming120(plan,o)) return;
                if (!slowFilter && !wifiLoss && reason != null && !policy.ThermalLimit && CheckWifi() && overlay != null && restore == null && pulse == null &&
                    wifiPacing.Confirming(watch.Elapsed.TotalSeconds, pc.Latest) && WifiPacing.Reduce(plan, o) != null)
                    return;
                if (wifiLoss && !policy.ThermalLimit && wifiPacing.Relief(plan,o) is { } lighter && lighter != wifiRecovery.FailedPlan)
                {
                    wifiRecovery.Begin(plan,lighter,false);
                    next = lighter;
                    var cause=wifiPacing.SmallLoss?"Wi-Fi dao động kèm bỏ khung ở cả hai khoảng 10 mẫu. Hạ 1 Mbps, giữ trần 120 FPS.":
                        wifiPacing.Intermittent?"Wi-Fi dao động kèm cụm bỏ khung ở cả hai khoảng đo. Chỉ hạ bitrate.":
                        wifiPacing.Sustained?"Wi-Fi dao động, bỏ 2–5% khung trong 12 mẫu. Chỉ hạ bitrate.":
                        wifiPacing.Recurring?"Wi-Fi dao động, bỏ khung từng đợt. Chỉ hạ bitrate.":"Wi-Fi dao động và bỏ khung kéo dài.";
                    note($"{cause} Mở lại video lúc nghỉ · {lighter.Mbps} Mbps · {lighter.Size} px · trần {lighter.Fps} FPS.");
                    return;
                }
                if (reason == null && restore == null && CheckWifi() && wifiCeiling is { } top &&
                    wifiRecovery.Higher(plan, top, o, policy.CanRecover,
                        wifiPacing.ReadyToRecover(watch.Elapsed.TotalSeconds) && wifiPacing.CleanRecovery(plan.Fps), writePressure,
                        overlay is { Busy: false, InputIdle: true, HasInputFocus: true } && pulse == null, slowFilter) is { } higher)
                {
                    wifiRecovery.Begin(plan,higher,true);
                    next = higher;
                    note($"Wi-Fi ổn định. Thử lại một mức lúc nghỉ · {higher.Size} px · {higher.Mbps} Mbps · trần {higher.Fps} FPS.");
                    return;
                }
                if (o.Fps != 0) return;
                if (reason == null)
                {
                    if (!device.Wireless && !recovered && restore == null && policy.CanRecover)
                    {
                        var upper = Plan.Pick(phone with { BatteryC = temp }, o with { Learned = 0 });
                        if (upper.Fps > plan.Fps)
                        {
                            recovered = true;
                            next = plan.Recover(phone with { BatteryC = temp }, o);
                            if (!mode.Sharp && o.Suggestion == null && journal == null)
                            {
                                prefs.Options = prefs.Options with { Learned = next.Fps < upper.Fps ? next.Fps : 0 };
                                save();
                            }
                            note($"Thiết bị ổn định. Thử lại {next.Fps} FPS, video sẽ mở lại.");
                        }
                    }
                    return;
                }
                bool thermal = policy.ThermalLimit && plan.Fps > 60;
                if (restore is { } original)
                {
                    restore = null;
                    next = thermal ? original.UnderLoad(phone with { BatteryC = temp },
                        o with { Codec = original.Codec, Hardware = original.Hardware }, true) : original;
                    note($"{reason}. Auto FPS trở về cấu hình gốc · trần {next.Fps} FPS.");
                    return;
                }
                next = plan.UnderLoad(phone with { BatteryC = temp }, o, thermal);
                if (!mode.Sharp && !device.Wireless && o.Suggestion == null && journal == null && !thermal && next.Fps < plan.Fps)
                {
                    prefs.Options = prefs.Options with { Learned = next.Fps };
                    save();
                }
                string target = next.Fps == plan.Fps ? $"giảm cạnh dài xuống {next.Size} px, giữ trần {next.Fps} FPS" :
                    $"giảm trần xuống {next.Fps} FPS";
                note($"{reason}. Auto sẽ {target} và mở lại video.");
            });
        }
        async Task RememberLinkAsync(string key)
        {
            if (await Task.Run(() => WifiStart.LinkKey(wifiPhone)) != key || video != p || stopping ||
                token.IsCancellationRequested || next != null || !policy.CanRecover) return;
            prefs.Options = prefs.Options with
            {
                WifiHistory = WifiGuide.Remember(prefs.Options.WifiHistory, key, plan, DateTimeOffset.UtcNow)
            };
            save();
        }
        p.OutputDataReceived += Line;
        p.ErrorDataReceived += Line;
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        Publish();
        var readTemp = TimeSpan.Zero;
        Task<string>? battery = null;
        var readFocus = TimeSpan.Zero;
        Task<string>? focus = null;
        Task<Latency?>? echo = null;
        CancellationTokenSource? wifiStop = null;
        CancellationTokenSource? usbStop = null;
        long usbStart = 0, wifiStart = 0;
        var nextUsbProbe = TimeSpan.FromSeconds(3);
        using var poll = CancellationTokenSource.CreateLinkedTokenSource(token);
        try
        {
            while (!p.HasExited && !token.IsCancellationRequested && next == null)
            {
                if (!visible)
                {
                    p.Refresh();
                    var hwnd = p.MainWindowHandle;
                    if (hwnd != 0 && tw > 0)
                    {
                        if (mode.Integrated)
                        {
                            if (link == null || channelBroken) return (1, false);
                            player = new PlayerWindow(Stop);
                            if (!player.Attach(hwnd, p.Id, tw, th, o.Stretch)) return (1, false);
                            note(mode.Label() + " · F11 toàn màn hình.");
                        }
                        visible = true;
                        displayWindow = player?.Handle ?? hwnd;
                        if (choice is { Track: true } && !fallback && !mode.Sharp)
                            journal = new PlayJournal(sessionId, phone, plan, choice.Package, o.MonitorHz, mode, inputSession);
                        else if (linkKey != null && !fallback && !mode.Sharp && mode.Integrated)
                            journal = new PlayJournal(sessionId, phone, plan, null, o.MonitorHz, mode, inputSession);
                        if (link != null && !channelBroken)
                        {
                            overlay = new(hwnd, phone, prefs, link, o.Stretch, save, plan.Fps, player, mode.Sharp ? sharp : null);
                            overlay.SmartRate = journal != null && !device.Wireless && o.SmartFps && o.FpsGame;
                            if (device.Wireless && o.WifiAimAuto && o.FpsGame) overlay.WirelessAim=new();
                            if (journal != null && !device.Wireless)
                                overlay.SelectRate = (setup, baseline, allowWorker) => MousePolicy.Decide(baseline, setup, phone with { BatteryC = temp },
                                    rateMonitor, plan, mode, size.Replace(" × ", "x"), rateHistory, DateTimeOffset.UtcNow, allowWorker);
                            overlay.RequestStop += Stop;
                            overlay.ResponseMeasured += (ms, gap) =>
                            {
                                responseTimes.Observe(ms);
                                responseGaps.Observe(gap);
                                note($"Tạo chạm → đổi màu ≈ {ms:0.#} ms · {responseTimes.Snapshot()}");
                            };
                            overlay.Display(tw, th);
                            if (ratePackage != null && overlay.TrackPackage) overlay.ObservePackage(ratePackage);
                            player?.UpdateStats(null, size, renderer.Length == 0 ? "SDL" : renderer, mode.BufferMs);
                        }
                        CheckTemperature(o);
                        readyMs = watch.ElapsedMilliseconds;
                        pulseWindow = displayWindow;
                        pulsePid = player == null ? p.Id : Environment.ProcessId;
                    }
                    if (watch.Elapsed.TotalSeconds > 25 && !visible)
                    {
                        if (mode.Integrated) return (1, false);
                        throw new IOException("Không nhận được hình sau 25 giây. Kiểm tra Android hoặc đổi cấu hình video.");
                    }
                }
                else player?.ArrangeVideo();
                if (focus is { IsCompleted: true })
                {
                    var active = focus.IsCompletedSuccessfully ? ForegroundApp.Parse(focus.Result) : null;
                    if (sharp != null && prefs.GameLooks.Count > 0 && active != null && active != SharpPackage)
                    {
                        SharpPackage = active;
                        sharp.ChangeGame(GameGrade(active));
                    }
                    if (overlay?.TrackPackage == true) overlay.ObservePackage(active);
                    if (journal != null && linkKey != null && await Task.Run(() => WifiStart.LinkKey(wifiPhone)) != linkKey)
                    {
                        // A route change invalidates the entire stream, including completed segments.
                        journal = null;
                        wirelessHistoryKey = null;
                        note("Mạng đã thay đổi. Bỏ qua lịch sử Wi-Fi của luồng này.");
                    }
                    if (journal != null && visible)
                    {
                        int refresh = MonitorRate.Read(displayWindow);
                        if (rateMonitor != refresh || active != ratePackage) { overlay?.ResetGame(); ClearResponses(); }
                        rateMonitor = refresh;
                        journal.Observe(active, rateMonitor);
                        if (active != ratePackage)
                        {
                            ratePackage = active;
                            rateHistory = [];
                            if (active != null && !device.Wireless) rateHistory = await Task.Run(() => PlayJournal.Store.Read(device.Serial, active));
                        }
                    }
                    _ = focus.Exception;
                    focus = null;
                    readFocus = watch.Elapsed + TimeSpan.FromSeconds(2);
                }
                if ((overlay?.TrackPackage == true || journal != null && visible ||
                    mode.Sharp && prefs.GameLooks.Count > 0 && overlay is { HasInputFocus: true }) &&
                    focus == null && watch.Elapsed >= readFocus)
                    focus = Android.Adb(poll.Token, "-s", device.Serial, "shell", "dumpsys window | grep mCurrentFocus=");
                bool checkUsb = Diagnostics.IsUsb(device) && measureUsb?.Invoke() == true;
                bool checkWifi = CheckWifi();
                if (mode.Sharp && visible && sharp != null &&
                    sharp.Protect(watch.Elapsed.TotalSeconds, plan.Fps,
                        latest is { Skipped: > 0 } && lastFrameAt is { } recent && watch.Elapsed.TotalSeconds - recent < 1.5,
                        prefs.Options.ProtectSharp,
                        latest != null && latest.Rendered>=plan.Fps*.95 && temp is >0 and <40 && !writePressure &&
                            lastFrameAt is { } atFrame && watch.Elapsed.TotalSeconds-atFrame<1.5,
                        overlay is { Busy:false, RecentInput:false, EditorVisible:false } && pulse==null))
                {
                    note($"{sharp.Label} · mẫu GPU gần nhất {sharp.CostUs / 1000d:0.00} ms.");
                    overlay?.SharpPaused();
                }
                var rest = checkWifi && visible && pulse == null && overlay is { EditorVisible: false, HasInputFocus: true }
                    ? overlay.WifiRest : default;
                bool wifiIdle = rest.Free && (rest.Input == 0 || Stopwatch.GetElapsedTime(rest.Input).TotalSeconds >= 3);
                long wifiActivity = link?.Activity ?? 0;
                bool wifiDue = WifiSchedule.CanStart(Environment.TickCount64, rest.Free, wifiActivity, rest.Input);
                if (!silent && lastFrameAt is { } at && WifiPacing.Silent(watch.Elapsed.TotalSeconds - at,
                    overlay?.RecentInput == true, visible, pulse != null || overlay?.EditorVisible == true))
                {
                    silent = true;
                    note("Đang điều khiển nhưng hơn 4 giây chưa có báo cáo khung hình mới. Kiểm tra màn hình điện thoại và kết nối nếu hình đứng.");
                }
                if (!wifiIdle || wifiStart != (link?.Activity ?? 0)) wifiStop?.Cancel();
                bool usbIdle = checkUsb && visible && pulse == null && overlay?.Busy != true &&
                    overlay?.EditorVisible != true && overlay?.RecentInput != true;
                if (!usbIdle || usbStart != (link?.Activity ?? 0)) usbStop?.Cancel();
                if (!checkWifi) wifiPacing.Reset();
                if (!checkUsb) latestUsb = null;
                if (echo is { IsCompleted: true })
                {
                    latestUsb = usbStop is { IsCancellationRequested:false } && usbIdle && echo.IsCompletedSuccessfully
                        ? echo.Result : null;
                    bool interrupted = usbStop is { IsCancellationRequested:true } || wifiStop is { IsCancellationRequested:true };
                    usbStop?.Dispose();
                    usbStop = null;
                    if (wifiStop != null)
                    {
                        WifiSchedule.Finish(Environment.TickCount64, interrupted);
                        if (!wifiStop.IsCancellationRequested)
                            wifiPacing.Record(echo.IsCompletedSuccessfully ? echo.Result : null, watch.Elapsed.TotalSeconds);
                        wifiStop.Dispose();
                        wifiStop = null;
                    }
                    usbAt = watch.Elapsed.TotalSeconds;
                    if (PlayPolicy.Unsteady(latestUsb)) note("Khứ hồi USB dao động trên 5 ms giữa trung vị và p95. Thử lại với cổng USB trực tiếp.");
                    _ = echo.Exception;
                    echo = null;
                    nextUsbProbe = watch.Elapsed + TimeSpan.FromSeconds(interrupted ? 5 : 30);
                }
                if (usbIdle && echo == null && watch.Elapsed >= nextUsbProbe)
                {
                    var channel = link;
                    long start = usbStart = channel?.Activity ?? 0;
                    usbStop = CancellationTokenSource.CreateLinkedTokenSource(poll.Token);
                    echo = Diagnostics.Echo(device.Serial, usbStop.Token, interrupted: () => (channel?.Activity ?? 0) != start);
                }
                else if (wifiDue && wifiIdle && echo == null && wifiActivity == (link?.Activity ?? 0) && overlay?.WifiRest == rest)
                {
                    var channel=link;
                    long start = wifiStart = wifiActivity;
                    WifiSchedule.Begin();
                    wifiStop = CancellationTokenSource.CreateLinkedTokenSource(poll.Token);
                    echo = Diagnostics.Echo(device.Serial, wifiStop.Token, interrupted: () => (channel?.Activity ?? 0)!=start);
                }
                if (battery is { IsCompleted: true })
                {
                    if (battery.IsCompletedSuccessfully) { temp = Phone.Temperature(battery.Result); if (visible) CheckTemperature(o); }
                    else _ = battery.Exception;
                    battery = null;
                }
                if (watch.Elapsed > readTemp && battery == null)
                {
                    readTemp = watch.Elapsed + TimeSpan.FromSeconds(10);
                    battery = Android.Adb(token, "-s", device.Serial, "shell", "dumpsys", "battery");
                }
                await Task.Delay(120);
            }
        }
        finally
        {
            poll.Cancel();
            Detach();
            if (echo != null) await ((Task)echo).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            WifiSchedule.Finish(Environment.TickCount64, true);
            wifiStop?.Dispose();
            usbStop?.Dispose();
            if (focus != null) await ((Task)focus).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            await Android.Stop(p);
            await p.WaitForExitAsync();
            await Dispatcher.Yield(DispatcherPriority.Background);
            video = null;
            if (journal != null && !device.Wireless) await journal.Save(device.Serial, note);
            else if (journal != null && linkKey != null && prefs.Options.WifiPlayHistory &&
                linkKey == await Task.Run(() => WifiStart.LinkKey(wifiPhone)))
                await journal.Save(linkKey, note, PlayJournal.Wireless);
        }
        return (p.ExitCode, visible);
    }
}
