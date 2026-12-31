using BDuong;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Threading;

namespace BDuongStacks;

internal partial class Session
{
    async Task<bool> Connected(CancellationToken token)
    {
        int current = ++generation;
        var display = MonitorRate.Current(Application.Current.MainWindow);
        // Auto gets one bounded refresh, including an unknown initial mode. No in-game polling.
        if (prefs.Options.Fps==0)
        {
            using var refresh=CancellationTokenSource.CreateLinkedTokenSource(token);
            refresh.CancelAfter(1500);
            try
            {
                var snapshot=DisplayRate.Parse(await Android.Adb(refresh.Token,"-s",device.Serial,"shell","dumpsys","display"));
                phone=snapshot.Refresh(phone);
                note(snapshot.Current>0 ? $"Đọc lại lúc {DateTime.Now:HH:mm:ss} · {phone.Display.Label}." :
                    "Chưa xác định được tần số mới. Auto giữ dữ liệu lúc kết nối nếu có.");
            }
            catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                note("Chưa đọc lại được tần số. Dùng thông tin lúc kết nối.");
            }
        }
        choice = await GameTuning.Resolve(device, phone, prefs.Options with { MonitorHz = display }, token);
        var o = choice.Settings.ForPlayback(device);
        wirelessHistoryKey = null;
        if (device.Wireless && o.AllowJournal(true,o.SuperSharp) && o.UseOverlay && o.Integrated)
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
        restore = choice.Restore;
        Glass.QuietSession = o.Competition || VideoPolicy.LowDelay(o.Preset) || VideoPolicy.FpsProfile(o.Preset);
        if (choice.Hint.Length > 0) note(choice.Hint);
        if (display > 0) note($"Màn hình Windows · {display} Hz" + (Glass.QuietSession ? " · giảm chuyển động khi thi đấu" : ""));
        token.ThrowIfCancellationRequested();
        var plan = Plan.Pick(phone, o);
        if (!device.Wireless && restore==null) usbRecovery.Start(device,o,phone,plan);
        networkGame=null;
        networkFilter=null;
        learnedLink = null;
        wifiCeiling = WifiCeiling.AtStart(phone,o,plan);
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
                wifiCeiling = new(adjusted);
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
            channelLife = CancellationTokenSource.CreateLinkedTokenSource(token);
            try
            {
                link = await OpenChannel(o, token);
                Settle(link);
                // A failure notice that ran before this assignment had no owner.
                if (link.Failed) ChannelLost(link, "Đã mất kênh cảm ứng.", o);
            }
            catch (Exception e)
            {
                if (!token.IsCancellationRequested) note("Chuyển sang điều khiển gốc. " + e.Message);
            }
        }
        else if (o.UseOverlay) note("Không đọc được kích thước Android. Dùng điều khiển gốc.");
        bool lost = false, settling = current > 1;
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
                        wifiCeiling=new(plan);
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
                if (token.IsCancellationRequested) break;
                // A phone that has just come back may refuse its first video. That says nothing
                // about the settings, so try them once more before stepping anything down.
                if (settling && !started && code == 1 && next == null)
                {
                    settling = false;
                    note("Điện thoại vừa trở lại, video chưa mở được. Thử lại với cùng cấu hình.");
                    await Task.Delay(1500, token);
                    continue;
                }
                settling = false;
                startupHistory = null;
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
                    usbRecovery.InvalidatePath();
                    plan = previousCable;
                    note($"Không mở được mức USB nhẹ hơn. Quay về {plan.Size} px · trần {plan.Fps} FPS.");
                    continue;
                }
                if (!started && code==1 && !device.Wireless && usbRecovery.Reject(plan) is { } safeUsb)
                {
                    if (!usbRecovery.ThermalTrial && plan.Fps>safeUsb.Fps && !mode.Sharp && !o.Record && o.Suggestion==null && choice is { Track:false })
                    {
                        prefs.Options=prefs.Options with { Learned=safeUsb.Fps };
                        save();
                    }
                    plan=safeUsb;
                    note($"Không mở được mức USB mới. Quay về {plan.Size} px · {plan.Mbps} Mbps.");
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
                    wifiCeiling=new(plan);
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
                // A link that flaps while recovering drops before its first frame.
                if (code == 2 && (started || reconnects.Used > 0)) return lost = true;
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
            Detach();
            channelLife?.Cancel();
            if (reopening != null) await reopening.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);
            reopening = null;
            channelLife?.Dispose(); channelLife = null;
            if (link != null)
            {
                await link.DisposeAsync();
                if (lost || link.Failed) Remember(link);
            }
            link = null;
        }
        return false;
    }
}
