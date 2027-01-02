using BDuong;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace BDuongStacks;

internal partial class Session
{
    async Task<(int, bool)> Play(Plan plan, Options o, CancellationToken token, bool fallback, PlayerMode mode, PlayRun[]? initial)
    {
        string? path = null;
        if (o.Record)
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), "BDuongStacks");
            Directory.CreateDirectory(folder);
            path = Path.Combine(folder, DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".mkv");
        }
        long clockOrigin=Stopwatch.GetTimestamp();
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
        string? focusKey = null;
        long focusAt = 0;
        SharpPlayComparison? study=null;
        double studyStart=0,displayAt=double.NegativeInfinity,temperatureAt=double.NegativeInfinity;
        double FreshTemperature() => MonitorPolicy.CurrentTemperature(temp,temperatureAt,watch.Elapsed.TotalSeconds);
        double batteryRequested=double.NegativeInfinity;
        int studyHz=0;
        var previousSample = inputSession.Mark();
        long previousTicks = Stopwatch.GetTimestamp();
        bool roomToRaise = false, renderedInRun = false;
        int journalChannel = channelEpoch;
        void Publish(long received=0, SessionLatency.Cursor cursor=default)
        {
            if (latest == null || pulse != null || overlay?.EditorVisible == true) stability.Reset();
            if (latest == null || pulse != null || overlay?.EditorVisible == true) streamWindow.Reset();
            var health = latest != null && pulse == null && overlay?.EditorVisible != true ?
                streamWindow.Add(watch.Elapsed.TotalSeconds, latest, pc.Latest) : null;
            var trend = latest != null && pulse == null && overlay?.EditorVisible != true ?
                stability.Add(watch.Elapsed.TotalSeconds, latest, FreshTemperature()) : null;
            int playerHz = MonitorRate.Read(displayWindow, out nint monitor);
            if (received!=0 && latest!=null && study is {Complete:false} && sharp?.Comparison==study)
            {
                var now=watch.Elapsed.TotalSeconds;
                string? game=Environment.TickCount64-focusAt<=5000 ? focusKey : null;
                int hz=now-displayAt<=30 ? studyHz : 0;
                double temperature=FreshTemperature();
                // Allow initial reads to finish. Missing evidence after that
                // still permits raw statistics, never a qualified comparison.
                if (now-studyStart>=5 || game!=null && hz>0 && temperature>0)
                    sharp.ObservePlay(latest,received/(double)Stopwatch.Frequency,plan.Fps,size,
                        pulse!=null || overlay?.EditorVisible==true || Stopwatch.GetElapsedTime(received).TotalSeconds>.5,
                        new(game,hz,playerHz,monitor,temperature));
            }
            double? queueAge=null, writeAge=null;
            Latency? queueInterval=null,writeInterval=null;
            var freshQueue=link?.QueueDelay.Recent(out queueAge,out _,out queueInterval,device.Wireless);
            var freshWrite=link?.WriteTime.Recent(out writeAge,out _,out writeInterval,device.Wireless);
            if (device.Wireless)
                writePressure = wifiWatch.Add(writeInterval,queueInterval,
                    trend == null ? null : latest, pc.Latest, watch.Elapsed.TotalSeconds);
            roomToRaise = health?.RoomToRaise(plan.Fps,freshQueue,freshWrite) == true;
            if (health!=null && o.Fps==0 && !o.Record && !fallback)
            {
                string age = writeAge.HasValue ? $"lần ghi gần nhất cách {writeAge:0.#} s" : "chưa có mẫu ghi";
                double freshC=FreshTemperature();
                var target=CheckWifi() ? wifiCeiling?.Current(phone,o,freshC) : null;
                bool wifiTrial=target!=null && (plan!=target || wifiCeiling?.Thermal==true && freshC is not (>0 and <40));
                bool usbTrial=!device.Wireless && usbRecovery.HasPath;
                string? wait=wifiTrial ? wifiRecovery.LimitHint(plan,target!)
                    : usbTrial ? usbRecovery.TrialLimit : null;
                if ((wifiTrial || usbTrial) && wait==null)
                {
                    wait=freshC is not (>0 and <40) ? "chờ nhiệt độ pin mới dưới 40 °C" :
                        usbTrial && usbRecovery.AtCoolingLimit(phone with { BatteryC=freshC },o,plan)
                            ? "đã đạt trần USB của thiết bị hoặc cấu hình" :
                        !policy.CanRecover ? "chờ 90 giây ổn định" :
                        sharp?.Enabled==true && WifiRecovery.FilterBusy(sharp.RecentCost,plan.Fps) ? "chờ giảm tải GPU" :
                        overlay?.Busy==true ? "nhấn F1 hiện chuột rồi nghỉ tay để thử tăng" :
                        overlay is not { InputIdle:true,HasInputFocus:true } ? "chờ nghỉ trong cửa sổ chiếu" :
                        wifiTrial ? wifiPacing.RecoveryWait(watch.Elapsed.TotalSeconds,plan.Fps) : null;
                }
                string why = wait!=null ? wait : !health.RoomToRaise(plan.Fps,null,null) ? "chờ hình ổn định" :
                    !roomToRaise ? "chờ giảm trễ điều khiển" :
                    queueAge>30 || writeAge>30 ? "bỏ qua số liệu quá 30 s" :
                    freshWrite is not { Count:>=30 } ? "chưa đủ 30 lần ghi mới" : "hình và điều khiển ổn định";
                health=health with { RecoveryHint=$"{age} · {why}" };
            }
            var sampleEnd = received==0 ? inputSession.Mark() : cursor;
            long endTicks = received==0 ? Stopwatch.GetTimestamp() : received;
            var value = new Live(plan, latest, size, FreshTemperature(), decoder, overlay?.KeyTime.Snapshot(), overlay?.MouseTime.Snapshot(),
                link?.QueueDelay.Snapshot(), responseTimes.Snapshot(), pc.Latest, latestUsb,
                latestUsb == null ? null : Math.Max(0, watch.Elapsed.TotalSeconds - usbAt),
                player == null ? default : mode, renderer, readyMs, overlay?.InputStats(), trend, pulse != null, health, responseGaps.Snapshot(),
                wifiPacing.Last, wifiPacing.Age(watch.Elapsed.TotalSeconds), wifiPacing.Persistent(watch.Elapsed.TotalSeconds),
                device.Wireless ? "wifi" : Diagnostics.IsUsb(device) ? "usb" : "other", writePressure, overlay?.EditorVisible==true, phone.Display,
                playerHz,monitor,mode.Sharp ? sharp?.SnapshotFilter() : null,
                Environment.TickCount64-focusAt <= 5000 ? focusKey : null, previousSample, sampleEnd,previousTicks,endTicks,videoRuns);
            previousSample = sampleEnd;
            previousTicks = endTicks;
            player?.UpdateStats(latest?.Rendered, size, renderer.Length == 0 ? "SDL" : renderer, mode.BufferMs,
                device.Wireless ? WifiSignals.Header(value.Wifi,value.WifiAge,sharp?.Enabled==true ? sharp.RecentCost : null) : null, plan.Fps, phone.Display);
            // The next channel has its own timing windows. Never mix their marks.
            if (Reopening || journalChannel != channelEpoch) { journalChannel = channelEpoch; journal?.Interrupt(); }
            else if (pulse != null || overlay?.EditorVisible == true) { journal?.Interrupt(); overlay?.ResetStudy(); }
            else if (!mode.Integrated || player != null) journal?.Add(value, Stopwatch.GetElapsedTime(clockOrigin,endTicks).TotalSeconds,overlay?.JournalTimes);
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
            long received = fps==null ? 0 : Stopwatch.GetTimestamp();
            var cursor = fps==null ? default : inputSession.Mark();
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
                    // Count a new player once it actually displays video.
                    // A resize or pause in this same player is not a restart.
                    if (!renderedInRun) { videoRuns++; renderedInRun=true; }
                    if (silent) note("Đã nhận lại khung hình.");
                    silent = false;
                    lastFrameAt = watch.Elapsed.TotalSeconds;
                }
                latest = sample;
                Publish(received,cursor);
                if (o.Record || fallback || o.Fps != 0 && !(o.Fps == 120 && (CheckWifi() || learnedLink != null))) return;
                // A restart would dispose the editor and discard unsaved layouts.
                if (overlay?.EditorVisible == true) { policy.Reset(); wifiPacing.Reset(); cableFrames.ResetWindow(); return; }
                if (!CheckWifi() || pulse!=null) wifiPacing.Reset();
                var reason = policy.Observe(sample, temp, watch.Elapsed, plan.Fps, pulse != null, Glass.QuietSession || o.SmartFps && o.FpsGame,
                    pc.Latest,temperatureAt);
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
                    usbRecovery.Reduced(device,o,plan,gentle);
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
                    FreshTemperature() is >0 and <40 &&
                    wifiRecovery.Higher(plan, top.Current(phone,o,FreshTemperature()), o, policy.CanRecover && roomToRaise,
                        wifiPacing.ReadyToRecover(watch.Elapsed.TotalSeconds) && wifiPacing.CleanRecovery(plan.Fps), writePressure,
                        overlay is { Busy: false, InputIdle: true, HasInputFocus: true } && pulse == null,
                    slowFilter,top.Thermal) is { } higher)
                {
                    wifiRecovery.Begin(plan,higher,true);
                    next = higher;
                    note($"Wi-Fi ổn định. Thử lại một mức lúc nghỉ · {higher.Size} px · {higher.Mbps} Mbps · trần {higher.Fps} FPS.");
                    return;
                }
                if (o.Fps != 0) return;
                if (reason == null)
                {
                    if (!device.Wireless && restore == null && policy.CanRecover && roomToRaise &&
                        (overlay == null || overlay is { Busy:false, InputIdle:true, HasInputFocus:true }) &&
                        !(sharp?.Enabled == true && WifiRecovery.FilterBusy(sharp.RecentCost,plan.Fps)))
                    {
                        var upper = Plan.Pick(phone with { BatteryC = temp }, o with { Learned = 0 });
                        bool idle=pulse==null && overlay is { Busy:false, InputIdle:true, HasInputFocus:true };
                        var higherUsb = usbRecovery.AfterCooling(device,o,phone with { BatteryC=FreshTemperature() },
                            plan,policy.CanRecover && roomToRaise,idle) ??
                            usbRecovery.TryRaise(device,o,plan,upper,policy.CanRecover && roomToRaise,idle);
                        if (higherUsb!=null || !usbRecovery.HasPath && !recovered && upper.Fps > plan.Fps)
                        {
                            next = higherUsb ?? plan.Recover(phone with { BatteryC = temp }, o);
                            recovered |= next.Fps>plan.Fps;
                            if (!usbRecovery.ThermalTrial && next.Fps>plan.Fps && !mode.Sharp && o.Suggestion == null && journal == null)
                            {
                                prefs.Options = prefs.Options with { Learned = next.Fps < upper.Fps ? next.Fps : 0 };
                                save();
                            }
                            note($"Thiết bị ổn định. Thử lại {next.Size} px · {next.Mbps} Mbps · trần {next.Fps} FPS, video sẽ mở lại.");
                        }
                    }
                    return;
                }
                bool thermal = policy.ThermalLimit && plan.Fps > 60;
                if (thermal && device.Wireless) wifiRecovery.ThermalCut();
                if (thermal && !device.Wireless) usbRecovery.ThermalCut(device,o,restore ?? plan);
                if (restore is { } original)
                {
                    restore = null;
                    next = thermal ? original.UnderLoad(phone with { BatteryC = temp },
                        o with { Codec = original.Codec, Hardware = original.Hardware }, true) : original;
                    note($"{reason}. Auto FPS trở về cấu hình gốc · trần {next.Fps} FPS.");
                    return;
                }
                if (!device.Wireless && !thermal && usbRecovery.Reject(plan) is { } previousUsb)
                {
                    next=previousUsb;
                    if (!usbRecovery.ThermalTrial && next.Fps<plan.Fps && !mode.Sharp && journal==null)
                    {
                        prefs.Options=prefs.Options with { Learned=next.Fps };
                        save();
                    }
                    note($"USB chưa ổn định. Trở về {next.Size} px · {next.Mbps} Mbps · trần {next.Fps} FPS và ngừng thử tăng.");
                    return;
                }
                next = plan.UnderLoad(phone with { BatteryC = temp }, o, thermal);
                if (!thermal) usbRecovery.Reduced(device,o,plan,next);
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
                token.IsCancellationRequested || next != null || !policy.CanRecover || FreshTemperature() is not (>0 and <40)) return;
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
        Task<int>? displayRead=null;
        SharpPlayComparison? readingFor=null;
        async Task<int> ReadDisplay()
        {
            using var timeout=CancellationTokenSource.CreateLinkedTokenSource(poll.Token);
            timeout.CancelAfter(1500);
            try
            {
                var output=await Android.Adb(timeout.Token,"-s",device.Serial,"shell","dumpsys","display").ConfigureAwait(false);
                return DisplayRate.Parse(output).Current;
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or TimeoutException or System.ComponentModel.Win32Exception)
            { return 0; }
        }
        try
        {
            while (!p.HasExited && !token.IsCancellationRequested && next == null)
            {
                if (!visible)
                {
                    p.Refresh();
                    var hwnd = p.MainWindowHandle;
                    if (hwnd != 0 && tw > 0 && !Reopening)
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
                        if (choice is { Track: true } && !device.Wireless && !fallback && o.AllowJournal(false,mode.Sharp))
                            journal = new PlayJournal(sessionId, phone, plan, choice.Package, o.MonitorHz, mode, inputSession);
                        else if (linkKey != null && !fallback && o.AllowJournal(true,mode.Sharp) && mode.Integrated)
                            journal = new PlayJournal(sessionId, phone, plan, null, o.MonitorHz, mode, inputSession);
                        if (link != null && !channelBroken)
                        {
                            overlay = new(hwnd, phone, prefs, link, o.Stretch, save, plan.Fps, player, mode.Sharp ? sharp : null)
                                { SaveLive=SaveLive };
                            overlay.SmartRate = journal != null && !mode.Sharp && !device.Wireless && o.SmartFps && o.FpsGame;
                            if (device.Wireless && o.WifiAimAuto && o.FpsGame) overlay.WirelessAim=new();
                            if (journal != null && !mode.Sharp && !device.Wireless)
                                overlay.SelectRate = (setup, baseline, allowWorker) => MousePolicy.Decide(baseline, setup, phone with { BatteryC = FreshTemperature() },
                                    rateMonitor, plan, mode, size.Replace(" × ", "x"), rateHistory, DateTimeOffset.UtcNow, allowWorker);
                            overlay.RequestStop += Stop;
                            overlay.ResponseMeasured += (ms, gap, pressedAt) =>
                            {
                                responseTimes.Observe(ms);
                                journal?.RecordResponse(pressedAt,ms);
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
                var requested=visible && sharp?.Comparison is {Complete:false} pending ? pending : null;
                if (study!=requested)
                {
                    study=requested;
                    studyStart=watch.Elapsed.TotalSeconds;
                    studyHz=0;
                    displayAt=double.NegativeInfinity;
                }
                if (displayRead is { IsCompleted:true })
                {
                    if (study!=null && study==readingFor)
                    {
                        studyHz=displayRead.IsCompletedSuccessfully ? displayRead.Result : 0;
                        displayAt=watch.Elapsed.TotalSeconds;
                    }
                    _=displayRead.Exception;
                    displayRead=null;
                    readingFor=null;
                }
                if (study!=null && displayRead==null && watch.Elapsed.TotalSeconds-displayAt>=20)
                {
                    readingFor=study;
                    displayRead=ReadDisplay();
                }
                if (focus is { IsCompleted: true })
                {
                    var active = focus.IsCompletedSuccessfully ? ForegroundApp.Parse(focus.Result) : null;
                    focusKey = active == null ? null : Profiles.Key(active);
                    focusAt = Environment.TickCount64;
                    if (sharp != null && prefs.GameLooks.Count > 0 && active != null && active != SharpPackage)
                    {
                        SharpPackage = active;
                        sharp.ChangeGame(GameGrade(active));
                    }
                    overlay?.ObserveGame(active);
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
                            if (active != null && !mode.Sharp && !device.Wireless) rateHistory = await Task.Run(() => PlayJournal.Store.Read(device.Serial, active));
                        }
                    }
                    _ = focus.Exception;
                    focus = null;
                    readFocus = watch.Elapsed + TimeSpan.FromSeconds(2);
                }
                if (focus == null && (overlay?.NeedsGame == true || watch.Elapsed >= readFocus &&
                    (study!=null || overlay?.TrackPackage == true || journal != null && visible || visible && (CheckingPlayback || Environment.TickCount64 < checkGameUntil) ||
                    mode.Sharp && prefs.GameLooks.Count > 0 && overlay is { HasInputFocus: true })))
                    focus = Android.Adb(poll.Token, "-s", device.Serial, "shell", "dumpsys window | grep mCurrentFocus=");
                bool checkUsb = Diagnostics.IsUsb(device) && measureUsb?.Invoke() == true;
                bool checkWifi = CheckWifi();
                if (mode.Sharp && visible && sharp != null &&
                    sharp.Protect(watch.Elapsed.TotalSeconds, plan.Fps,
                        latest is { Skipped: > 0 } && lastFrameAt is { } recent && watch.Elapsed.TotalSeconds - recent < 1.5,
                        prefs.Options.ProtectSharp,
                        latest != null && latest.Rendered>=plan.Fps*.95 && FreshTemperature() is >0 and <40 && !writePressure &&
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
                    double reading=battery.IsCompletedSuccessfully ? Phone.Temperature(battery.Result) : 0;
                    if (reading is >0 and <100)
                    {
                        temp=reading;
                        temperatureAt=batteryRequested;
                        if (visible) CheckTemperature(o);
                    }
                    else { temperatureAt=double.NegativeInfinity; _ = battery.Exception; }
                    battery = null;
                }
                if (watch.Elapsed > readTemp && battery == null)
                {
                    readTemp = watch.Elapsed + TimeSpan.FromSeconds(10);
                    batteryRequested=watch.Elapsed.TotalSeconds;
                    battery = Android.Adb(token, "-s", device.Serial, "shell", "dumpsys", "battery");
                }
                await Task.Delay(120);
            }
        }
        finally
        {
            poll.Cancel();
            if (displayRead!=null) await ((Task)displayRead).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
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
            if (journal != null && !device.Wireless && prefs.Options.AllowJournal(false,mode.Sharp))
                await journal.Save(device.Serial, note, PlayJournal.For(false,mode.Sharp));
            else if (journal != null && linkKey != null && prefs.Options.AllowJournal(true,mode.Sharp) &&
                linkKey == await Task.Run(() => WifiStart.LinkKey(wifiPhone)))
                await journal.Save(linkKey, note, PlayJournal.For(true,mode.Sharp));
        }
        return (p.ExitCode, visible);
    }
}
