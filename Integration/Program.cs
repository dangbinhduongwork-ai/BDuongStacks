using BDuong;
using BDuongStacks;
using System.IO;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Runtime.InteropServices;
using System.Windows.Interop;

internal static class Program
{
    [StructLayout(LayoutKind.Sequential)] struct Pixel { public int X, Y; }
    [DllImport("user32")] static extern nint WindowFromPoint(Pixel point);
    [DllImport("user32")] static extern void SwitchToThisWindow(nint window, bool altTab);
    [DllImport("user32")] static extern nint GetDC(nint window);
    [DllImport("user32")] static extern int ReleaseDC(nint window, nint dc);
    [DllImport("gdi32")] static extern uint GetPixel(nint dc, int x, int y);

    // Only the synthetic, solid-color test video under our own foreground overlay.
    static uint FixtureColor(Overlay window)
    {
        if (!File.Exists(Android.Tool("fixture-only")) || !window.HasInputFocus) throw new Exception("Fixture focus");
        var p = window.PointToScreen(new Point(window.ActualWidth * .36, window.ActualHeight * .57));
        var pixel = new Pixel { X = (int)p.X, Y = (int)p.Y };
        if (WindowFromPoint(pixel) != new WindowInteropHelper(window).Handle) throw new Exception("Fixture covered");
        var dc = GetDC(0);
        if (dc == 0) throw new Exception("Missing fixture surface");
        try { return GetPixel(dc, pixel.X, pixel.Y); }
        finally { ReleaseDC(0, dc); }
    }

    static async Task<uint> PresentedFixture(Overlay window, uint? expected = null)
    {
        // The first rendered counter may precede DWM presentation after an owner
        // change. Require two matching visible frames within one second.
        uint previous = 0;
        for (int i = 0; i < 20; i++)
        {
            uint current = FixtureColor(window);
            if (current is not (0 or uint.MaxValue) && current == previous &&
                (expected == null || expected == current)) return current;
            previous = current;
            await Task.Delay(50);
        }
        throw new Exception($"Fixture did not settle (expected {expected:X}, last {previous:X})");
    }

    internal static string[] ReadPackets()
    {
        // The fixture may still be appending the previous release on another process.
        // Share with the writer and only consume newline-terminated records.
        for (int attempt = 0; ; attempt++)
        {
            using var file = File.Open(Android.Tool("packet.log"), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            using var reader = new StreamReader(file);
            string text = reader.ReadToEnd();
            if (text.EndsWith('\n')) return text.Split('\n', StringSplitOptions.RemoveEmptyEntries);
            if (attempt == 20) throw new IOException("Incomplete fixture packet");
            Thread.Sleep(5);
        }
    }

    [STAThread]
    public static int Main(string[] args)
    {
        if (args is ["--journal-checks"])
        {
            // Exercise the production collector without starting WPF, ADB
            // or a player. Never touch the interactive user's play history.
            var temporary=Directory.CreateTempSubdirectory("BDuongStacks-journal-");
            try
            {
                var store=new PlayHistory(temporary.FullName);
                JournalChecks.CheckFocus(store,"fixture").GetAwaiter().GetResult();
                JournalChecks.CheckGpu(store,"fixture").GetAwaiter().GetResult();
                return 0;
            }
            finally { temporary.Delete(true); }
        }
        // Real phone, by hand. The named app must be in front.
        if (args is ["--device-touch", var package])
            return DeviceTouchTest.Run(package).GetAwaiter().GetResult();
        if (args is ["--device-cable", var target])
        {
            var window = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            window.Resources = new ResourceDictionary { Source = new Uri("/BDuongStacks;component/GlassTheme.xaml", UriKind.Relative) };
            window.Startup += async (_, _) =>
            {
                try { window.Shutdown(await DeviceTouchTest.Cable(target)); }
                catch (Exception e) { Console.Error.WriteLine(e.GetType().Name + " · " + e.Message); window.Shutdown(1); }
            };
            return window.Run();
        }
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Resources = new ResourceDictionary { Source = new Uri("/BDuongStacks;component/GlassTheme.xaml", UriKind.Relative) };
        // Only in this WPF test process. The fixture routes buttons via RaiseEvent.
        // Physical clicks on the synthetic player must not add unrelated contacts
        // to the recorded stream. Preserve focus, capture loss and all packet checks.
        InputManager.Current.PreProcessInput += (_, e) =>
        {
            if (e.StagingItem.Input is MouseButtonEventArgs or MouseWheelEventArgs)
                e.Cancel();
        };
        app.Startup += async (_, _) =>
        {
            try { await Run(); app.Shutdown(0); }
            catch (Exception e) { Console.Error.WriteLine(e); app.Shutdown(1); }
        };
        return app.Run();
    }

    internal static async Task WaitForFixtureFocus(Overlay overlay, Surface surface)
    {
        // Let the native owner process its activation messages after a window switch.
        await System.Windows.Threading.Dispatcher.Yield(System.Windows.Threading.DispatcherPriority.ApplicationIdle);
        // The desktop may take several seconds to return the native video owner
        // to the foreground. Wait without synthesizing input or skipping the gate.
        for (int attempt = 0; attempt < 40; attempt++)
        {
            await Task.Delay(120);
            if (!overlay.HasInputFocus)
            {
                // Windows can report an active WPF window while shell UI
                // still owns the foreground. Switch only to our own fixture.
                // The native focus check below must still pass before input.
                if (attempt==10 && overlay.IsVisible && File.Exists(Android.Tool("fixture-only")))
                    SwitchToThisWindow(new WindowInteropHelper(overlay).Handle,true);
                bool activated = overlay.Activate();
                bool focused = surface.Focus();
                Console.WriteLine($"Playback focus · activated {activated} · active {overlay.IsActive} · focused {focused} · visible {overlay.IsVisible} · owner {overlay.FocusOwner}");
            }
            await Task.Delay(80);
            if (overlay.HasInputFocus) return;
        }
        throw new Exception("Synthetic player could not obtain input focus");
    }

    static async Task VerifyWirelessProbe(Phone phone)
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Missing isolated fixture");
        const string serial = "adb-lab._adb-tls-connect._tcp";
        var modeFile = Android.Tool("test-link");
        File.WriteAllText(modeFile, "wifi-paired");
        var target = new Device(serial, "Synthetic", "device");
        var auto = new Options().ForTransport(target);
        var baseline = Plan.Pick(phone, auto);
        int Before() => File.ReadLines(Android.Tool("bridge.log")).Count(line => line == "-s " + serial + " shell -T cat");
        var start = await WifiStart.Pick(target, phone, baseline, auto, null, Console.WriteLine, default);
        if (start.Key != null || start.Plan.Fps > baseline.Fps || Before() != 2) throw new Exception("Two Wi-Fi probes and anonymous fallback");
        var adapter = GraphicsDevices.List().First();
        var saved = new Preferences { Options = new() { Audio = false, UseHistory = false, WifiAimAuto = true, VideoBuffer = 16, SuperSharp = true, SharpAdapter = adapter.Key } };
        saved.AppMaps["demo.example"] = saved.Selected;
        saved.GameLooks["demo.example"] = SharpLook.Presets[2].Look;
        var quick = new QuickPlay(saved, 2);
        var prefs = quick.Session;
        bool enabled = false;
        Live? last = null;
        var ready = new TaskCompletionSource();
        var result = new TaskCompletionSource();
        int EchoCount() => Before() - 2;
        bool gpuActive = false;
        void Log(string msg) { Console.WriteLine(msg); gpuActive |= msg.StartsWith("GPU Super Sharp · đang"); }
        var session = new Session(target, phone, prefs, quick.Persist, Log, value =>
        {
            last = value;
            if (value.Stats != null) ready.TrySetResult();
            if (value.Wifi != null) result.TrySetResult();
        }, () => true, () => enabled);
        var task = session.Run();
        try
        {
            await ready.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await Task.Delay(3600);
            if (EchoCount() != 0 || last?.Usb != null || last?.Wifi != null) throw new Exception("Unexpected idle Wi-Fi echo");
            var overlay = Application.Current.Windows.OfType<Overlay>().Single(w => w.IsVisible);
            var surface = ((Grid)overlay.Content).Children.OfType<Surface>().Single();
            await WaitForFixtureFocus(overlay, surface);
            overlay.ObservePackage("demo.example");
            if (!gpuActive) throw new Exception("GPU Super Sharp inactive: " + last?.Decoder);
            var player = Application.Current.Windows.OfType<PlayerWindow>().Single(w => w.IsVisible);
            if (player.ToolSlot.Child is not PlaybackToolbar bar || bar.Actions.Count != 9 ||
                overlay.Sharp is not { Status: 1 or 2 } sharp) throw new Exception("Sharp toolbar");
            var playComparison = new SharpPlayComparison();
            int simulatedSecond = 0;
            foreach (bool enabledNow in new[] { false, true })
            {
                bar.Actions[8].RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                for (int i = 0; i < 30 && (enabledNow ? sharp.Status != 1 && sharp.Status != 2 : sharp.Status != 3); i++)
                    await Task.Delay(50);
                if (sharp.Enabled != enabledNow || (enabledNow ? sharp.Status is not (1 or 2) : sharp.Status != 3) ||
                    !player.Attached || !saved.Options.SuperSharp) throw new Exception("Live sharp toggle");
                // Feed simulated samples only after the real player reports
                // the requested power state, viewport and adapter.
                sharp.Comparison = playComparison;
                for (int i=0; i<=120; i++)
                    sharp.ObservePlay(new(enabledNow ? 116 : 119,0),++simulatedSecond,120,"480x240",false,
                        new("fixture",120,144,1,36));
                sharp.Comparison = null;
            }
            if (!playComparison.Comparable || !playComparison.Describe().Contains("119 → 116"))
                throw new Exception("Missing comparison from the two player states");
            Console.WriteLine("PASS · real GPU toolbar states and two simulated 120-sample gameplay windows");
            Console.WriteLine("PASS · live GPU comparison on the same stream and toolbar");
            if (sharp.AdapterLuid != adapter.Luid) throw new Exception("Unexpected rendering adapter");
            Console.WriteLine("PASS · requested DXGI adapter matches the live Direct3D device");
            if (last?.Decoder=="d3d11va" && (sharp.DecoderLuid==null || sharp.DecoderLuid!=sharp.AdapterLuid))
                throw new Exception("D3D11 decode adapter mismatch");
            Console.WriteLine(sharp.DecoderLuid!=null ? "PASS · confirmed D3D11 decode surface adapter" :
                "No D3D11 decode surface reported");
            var activeLook = prefs.LookFor("demo.example",true);
            foreach(bool lite in new[]{true,false,true,false})
            {
                int startSequence=sharp.Sequence;
                sharp.Adjust(activeLook with { SharpLite=lite,CleanEdges=lite });
                for(int tick=0;tick<50 && sharp.Sequence-startSequence<2;tick++) await Task.Delay(50);
                if (sharp.Sequence-startSequence<2 || sharp.Lite!=lite || (lite && sharp.Status!=1) ||
                    sharp.Status is not (1 or 2) || !player.Attached || sharp.AdapterLuid!=adapter.Luid)
                    throw new Exception("Lost active GPU stream after switching Lite");
            }
            Console.WriteLine("PASS · four Lite/NIS transitions on the same video stream");
            sharp.ChangeGame(activeLook with { SuperSharp = false });
            if (sharp.Enabled) throw new Exception("App bypass");
            sharp.ChangeGame(activeLook);
            if (!sharp.Enabled) throw new Exception("No return from app bypass");
            sharp.Toggle();
            sharp.ChangeGame(activeLook);
            if (sharp.Enabled) throw new Exception("App overrode manual off");
            sharp.Toggle();
            Console.WriteLine("PASS · app-specific bypass respects manual power and restores the next game");
            if (session.SharpPackage != "demo.example" || !sharp.Label.Contains("40%") || saved.Options.SharpLevel != 20)
                throw new Exception("Per-game GPU override leaked or missing");
            foreach (bool allow in new[] { false, true })
            {
                if (!session.AdjustGrade(prefs.Options with { SharpUpscale = allow }, false, keepLook: true) ||
                    !sharp.Label.Contains("40%") || saved.Options.SharpLevel != 20 || !player.Attached)
                    throw new Exception("Changing scale replaced the per-game look");
            }
            sharp.Split(40);
            await Task.Delay(120);
            sharp.Split(0);
            Console.WriteLine("PASS · per-game colour active on quick play, common strength preserved");
            if (!session.AdjustGrade(prefs.Options with { ColorGrade = new(10,15,0,5,2,0), SharpStrength = 35 }, false)
                || !sharp.Label.Contains("35%") || !player.Attached) throw new Exception("Live grade failed");
            if (last?.Mode != new PlayerMode(true, 0) { Sharp = true } || prefs.Selected == saved.Selected ||
                !surface.Map.Fps.PairedMouse || saved.Options.VideoBuffer != 16)
                throw new Exception("Quick FPS layout or temporary video settings");
            void MoveKey(Key key, bool down) => surface.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(surface), 0, key) { RoutedEvent = down ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent });
            void Button(MouseButton button, bool down) => surface.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice,
                Environment.TickCount, button) { RoutedEvent = down ? Mouse.MouseDownEvent : Mouse.MouseUpEvent });
            // Changes to the native video owner can briefly take focus while
            // testing GPU modes. Wait for the real input gate before the shot.
            await WaitForFixtureFocus(overlay,surface);
            // Raw input is process-local. Keep the real F1 lock, but feed only
            // the fixture motion below, independent of desk movement.
            void Play()
            {
                lock (surface.InputGate)
                {
                    surface.ToggleGame();
                    if (!surface.Locked || !overlay.UnregisterMouse()) throw new Exception("F1 did not start an isolated game mode");
                }
            }
            Play();
            MoveKey(Key.W, true); MoveKey(Key.D, true);
            lock (surface.InputGate)
            {
                Button(MouseButton.Right, true);
                Button(MouseButton.Left, true);
                overlay.RelativeMotion(27, -4);
            }
            await Task.Delay(140);
            lock (surface.InputGate)
            {
                if (!surface.Engine.ScopedCombat || surface.Engine.Count != 4)
                    throw new Exception($"Quick Wi-Fi scoped combat · focus {overlay.HasInputFocus} · locked {surface.Locked} · contacts {surface.Engine.Count}");
            }
            Button(MouseButton.Left, false); Button(MouseButton.Right, false);
            MoveKey(Key.D, false); MoveKey(Key.W, false);
            if (!surface.Locked || !surface.Engine.Looking || surface.Engine.Count != 1)
                throw new Exception("Quick Wi-Fi release must keep only the camera");
            surface.ToggleGame();
            if (surface.Locked || surface.GameMode || surface.Engine.Count != 0 || saved.Maps.Count != 1)
                throw new Exception("Quick Wi-Fi release");
            Console.WriteLine("PASS · quick Wi-Fi D3D, zero buffer, pinned FPS, walk, shoot, scope, aim, clean release");
            for (int retry=0;retry<50 && overlay.InputStats().ScopedSamples==0;retry++) await Task.Delay(20);
            var timing=overlay.InputStats();
            if(timing is not { ScopedWindow.Count:>0, ScopedSamples:>0 } || timing.ScopedWindow.Count>timing.ScopedSamples ||
                System.Text.Json.JsonSerializer.Serialize(timing).Contains("ScopedWindow"))
                throw new Exception("Scoped Wi-Fi timings missing from the live socket or exposed in history");
            overlay.ResetStudy();
            if(overlay.InputStats() is not { ScopedWindow:null, ScopedSamples:0 })
                throw new Exception("Previous scoped rate contaminated the next trial");
            Console.WriteLine("PASS · scoped Wi-Fi measurement at socket write, opt-in only, cleared on reset");
            Play();
            overlay.RelativeMotion(4, -2);
            if (!surface.Locked || overlay.InputIdle) throw new Exception("Wi-Fi probe during active look");
            enabled = true;
            try { await result.Task.WaitAsync(TimeSpan.FromSeconds(12)); }
            catch (TimeoutException ex)
            {
                throw new TimeoutException($"Idle Wi-Fi probe · starts {session.WifiSchedule.Starts} · interrupted {session.WifiSchedule.Interrupted} · echoes {EchoCount()} · focus {overlay.HasInputFocus} · idle {overlay.InputIdle} · locked {surface.Locked}",ex);
            }
            if (last is not { Wifi.ValidProbe: true, Usb: null, Transport: "wifi", WifiAge: >= 0 and < 5 } || EchoCount() != 1 ||
                session.WifiSchedule is not { Starts: 1, Interrupted: 0 })
                throw new Exception($"Expected one idle Wi-Fi probe without USB. Started {session.WifiSchedule.Starts}, interrupted {session.WifiSchedule.Interrupted}, focus {overlay.HasInputFocus}, idle {overlay.InputIdle}");
            if (!surface.Locked || !overlay.InputIdle || !overlay.Busy)
                throw new Exception("Idle F1 must allow probing while blocking video restart");
            surface.Release();
            Console.WriteLine("PASS · Wi-Fi probe at idle F1 without unlocking or restarting");
            enabled = false;
            await Task.Delay(2300);
            if (last.Wifi != null || EchoCount() != 1) throw new Exception("Wi-Fi echo remained after disabling");
            Console.WriteLine("PASS · opt-in Wi-Fi echo on synthetic scrcpy, separate USB, cancellation and stale result reset");
            await WaitForFixtureFocus(overlay, surface);
            Play();
            MoveKey(Key.W, true); MoveKey(Key.A, true);
            Button(MouseButton.Right, true);
            Button(MouseButton.Left, true);
            overlay.RelativeMotion(-35, 12);
            await Task.Delay(140);
            if (!surface.Engine.ScopedCombat || surface.Engine.Count != 4) throw new Exception("Expected four live contacts before blur");
            overlay.RelativeMotion(10, -3);
            Keyboard.ClearFocus();
            await Task.Delay(80);
            if (surface.Playing || surface.Engine.Count != 0 || surface.Locked || surface.GameMode)
                throw new Exception("Contacts, lock or live keys survived keyboard focus loss");
            Console.WriteLine("PASS · lost keyboard focus while running, firing, aiming and panning clears all four contacts");
        }
        finally
        {
            try { session.Stop(); await task.WaitAsync(TimeSpan.FromSeconds(9)); }
            finally { File.Delete(modeFile); }
        }
    }

    static async Task Run()
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Use scripts/integration.ps1");
        var rawGate = new System.Threading.Lock();
        int dispatched = 0;
        using (var timer = new LookClock(120, Application.Current.Dispatcher, () => dispatched++, () => true, rawGate))
        {
            lock (rawGate)
            {
                if (!timer.Schedule(true) || dispatched != 1) throw new Exception("First competitive movement queued");
            }
        }
        Console.WriteLine("PASS · first raw tick dispatches under the input gate without a timer hop");
        bool pending = true;
        int delivered = 0;
        using (var timer = new LookClock(120, Application.Current.Dispatcher,
            () => { pending = false; delivered++; }, () => pending, rawGate))
        {
            lock (rawGate)
            {
                if (!timer.Schedule(true) || delivered!=1) throw new Exception("Missing first raw frame");
                pending=true;
                if (!timer.Schedule()) throw new Exception("Missing armed tick");
                // Delay the callback behind the gate to reproduce WPF/worker contention.
                Thread.Sleep(20);
                if (!timer.TryDispatchPending() || delivered!=2 || timer.TryDispatchPending())
                    throw new Exception("Overdue tick was lost or replayed");
                pending=true;
                if (!timer.Schedule()) throw new Exception("Next raw burst not scheduled");
            }
            if (!SpinWait.SpinUntil(() => Volatile.Read(ref delivered)>=3, 1500))
                throw new Exception("Overdue handoff stranded new motion");
            lock (rawGate)
                if (pending || delivered!=3) throw new Exception("Duplicated overdue motion");
        }
        Console.WriteLine("PASS · raw receiver consumes a delayed timer once and preserves the following burst");
        QueuedEdgeChecks.Run();
        await QueuedEdgeChecks.DrainAsync();
        if (Environment.GetCommandLineArgs().Skip(1).SequenceEqual(["--wifi-only"]))
        {
            await ConnectionTests.Run();
            await VerifyWirelessProbe(await Android.Probe("fixture-device", default));
            return;
        }
        if (Environment.GetCommandLineArgs().Skip(1).SequenceEqual(["--recovery-only"]))
        {
            await RecoveryTests.Run(await Android.Probe("fixture-device", default));
            return;
        }
        if (Environment.GetCommandLineArgs().Skip(1).SequenceEqual(["--pointer-only"]))
        {
            await PointerTests.Run(await Android.Probe("fixture-device", default));
            return;
        }
        if (Environment.GetEnvironmentVariable("BD_TEST_DROP") == "0")
            await ConnectionTests.Run();
        var device = Device.Parse(await Android.Adb(default, "devices", "-l")).Single();
        if (device.Serial != "fixture-device") throw new Exception("Missing fixture");
        if (await Diagnostics.PhysicalPhone(device, default) || Diagnostics.IsUsb(new("emulator-1234", "Demo", "device")) ||
            Diagnostics.IsUsb(new("demo._adb-tls-connect._tcp", "Demo", "device")) ||
            Diagnostics.IsUsb(new("127.0.0.1:1111", "Demo", "device")))
            throw new Exception("Non-USB or simulated connection allowed for automatic measurement");
        var initialUi = await FrameStats.Read(device, default);
        var currentUi = await FrameStats.Read(device, default, initialUi);
        if (initialUi?.Data.Durations is not [4] || currentUi?.Data.Durations is not [8, 9] ||
            await FrameStats.Read(device, default, currentUi) != null ||
            await FrameStats.Read(device, default, initialUi with { Package = "other.example" }) != null)
            throw new Exception("Unexpected HWUI frames");
        Console.WriteLine("PASS · HWUI samples exclude old frames and other packages");
        var phone = await Android.Probe(device.Serial, default);
        if (phone.Hz != 120 || phone.Width != 1080) throw new Exception("probe");
        if (await Diagnostics.Echo(device.Serial, default, 5) is not { Count: 5 }) throw new Exception("ADB RTT probe");
        int attempts = 0;
        if (await Diagnostics.Echo(device.Serial, default, interrupted: () => ++attempts==5) != null || attempts!=5)
            throw new Exception("Interrupted USB probe must discard partial measurements");
        Console.WriteLine("PASS · interrupted USB echo discards partial data");
        Console.WriteLine("PASS · persistent echo probe and warmup exclusion");
        var journalStore = new PlayHistory(Android.Tool("history-test"));
        var tracked = new PlayJournal(Guid.NewGuid(), phone, Plan.Pick(phone, new()), "first.example", 144);
        var observed = new Live(Plan.Pick(phone, new()), new(117, 0), "1600 × 720", 37, "test",
            FocusKey:Profiles.Key("long.example"));
        var trialStats = new Latency(150, 1, 3) { P99 = 6 };
        var trialMouse = new InputHealth(trialStats, trialStats, trialStats, 120, 15, 0, 160)
        { Setup = MouseSetup.From(new Layout()), PacketHz = 990, DispatchHz = 117 };
        for (int i = 0; i < 40; i++) tracked.Add(observed with { Input = trialMouse,FocusKey=Profiles.Key("first.example") }, i);
        tracked.Observe("second.example", 144);
        for (int i = 40; i < 76; i++) tracked.Add(observed with
        {
            Stats = new(99, 1), FocusKey=Profiles.Key("second.example"),
            Input = trialMouse with { Rate = i < 60 ? 120 : 240 }
        }, i);
        tracked.Observe(null, 144);
        await tracked.Save(device.Serial, Console.WriteLine, journalStore);
        if (journalStore.Read(device.Serial, "first.example").Single().Mouse != trialMouse ||
            journalStore.Read(device.Serial, "second.example").Single().Mouse != null ||
            journalStore.Read(device.Serial, "first.example").Single().Stats.MeanFps != 117 ||
            journalStore.Read(device.Serial, "second.example").Single().Stats.MeanFps != 99)
            throw new Exception("Mixed app session history");
        Console.WriteLine("PASS · per-game segments use the same session ID and separate frame totals");
        await JournalChecks.CheckFocus(journalStore,device.Serial);
        var combatClock = new SessionLatency();
        var endurance = new PlayJournal(Guid.NewGuid(), phone, observed.Plan, "long.example", 144, latency: combatClock);
        for (int i = 0; i < 600; i++)
        {
            endurance.Add(observed with { Input = trialMouse, Temp = i < 300 ? 35 : 40 }, i);
            combatClock.Observe(InputPath.CombatMotion, 4);
            if (i % 3 == 0) combatClock.Observe(InputPath.ScopedMotion, 6);
        }
        await endurance.Save(device.Serial, Console.WriteLine, journalStore);
        var savedCombat = journalStore.Read(device.Serial, "long.example").Single();
        if (savedCombat.Scoped is not { Count: 200, P99: 6 } || savedCombat.Combat is not { Count: 600, P99: 4 } || savedCombat.Endurance is not { StartC: 35, EndC: 40 } ||
            !savedCombat.Summary().Contains("120 mẫu đầu")) throw new Exception("Long combat history");
        Console.WriteLine("PASS · 600 simulated samples with independent combat timing and temperature");
        var wirelessRun = new PlayJournal(Guid.NewGuid(),phone,observed.Plan,"long.example",144);
        for(int i=0;i<90;i++)
            wirelessRun.Add(observed with { Transport="wifi", Wifi=new(31,3,11), WifiAge=1, Usb=null, UsbAge=null },i);
        string wifiA=Profiles.Key("test-wlan-a"), wifiB=Profiles.Key("test-wlan-b");
        await wirelessRun.Save(wifiA,Console.WriteLine,journalStore);
        if(journalStore.Read(wifiA,"long.example").Single().EchoP95!=11 ||
            journalStore.Read(wifiB,"long.example").Length!=0 ||
            journalStore.Read(device.Serial,"long.example").Single().SessionId!=savedCombat.SessionId)
            throw new Exception("Mixed Wi-Fi and USB history");
        journalStore.Clear(wifiA,"long.example");
        if(journalStore.Read(wifiA,"long.example").Length!=0 ||
            journalStore.Read(device.Serial,"long.example").Length!=1) throw new Exception("Wrong journal removed");
        Console.WriteLine("PASS · Wi-Fi history saves its own echo and can be removed without losing USB history");
        var hour = new PlayJournal(Guid.NewGuid(), phone, observed.Plan, "hour.example", 144);
        var hourClock=new TimingWindow();
        var hourTimings=new JournalTimings(hourClock,hourClock,hourClock,hourClock);
        for (int i = 0; i < 3600; i++)
        {
            hourClock.Observe(1.2);
            hour.Add(observed with { FocusKey=Profiles.Key("hour.example"), Input = trialMouse, Stats = new(i < 900 ? 115 : i < 1800 ? 107 : 98, 1),
                Temp = 35 + i / 900, QueueTime = new(45, .3, 1.2) }, i,hourTimings);
        }
        await hour.Save(device.Serial, Console.WriteLine, journalStore);
        var longRun = journalStore.Read(device.Serial, "hour.example").Single();
        if (longRun.Checkpoints is not [{ Minute: 15, Video.P10Fps: 115 }, { Minute: 30, Video.P10Fps: 107 },
            { Minute: 60, Video.P10Fps: 98, QueueP95: 1.2 }] || !longRun.Summary().Contains("Đủ 60 phút"))
            throw new Exception("Missing milestone telemetry");
        var gap = new PlayJournal(Guid.NewGuid(), phone, observed.Plan, "gap.example", 144);
        for (int i = 0; i < 900; i++) gap.Add(observed with { FocusKey=Profiles.Key("gap.example") }, i < 450 ? i : i + 9);
        await gap.Save(device.Serial, Console.WriteLine, journalStore);
        if (journalStore.Read(device.Serial, "gap.example").Any(r => r.Checkpoints != null))
            throw new Exception("A reporting gap must split endurance");
        Console.WriteLine("PASS · simulated 15/30/60 minute checkpoints, persistence and gap handling");
        foreach(bool early in new[]{false,true})
        {
            var sparse=new PlayJournal(Guid.NewGuid(),phone,observed.Plan,"sparse.example",144);
            long unit=System.Diagnostics.Stopwatch.Frequency;
            for(int k=1;k<=3600;k++)
            {
                if (early ? k<=890 && k%15==0 : k>3480 && k<=3598 && k%2==1) continue;
                sparse.Add(observed with { FocusKey=Profiles.Key("sparse.example"),StartTicks=(k-1)*unit,EndTicks=k*unit },k);
            }
            await sparse.Save(device.Serial,Console.WriteLine,journalStore);
            var saved=journalStore.Read(device.Serial,"sparse.example").Single();
            if (saved.Stable || saved.Summary().Contains("Đủ 60 phút") ||
                SessionReview.Describe(saved).Contains("3/3") || saved.Checkpoints?.Length!=2 ||
                saved.Checkpoints.Any(p=>!p.Verified || p.Minute==(early?15:60)))
                throw new Exception("Incomplete two-minute window counted as verified");
            journalStore.Clear(device.Serial,"sparse.example");
        }
        Console.WriteLine("PASS · gaps reject only the affected checkpoint and prevent a false hour of coverage");
        foreach (double step in new[]{.5,1,2,4,5})
        {
            var spaced=new PlayJournal(Guid.NewGuid(),phone,observed.Plan,"spacing.example",144);
            for(int i=0;i<120;i++) spaced.Add(observed with { FocusKey=Profiles.Key("spacing.example"),StartTicks=0,EndTicks=0 },i*step);
            await spaced.Save(device.Serial,Console.WriteLine,journalStore);
            var row=journalStore.Read(device.Serial,"spacing.example").Single();
            if(row.CompleteWindows!=(step==1)) throw new Exception("Incorrect Auto eligibility for "+step);
            journalStore.Clear(device.Serial,"spacing.example");
        }
        Console.WriteLine("PASS · sparse and compressed reports remain visible without training Auto");
        var gpuMode=new PlayerMode(true,0){Sharp=true};
        var gpuHistory=new PlayHistory(Android.Tool("history-test-gpu"));
        await JournalChecks.CheckGpu(gpuHistory,device.Serial);
        var gpuJournal=new PlayJournal(Guid.NewGuid(),phone,observed.Plan,"long.example",144,gpuMode);
        var gpuState=new FilterState("fixture-adapter","fixture-decoder",2,1600,40,true,true,false,1,2,3,0);
        int gpuSeconds=0;
        void SendFilter(FilterState? state,int count)
        {
            for(int i=0;i<count;i++)
                gpuJournal.Add(observed with {Mode=gpuMode,Filter=state},++gpuSeconds);
        }
        SendFilter(gpuState,35);
        SendFilter(gpuState with {Grade1=10},20);
        SendFilter(gpuState with {Split=1},35);
        SendFilter(gpuState,20);
        SendFilter(null,35);
        SendFilter(gpuState with {Status=3,Strength=0},38);
        SendFilter(gpuState with {Lite=false},42);
        await gpuJournal.Save(device.Serial,Console.WriteLine,gpuHistory);
        var gpuRows=gpuHistory.Read(device.Serial,"long.example").OrderBy(r=>r.Seconds).ToArray();
        if (gpuRows is not [{Seconds:35,Gpu.Lite:true},{Seconds:38,Gpu.Status:3},{Seconds:42,Gpu.Lite:false}] ||
            System.Text.Json.JsonSerializer.Serialize(gpuRows).Contains("fixture-adapter") ||
            new[]{PlayJournal.For(false,false),PlayJournal.For(true,false),PlayJournal.For(true,true),PlayJournal.For(false,true)}.Distinct().Count()!=4)
            throw new Exception("GPU filters, adapter privacy or stores mixed");
        var timedJournal=new PlayJournal(Guid.NewGuid(),phone,observed.Plan,"fresh.example",144,gpuMode);
        var clockSamples=new TimingWindow();
        var timings=new JournalTimings(clockSamples,clockSamples,clockSamples);
        for(int k=0;k<256;k++) clockSamples.Observe(7);
        for(int s=0;s<90;s++)
        {
            if(s==1 || s==61)
                for(int k=0;k<100;k++) clockSamples.Observe(s==1?4:2);
            timedJournal.Add(observed with { FocusKey=Profiles.Key("fresh.example"),Mode=gpuMode, Input=trialMouse with
                { Frames=s*120, Activity=new(0,s*500,s*System.Diagnostics.Stopwatch.Frequency,s*120,s*System.Diagnostics.Stopwatch.Frequency) },
                Filter=gpuState with {Grade2=s/30},VideoRun=1 },s,timings);
        }
        await timedJournal.Save(device.Serial,Console.WriteLine,gpuHistory);
        var parts=gpuHistory.Read(device.Serial,"fresh.example").OrderBy(r=>r.Segment).ToArray();
        if(parts is not [{Segment:1,Mouse.RawToWrite.P95:4},{Segment:2,Mouse:null},{Segment:3,Mouse.RawToWrite.P95:2}] ||
            parts.Select(r=>r.Label()).Distinct().Count()!=3 || parts.Select(r=>r.SessionId).Distinct().Count()!=1)
            throw new Exception("Stale GPU input carried across colour changes");
        gpuHistory.Clear(device.Serial,"fresh.example");
        Console.WriteLine("PASS · GPU segment reads only new writes after a colour change, including zero motion");
        gpuHistory.Clear(device.Serial,"long.example");
        if (gpuHistory.Read(device.Serial,"long.example").Length!=0 ||
            journalStore.Read(device.Serial,"long.example").Single().SessionId!=savedCombat.SessionId)
            throw new Exception("GPU cleanup affected original history");
        Console.WriteLine("PASS · GPU opt-in history separates Lite, bypass and full filter, excludes split and short segments");
        bool integrated = Environment.GetEnvironmentVariable("BD_TEST_DROP") == "1";
        var prefs = new Preferences { Options = new() { Audio = false, Integrated = integrated, VideoBuffer = 8 } };
        var done = new TaskCompletionSource<bool>();
        var timed = new TaskCompletionSource<bool>();
        var resourceProbe = new TaskCompletionSource<Live>();
        SessionStats? wholeSession = null;
        var session = new Session(device, phone, prefs, () => { }, Console.WriteLine, l =>
        {
            Console.WriteLine($"{l.Size} {l.Stats} {l.Decoder}");
            wholeSession = l.Input?.Session ?? wholeSession;
            if (l is { KeyTime.Count: > 0, MouseTime.Count: > 0, QueueTime.Count: > 0, Input: { RawToWrite.Count: > 0, Write.Count: > 0, Ui.Count: > 0, PeakBurst: > 0 }, ResponseTime: null })
                timed.TrySetResult(true);
            if (l.Stats?.Rendered > 0 && l.Size == "480 × 240" && l.Plan.Fps == 120) done.TrySetResult(true);
            if (l is { Pc.Cpu: >= 0 and <= 100, Usb.ValidProbe: true }) resourceProbe.TrySetResult(l);
        }, () => true);
        uint? integratedColor = null;
        var run = session.Run();
        try
        {
            await Task.WhenAny(run, done.Task).WaitAsync(TimeSpan.FromSeconds(15));
            if (run.IsCompleted) await run;
            if (!done.Task.IsCompleted) throw new Exception("No decoded frames");
            var loads = await resourceProbe.Task.WaitAsync(TimeSpan.FromSeconds(12));
            if (loads.Pc?.Gpu is < 0 or > 100) throw new Exception("Invalid GPU counter");
            Console.WriteLine("PASS · background CPU, optional GPU and idle USB echo · " + loads.Pc?.Summary());
            var overlay = Application.Current.Windows.OfType<Overlay>().Single();
            Console.WriteLine($"Monitor rate · {MonitorRate.Current(overlay)} Hz");
            if (loads.ReadyMs is not > 0 || (integrated && loads.Renderer != "direct3d11"))
                throw new Exception("Missing startup timing or expected renderer");
            var player = Application.Current.Windows.OfType<PlayerWindow>().SingleOrDefault();
            Console.WriteLine($"Player · {loads.Mode.Label()} · {loads.Renderer}");
            if (integrated != (player is { IsVisible: true, Attached: true }) || loads.Mode != PlayerMode.Pick(prefs.Options))
                throw new Exception("Expected player mode was not active");
            if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 19041) && Windows.Graphics.Capture.GraphicsCaptureSession.IsSupported())
            {
                var measuredWindow = await session.MeasureWindow(TimeSpan.FromSeconds(3));
                if (measuredWindow?.Interval.Count is not >= 30) throw new Exception("Missing fixture frame timestamps");
                Console.WriteLine("PASS · window-only timestamps from the test stream");
            }
            var children = ((Grid)overlay.Content).Children;
            var surface = children.OfType<Surface>().Single();
            var rail = player?.ToolSlot.Child as PlaybackToolbar ?? children.OfType<PlaybackToolbar>().Single();
            if (!overlay.IsVisible || surface.ActualWidth < 100) throw new Exception("overlay dimensions");
            prefs.Maps["Alt"] = new Layout();
            var metricsButton = rail.Actions[6];
            overlay.Stats(observed);
            metricsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(120);
            if (children.OfType<PlaybackBadge>().Single().IsVisible || player?.RateChip.IsVisible == true || player?.Details.IsVisible == true) throw new Exception("Metrics still visible");
            rail.Actions[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (rail.Actions[0].IsVisible || !rail.Actions[7].IsVisible) throw new Exception("Toolbar did not collapse");
            rail.Actions[7].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            metricsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(120);
            if (!children.OfType<PlaybackBadge>().Single().IsVisible) throw new Exception("Metrics did not return");
            var editAction = rail.Actions[0];
            if (editAction.Focusable || !editAction.IsVisible) throw new Exception("Edit button unavailable");
            editAction.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            await Task.Delay(160);
            if (!overlay.EditorVisible || !surface.Editing || rail.IsVisible) throw new Exception("Live panel missing or toolbar still visible");
            var initialName = prefs.Selected;
            surface.Place("Swipe", .65, .25);
            overlay.NextProfile();
            surface.Place("Repeat", .36, .5);
            overlay.NextProfile();
            if (!surface.CanUndo || !surface.Map.Nodes.Any(n => n.Tool == "Swipe")) throw new Exception("Missing draft history");
            surface.History(false);
            if (surface.Map.Nodes.Any(n => n.Tool == "Swipe")) throw new Exception("Undo after switching");
            surface.History(true);
            overlay.NextProfile();
            if (prefs.Selected != initialName || prefs.Active.Nodes.Any(n => n.Tool == "Swipe") ||
                prefs.Maps["Alt"].Nodes.Any(n => n.Tool == "Repeat")) throw new Exception("Draft leaked to active settings");
            overlay.ClosePanel(false);
            if (prefs.Selected != initialName || prefs.Maps["Alt"].Nodes.Any(n => n.Tool == "Repeat")) throw new Exception("Cancel across schemes");
            if (surface.Map.Nodes.Any(n => n.Tool == "Swipe") || overlay.EditorVisible || surface.Editing) throw new Exception("Live rollback");
            await Task.Delay(100);
            overlay.TogglePanel();
            await Task.Delay(120);
            surface.Place("Tap", .44, .67);
            overlay.NextProfile();
            surface.Place("Zoom", .5, .5);
            overlay.ClosePanel(true);
            if (!prefs.Maps[initialName].Has("Z") || prefs.Selected != "Alt" || !prefs.Active.Nodes.Any(n => n.Tool == "Zoom")) throw new Exception("Live scheme save");
            overlay.NextProfile();
            Console.WriteLine("PASS · playback toolbar, live controls, undo, save and scheme switch");
            Task FocusPlayback() => WaitForFixtureFocus(overlay, surface);
            await FocusPlayback();
            surface.Engine.Key("W", true); surface.Engine.Key("Space", true);
            surface.Release();
            await Task.Delay(300);
            var packets = ReadPackets();
            if (packets.Length != 5 || !packets[0].StartsWith("0200") || !packets[1].StartsWith("0202") ||
                !packets[4].StartsWith("0201") || packets[0].Substring(36, 8) != "08700438") throw new Exception("touch");
            overlay.TogglePanel();
            await Task.Delay(120);
            overlay.ObservePackage("demo.example");
            overlay.ToggleAppLink();
            overlay.ClosePanel(false);
            if (prefs.AppMaps.Count != 0) throw new Exception("Cancel package link");
            await Task.Delay(100);
            overlay.TogglePanel();
            await Task.Delay(120);
            overlay.NextProfile();
            overlay.ObservePackage("demo.example");
            overlay.ToggleAppLink();
            overlay.ClosePanel(true);
            if (prefs.AppMaps.GetValueOrDefault("demo.example") != "Alt") throw new Exception("Save package link");
            overlay.NextProfile();
            overlay.ObservePackage("demo.example");
            if (prefs.Selected == "Alt") throw new Exception("Manual override");
            overlay.ObservePackage("other.example");
            await FocusPlayback();
            for (int i = 0; i < 45 && prefs.Selected != "Alt"; i++)
            {
                await Task.Delay(100);
                if (!overlay.HasInputFocus) await FocusPlayback();
            }
            if (prefs.Selected != "Alt") throw new Exception("Auto package switch, active=" + overlay.IsActive);
            Console.WriteLine("PASS · app links, rollback, manual override and focused app poll");
            await FocusPlayback();
            if (surface.GameMode || surface.Locked || surface.ShowLabels) throw new Exception("A mirror must open with the cursor and no labels");
            surface.ToggleGame();
            if (!surface.Locked || !surface.ShowLabels) throw new Exception("Pointer lock");
            try
            {
                for (int i = 0; i < 80; i++) overlay.RelativeMotion(1, 0);
                await Task.Delay(100);
                if (surface.Engine.Count != 1) throw new Exception("No look flush");
                surface.Engine.Key("W", true);
                if (!surface.SuspendLook(Key.LeftCtrl, true) || surface.Locked || surface.Engine.Count != 1) throw new Exception("Suspend should only lift camera");
                if (!surface.SuspendLook(Key.LeftCtrl, false) || !surface.Locked) throw new Exception("Failed to resume look");
                surface.Engine.Key("W", false);
                surface.SuspendLook(Key.LeftCtrl, true);
                surface.ToggleTyping();
                if (surface.SuspendLook(Key.LeftCtrl, false) || surface.Locked) throw new Exception("Unexpected recapture after typing");
                if (surface.Locked || !surface.Typing || surface.Engine.Count != 0) throw new Exception("Typing release");
                var keyboard = Keyboard.PrimaryDevice;
                void Press(Key key) => surface.RaiseEvent(new KeyEventArgs(keyboard, PresentationSource.FromVisual(surface), 0, key)
                { RoutedEvent = Keyboard.KeyDownEvent });
                Press(Key.W);
                if (surface.Engine.Count != 0) throw new Exception("Typing leaked to map");
                var composition = new TextComposition(InputManager.Current, surface, "w");
                surface.RaiseEvent(new TextCompositionEventArgs(keyboard, composition) { RoutedEvent = TextCompositionManager.TextInputEvent });
                Press(Key.Back);
                surface.ToggleTyping();
            }
            finally { surface.Release(); }
            await Task.Delay(250);
            var extra = ReadPackets().Skip(5).ToArray();
            if (extra.Length < 13 || !extra[0].StartsWith("0200") || !extra[^4].StartsWith("0201") ||
                !extra.TakeLast(3).SequenceEqual(new[] { "text 1", "key 0", "key 1" })) throw new Exception("Look/text framing: " + extra.Length);
            Console.WriteLine("PASS · focused mouse timer, packet batching, typing and Android key pairs");
            var imported = LayoutImport.Parse("""{"ControlSchemes":[{"GameControls":[{"Type":"TapRepeat","Key":"F2","X":25,"Y":35,"RepeatUntilKeyUp":true,"Delay":0},{"Type":"Tap","Key":"Oem3","X":70,"Y":45},{"Type":"Tap","Key":"F3","X":60,"Y":10}]}]}""").Map;
            surface.Load(imported, false);
            await FocusPlayback();
            // Test exact synthetic motion without mixing in desk movement.
            // Exercise real registration and then detach it before releasing
            // the gate to the worker. Keep the clock and focus path running.
            void IsolateMotion(Action press)
            {
                lock (surface.InputGate)
                {
                    bool locked = surface.Locked;
                    press();
                    if (!locked && surface.Locked && !overlay.UnregisterMouse())
                        throw new Exception("Could not isolate synthetic motion");
                }
            }
            void Route(Key key, bool down)
            {
                if (key == Key.F1 && down) IsolateMotion(() => RaiseKey(key, down));
                else RaiseKey(key, down);
            }
            void RaiseKey(Key key, bool down)
            {
                var args = new KeyEventArgs(Keyboard.PrimaryDevice, PresentationSource.FromVisual(surface), 0, key)
                { RoutedEvent = down ? Keyboard.PreviewKeyDownEvent : Keyboard.PreviewKeyUpEvent };
                surface.RaiseEvent(args);
                if (args.Handled) return;
                args.RoutedEvent = down ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent;
                surface.RaiseEvent(args);
            }
            // The keyboard and the buttons belong to the game mode behind F1.
            void Play()
            {
                if (!surface.GameMode) { Route(Key.F1, true); Route(Key.F1, false); }
                if (!surface.GameMode) throw new Exception("F1 did not start the game mode");
            }
            if (player != null)
            {
                void Aligned()
                {
                    var a = overlay.PointToScreen(new Point());
                    var b = overlay.PointToScreen(new Point(overlay.ActualWidth, overlay.ActualHeight));
                    var c = player.Stage.PointToScreen(new Point());
                    var d = player.Stage.PointToScreen(new Point(player.Stage.ActualWidth, player.Stage.ActualHeight));
                    var fit = FrameArea.Fit((int)Math.Round(d.X - c.X), (int)Math.Round(d.Y - c.Y), 480, 240, false);
                    if (Math.Abs(a.X - c.X - fit.X) > 2 || Math.Abs(a.Y - c.Y - fit.Y) > 2 ||
                        Math.Abs(b.X - a.X - fit.Width) > 2 || Math.Abs(b.Y - a.Y - fit.Height) > 2)
                        throw new Exception($"Overlay drift {a} {b} expected {fit} origin {c}");
                }
                player.Width = 827; player.Height = 580;
                await Task.Delay(300);
                Aligned();
                await FocusPlayback();
                integratedColor = await PresentedFixture(overlay);
                Route(Key.F11, true); Route(Key.F11, false);
                await Task.Delay(350);
                if (!player.Fullscreen || player.Caption.IsVisible || !children.Contains(rail)) throw new Exception("Missing fullscreen");
                await FocusPlayback();
                await PresentedFixture(overlay, integratedColor);
                Aligned();
                Route(Key.F11, true); Route(Key.F11, false);
                await Task.Delay(350);
                if (player.Fullscreen || !player.Caption.IsVisible || player.ToolSlot.Child != rail) throw new Exception("Missing titlebar");
                Aligned();
                await FocusPlayback();
                Console.WriteLine("PASS · integrated child, resize and F11 alignment");
            }
            Route(Key.F2, true); Route(Key.Oem3, true);
            if (surface.Engine.Moving || surface.Engine.Count != 0 || surface.Playing || surface.ShowLabels || overlay.EditorVisible)
                throw new Exception("The cursor mode accepted mapped keys");
            Route(Key.F2, false); Route(Key.Oem3, false);
            Play();
            if (surface.Locked || !surface.ShowLabels) throw new Exception("Without a camera the game mode keeps the cursor and shows the keys");
            Route(Key.F2, true);
            if (!surface.Engine.Moving || overlay.EditorVisible) throw new Exception("Mapped F2 lost to editor");
            await Task.Delay(120);
            Route(Key.F2, false);
            if (surface.Engine.Moving || surface.Engine.Count != 0) throw new Exception("Held repeat survived key release");
            Route(Key.Oem3, true); Route(Key.F3, true);
            if (surface.Engine.Count != 2 || !surface.ShowLabels) throw new Exception("Mapped F3 or OEM key not routed");
            Route(Key.Oem3, false); Route(Key.F3, false);
            if (surface.Engine.Count != 0) throw new Exception("Mapped key stuck");
            Console.WriteLine("PASS · routed function keys, OEM key and held repeat cutoff");
            var combined = new Layout
            {
                Nodes = [new("B", .23, .3),
                new("V", .5, .5, "Macro") { Macro = MacroPlan.Parse("Fixture", "swipe 20 20 80 80 500") }]
            };
            combined.AddTouch(0, .8, .5); combined.AddTouch(0, .6, .2);
            surface.Load(combined, false);
            await FocusPlayback();
            await Task.Delay(140); // drain the preceding F3 and OEM releases before counting B
            Play();
            int countBefore = ReadPackets().Length;
            Route(Key.B, true);
            if (surface.Engine.Count != 3) throw new Exception("Linked press");
            Route(Key.B, false);
            await Task.Delay(140);
            var sent = ReadPackets().Skip(countBefore).ToArray();
            if (sent.Length != 6 || sent.Take(3).Any(s => !s.StartsWith("0200")) || sent.Skip(3).Any(s => !s.StartsWith("0201")))
                throw new Exception("Linked transport order");
            await FocusPlayback();
            Play();
            Route(Key.V, true); Route(Key.V, false);
            // The first touch is created on a dispatcher tick. Sample it while the
            // 500 ms gesture is active, including under CPU contention.
            for (int i = 0; i < 30 && surface.Engine.RunningMacro && surface.Engine.Count == 0; i++)
                await Task.Delay(10);
            if (!overlay.HasInputFocus || !surface.Engine.RunningMacro || surface.Engine.Count != 1)
                throw new Exception($"Macro did not start (focused={overlay.HasInputFocus}, touches={surface.Engine.Count})");
            Route(Key.Escape, true); Route(Key.Escape, false);
            if (surface.Engine.Moving || surface.Engine.Count != 0) throw new Exception("Macro remained active");
            Console.WriteLine("PASS · linked down/up batch and focused macro cancellation");

            void MouseEdge(MouseButton button, bool down)
            {
                IsolateMotion(() => surface.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, button)
                { RoutedEvent = down ? Mouse.MouseDownEvent : Mouse.MouseUpEvent }));
            }

            var keysTrial=ShooterProfile.Prepare(new Layout());
            keysTrial.Shortcuts=new("F8","V",true);
            surface.Load(keysTrial,false);
            await FocusPlayback();
            IsolateMotion(()=>Route(Key.F8,true));Route(Key.F8,false);
            if(!surface.Locked) throw new Exception("Assigned camera lock");
            Route(Key.W,true);
            MouseEdge(MouseButton.Left,true);MouseEdge(MouseButton.Left,false);
            MouseEdge(MouseButton.Right,true);
            if(surface.Engine.Count!=3 || !surface.Engine.Steering) throw new Exception("ADS toggle released early");
            MouseEdge(MouseButton.Left,true);MouseEdge(MouseButton.Left,false);
            if(surface.Engine.Count!=2) throw new Exception("ADS toggle disturbed shot");
            Route(Key.V,true);
            if(!surface.Suspended || surface.Locked) throw new Exception("Assigned suspend");
            IsolateMotion(()=>Route(Key.V,false));
            if(surface.Suspended || !surface.Locked) throw new Exception("Assigned resume");
            MouseEdge(MouseButton.Right,false);Route(Key.W,false);
            surface.Release();
            if(surface.Engine.Count!=0 || surface.Locked) throw new Exception("Stuck toggle");
            Console.WriteLine("PASS · assigned lock, suspend, resume and ADS toggle while firing");

            var custom = new Layout { Layers = ["LeftCtrl", "RightAlt"], Fps = new(DpiKey: "F8", WalkKey: "LeftShift", RightScale: .5, Smooth: .2) };
            custom.Nodes.Add(new("Q", .34, .3) { Layer = 1, Together = true, ContactMs = 60 });
            custom.Nodes.Add(new("Q", .48, .6) { Layer = 1, Together = true, When = TapMode.Release, ContactMs = 150 });
            surface.Load(custom, false);
            await FocusPlayback();
            var focusGate = surface.InputActive;
            Play();
            Route(Key.LeftCtrl, true); Route(Key.Q, true);
            surface.InputActive = () => false;
            try { Route(Key.Q, false); }
            finally { surface.InputActive = focusGate; }
            if (surface.Engine.Moving || surface.Playing || surface.Engine.Layer != 0)
                throw new Exception("Stale release started a delayed tap");
            Play();
            Route(Key.LeftCtrl, true); Route(Key.Q, true);
            surface.ToggleTyping();
            Route(Key.Q, false); Route(Key.LeftCtrl, false);
            surface.ToggleTyping();
            if (surface.Playing || surface.Engine.Layer != 0) throw new Exception("Typing retained input");
            Console.WriteLine("PASS · stale key-up and typing cancel paired release actions");
            Play();
            Route(Key.LeftCtrl, true); Route(Key.Q, true);
            if (surface.Engine.Count != 1 || surface.Engine.Layer != 1) throw new Exception("Ctrl layer");
            Route(Key.LeftCtrl, false); Route(Key.Q, false);
            if (surface.Engine.Count != 2) throw new Exception("Timed release");
            await Task.Delay(300);
            if (surface.Engine.Moving || surface.Engine.Count != 0) throw new Exception("Timed lift");
            Route(Key.F8, true); Route(Key.F8, false);
            if (!surface.Engine.Alternate) throw new Exception("DPI shortcut");
            Route(Key.F1, true); Route(Key.F1, true);
            if (!surface.Locked || !surface.Engine.Alternate) throw new Exception("F1 reset the DPI choice");
            overlay.RelativeMotion(12, 0);
            await Task.Delay(90);
            surface.Release();
            if (surface.Engine.Count != 0 || surface.Engine.Alternate) throw new Exception("Smoothed motion on release");
            Console.WriteLine("PASS · modifier and release timers, DPI switch, filtered relative motion and cleanup");

            // Do not yield between input edges. Both deltas would otherwise still be in the next timer tick.
            surface.Load(new Layout { Fps = new() { Feel = MouseFeel.Competitive, LookHz = 240, Worker = true, LastDirection = true } }, false);
            await FocusPlayback();
            await Task.Delay(120);
            int beforeAim = ReadPackets().Length;
            Route(Key.W, true);
            if (surface.Engine.Count != 0 || overlay.Busy) throw new Exception("W moved the player in cursor mode");
            Route(Key.F1, true);
            if (overlay.InputStats().Rate != 240) throw new Exception("Look rate still follows video");
            if (!surface.Locked || !surface.Engine.Steering || surface.Engine.Count != 1 || !surface.ShowLabels || !overlay.Busy)
                throw new Exception("F1 lost a held direction or the labels");
            lock (surface.InputGate)
            {
                for (int packet = 0; packet < 6; packet++) overlay.RelativeMotion(1, 0);
                MouseEdge(MouseButton.Left, true);
                overlay.RelativeMotion(6, 0);
                MouseEdge(MouseButton.Left, false);
            }
            Route(Key.F1, true);
            if (surface.Locked || surface.Engine.Count != 0 || surface.ShowLabels || overlay.Busy) throw new Exception("F1 kept a finger or the labels under the cursor");
            if (surface.LastTurn is not { Counts: 12, Usable: false }) throw new Exception("Manual F1 totals");
            Route(Key.W, false);
            await Task.Delay(180);
            var aimPackets = ReadPackets().Skip(beforeAim).ToArray();
            if (!aimPackets.Select(p => p[..4]).SequenceEqual(["0200", "0202", "0200", "0202", "0200", "0202", "0201", "0201", "0201"]) ||
                aimPackets[2][4..20] != aimPackets[5][4..20] || aimPackets[4][4..20] != aimPackets[6][4..20] ||
                !aimPackets.TakeLast(2).Select(p => p[4..20]).Order().SequenceEqual(new[] { aimPackets[0][4..20], aimPackets[2][4..20] }.Order()) ||
                surface.Engine.Count != 0 || overlay.Busy) throw new Exception("Out of order look/button packets " + aimPackets.Length);
            Console.WriteLine("PASS · F1 picks up a held W, both relative movements precede their button edges, F1 again lifts every finger");
            int startBlur = ReadPackets().Length;
            Route(Key.F1, true);
            Route(Key.W, true); Route(Key.D, true); Route(Key.W, false);
            overlay.RelativeMotion(-3, 2);
            Route(Key.E, true);
            MouseEdge(MouseButton.Right, true);
            if (surface.Engine.Count != 4) throw new Exception("Movement and bound actions not concurrent");
            lock (surface.InputGate)
            {
                overlay.RelativeMotion(80, -10);
                Keyboard.ClearFocus();
            }
            if (overlay.HasInputFocus || surface.GameMode || surface.Locked || surface.Engine.Count != 0 || overlay.Busy)
                throw new Exception("Blur left controls active");
            if (surface.LastTurn != null) throw new Exception("Focus loss saved a partial turn");
            overlay.RelativeMotion(1, 0);
            await Task.Delay(150);
            var blurPackets = ReadPackets().Skip(startBlur).ToArray();
            if (blurPackets.Length != 12 ||
                !blurPackets.Take(8).Select(p => p[..4]).SequenceEqual(["0200", "0202", "0202", "0202", "0200", "0202", "0200", "0200"]) ||
                !blurPackets.TakeLast(4).All(p => p.StartsWith("0201")) ||
                !blurPackets.Where(p => p.StartsWith("0200")).Select(p => p[4..20]).Order()
                .SequenceEqual(blurPackets.TakeLast(4).Select(p => p[4..20]).Order()))
                throw new Exception("Pending movement or stuck IDs after blur " + blurPackets.Length +
                    " · " + string.Join(" ", blurPackets.Select(p => p[..20])));
            Console.WriteLine("PASS · direction change, keyboard and mouse action ordering, four exact releases on blur");
            await FocusPlayback();
            Route(Key.F1, true);
            for (int i = 0; i < 100; i++) overlay.RelativeMotion(2, 0);
            Route(Key.F1, true);
            if (surface.LastTurn is not { Counts: 200, Usable: true } || surface.Engine.Count != 0 || surface.Locked)
                throw new Exception("Incomplete calibration at immediate F1 unlock");
            Console.WriteLine("PASS · manual F1 captures all 100 pending packets, blur cancels the previous trial");
            // Relock before the dispatcher can prepare another receiver.
            Route(Key.F1, true);
            if (!surface.Locked || overlay.DedicatedReceiver) throw new Exception("Expected immediate foreground fallback");
            overlay.RelativeMotion(9, 2);
            Route(Key.F1, true);
            if (surface.Locked || surface.Engine.Count != 0) throw new Exception("Immediate relock left contacts");
            for (int i = 0; i < 100 && !overlay.StandbyReady; i++) await Task.Delay(10);
            Console.WriteLine("PASS · immediate relock without a standby mouse receiver");
            Route(Key.F1, true);
            if (!overlay.DedicatedReceiver) throw new Exception("No foreground raw mouse receiver");
            long previousTicks = overlay.IndependentTicks;
            overlay.RelativeMotion(35, 1);
            // No UI pump while the timer is due. Verify engine work without dispatcher progress.
            bool ticked = SpinWait.SpinUntil(() =>
            {
                lock (surface.InputGate) return overlay.IndependentTicks > previousTicks && surface.Engine.Count == 1;
            }, 800);
            if (!ticked) throw new Exception("Camera dependent on dispatcher");
            Route(Key.F1, true);
            await Task.Delay(100);
            if (surface.Engine.Count != 0 || overlay.DedicatedReceiver) throw new Exception("Late worker after unlocking");
            Console.WriteLine("PASS · independent frame generated a live touch while UI was blocked");
            // Inject only a rate recommendation. No history or physical-USB flag is forged.
            var autoTrial = new Layout { Fps = new() { Feel = MouseFeel.Competitive, LearnRate = true, LearnWorker = true } };
            surface.Load(autoTrial, false);
            var priorSelector = overlay.SelectRate;
            overlay.SelectRate = (s, rate, both) => new MouseDecision(144, both, 8, 970);
            Route(Key.F1, true);
            var liveAuto = overlay.InputStats();
            if (liveAuto is not { Rate: 144, Setup.Worker: true, ScopedWindow:null, ScopedSamples:0 }) throw new Exception("Auto input was not selected");
            var trialTimer = new Latency(256, 1, 1.5) { P99 = 3 };
            var degrading = liveAuto with
            {
                Ui = trialTimer,
                Write = trialTimer,
                RawToWrite = new Latency(256, 4, 10) { P99 = 18 },
                DispatchHz = 140,
                PacketHz = 995,
                LateFrames = 0
            };
            for (int step = 1; step <= 3; step++) overlay.MonitorRate(degrading with { Frames = 256 * step }, 120, 38);
            if (overlay.InputStats().Rate != 144 || !surface.Locked) throw new Exception("Auto interrupted current F1");
            Route(Key.F1, true); Route(Key.F1, true);
            if (overlay.InputStats() is not { Rate: 120, Setup.Worker: false }) throw new Exception("Auto failed to roll back on F1");
            Route(Key.F1, true);
            overlay.SelectRate = priorSelector;
            Console.WriteLine("PASS · learned worker selection and rollback at next manual F1");
            var shots = new Layout { Fps = new(RightScale: .25) { Worker = true } };
            surface.Load(shots, true);
            surface.Place("Fire", .85, .84);
            if (surface.Selected is not { Key: "Mouse2", Fire: true } || !surface.SavePoint())
                throw new Exception("Live right fire placement");
            surface.Load(Layout.Read(shots.Export()), false);
            await FocusPlayback();
            Route(Key.W, true); Route(Key.D, true);
            MouseEdge(MouseButton.Right, true);
            if (surface.Engine.Count != 0 || surface.IsMouseCaptured || surface.Playing)
                throw new Exception("The cursor mode ran or fired");
            MouseEdge(MouseButton.Right, false);
            Route(Key.F1, true);
            if (!surface.Locked || !surface.Engine.Steering || surface.Engine.Count != 1) throw new Exception("F1 lost a held diagonal");
            lock (surface.InputGate)
            {
                overlay.RelativeMotion(-850, 330);
                MouseEdge(MouseButton.Right, true);
                if (surface.Engine.Count != 3 || surface.Engine.NeedsPointer) throw new Exception("F1 shot used absolute pointer");
                overlay.RelativeMotion(950, -100);
                MouseEdge(MouseButton.Right, false);
                if (surface.Engine.Count != 2 || !surface.Locked) throw new Exception("F1 shot lifted camera or pad");
                MouseEdge(MouseButton.Right, true);
                Route(Key.F4, true);
            }
            if (!surface.Typing || surface.Engine.Count != 0 || surface.Locked) throw new Exception("Typing retained shot");
            MouseEdge(MouseButton.Right, false);
            IsolateMotion(() => Route(Key.F4, true));
            if (surface.Typing || !surface.Locked || surface.Engine.Count != 0) throw new Exception("Typing did not return to the game empty-handed");
            Route(Key.W, false); Route(Key.D, false);
            if (surface.Engine.Count != 0) throw new Exception("Stale fire after typing");
            Route(Key.F1, true);
            Route(Key.F4, true); Route(Key.F4, true);
            if (surface.Typing || surface.GameMode || surface.Playing) throw new Exception("Typing from the cursor must return to the cursor");
            surface.Load(new Layout { Nodes = [new("Mouse2", .85, .84)] }, false);
            await FocusPlayback();
            Play();
            MouseEdge(MouseButton.Right, true);
            if (surface.Locked || !surface.IsMouseCaptured || surface.Engine.Count != 1) throw new Exception("A button without a camera did not capture");
            surface.ReleaseMouseCapture();
            if (surface.Playing || surface.GameMode || surface.Engine.NeedsPointer) throw new Exception("Fire retained after capture loss");
            Console.WriteLine("PASS · RMB fire with diagonal WASD needs F1, survives camera turns, typing returns to its mode and capture loss lifts");
            var hud = children.OfType<CombatHud>().Single();
            if (hud.IsHitTestVisible || hud.Count != 0) throw new Exception("HUD captured input or retained fingers");
            rail.Actions[5].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            shots.Fps = shots.Fps.ForShooter();
            shots.PlaceTouch("Mouse1", .85, .84);
            surface.Load(Layout.Read(shots.Export()), false);
            await FocusPlayback();
            for (int i = 0; i < 100 && !overlay.StandbyReady; i++) await Task.Delay(10);
            Play();
            Route(Key.W, true); Route(Key.D, true);
            MouseEdge(MouseButton.Right, true);
            if (!surface.Locked || !overlay.DedicatedReceiver || surface.Engine.NeedsPointer)
                throw new Exception("Firing left raw mode");
            lock (surface.InputGate)
            {
                overlay.RelativeMotion(-180, 20);
                MouseEdge(MouseButton.Left, true);
                if (surface.Engine.Count != 4) throw new Exception("Both triggers should share one finger");
                hud.Refresh(surface, true);
                if (hud.Count != 4 || hud.Trail.Points.Length != 1 || !hud.Display("Test").Contains("4 điểm"))
                    throw new Exception("HUD lost a shared or secondary contact");
                hud.Refresh(surface, false);
                if (hud.Count != 0 || !hud.Trail.Points.IsEmpty) throw new Exception("Hidden HUD retained contacts");
                Route(Key.D, false); Route(Key.A, true); Route(Key.A, false); Route(Key.D, true);
                overlay.RelativeMotion(120, -80);
                MouseEdge(MouseButton.Left, false);
                if (surface.Engine.Count != 3) throw new Exception("Left up interrupted fire");
                MouseEdge(MouseButton.Right, false);
            }
            if (surface.Engine.Count != 2 || !surface.Engine.Looking || !surface.Locked || !overlay.DedicatedReceiver)
                throw new Exception("RMB up dropped the camera or the stick");
            MouseEdge(MouseButton.Right, true); Route(Key.LeftCtrl, true);
            if (surface.Locked || !surface.Suspended || !surface.GameMode || !surface.ShowLabels || surface.Engine.Looking || surface.Engine.Count != 2)
                throw new Exception("Ctrl must only free the cursor");
            IsolateMotion(() => Route(Key.LeftCtrl, false));
            if (!surface.Locked || surface.Suspended || surface.Engine.Count != 2) throw new Exception("Ctrl did not return to the camera");
            Route(Key.F1, true);
            if (surface.Playing || surface.GameMode || surface.Engine.Count != 0 || overlay.DedicatedReceiver) throw new Exception("F1 while firing kept a finger");
            MouseEdge(MouseButton.Right, false); Route(Key.W, false); Route(Key.D, false);
            if (surface.Playing) throw new Exception("Late releases after F1 acted");
            var drillLayout = ShooterProfile.Prepare(new Layout());
            drillLayout.PairMouse(true);
            surface.Load(drillLayout, false);
            await FocusPlayback();
            void Drill() => IsolateMotion(() => rail.Actions[5].RaiseEvent(
                new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Right)
                { RoutedEvent = UIElement.PreviewMouseRightButtonDownEvent }));
            Drill();
            if (overlay.CurrentStep != DrillStep.Diagonal || !surface.Locked) throw new Exception("The drill did not start the game mode");
            Drill();
            if (overlay.CurrentStep != null || !surface.Locked) throw new Exception("Stopping the drill left the game");
            surface.Engine.Move("LeftShift", .3, .7);
            Drill();
            surface.Engine.Up("LeftShift");
            if (overlay.CurrentStep != DrillStep.Diagonal) throw new Exception("Shift mapping blocked drill start");
            Route(Key.W, true); Route(Key.D, true); MouseEdge(MouseButton.Right, true);
            MouseEdge(MouseButton.Left, true);
            overlay.RelativeMotion(40, 10);
            for (int retry=0; retry<40 && overlay.CurrentStep==DrillStep.Sweep; retry++) await Task.Delay(10);
            lock (surface.InputGate)
            {
                if (overlay.CurrentStep != DrillStep.Reverse || !surface.Engine.ScopedCombat)
                    throw new Exception("Four-point drill needs real camera motion " + overlay.CurrentStep);
                Route(Key.D, false); Route(Key.A, true); overlay.RelativeMotion(-40, -10);
                MouseEdge(MouseButton.Left, false);
                if (overlay.CurrentStep != DrillStep.LiftFire) throw new Exception("Expected ADS lift after reversal");
                MouseEdge(MouseButton.Right, false);
                Route(Key.W, false); Route(Key.A, false);
                if (overlay.CurrentStep != DrillStep.Complete || !surface.Engine.Looking || surface.Engine.Count != 1)
                    throw new Exception("Incomplete live exercise " + overlay.CurrentStep);
            }
            Route(Key.F1, true);
            if (surface.Engine.Count != 0) throw new Exception("The camera survived the drill");
            overlay.ToggleDrill();
            Console.WriteLine("PASS · eight-step diagonal, right fire, held ADS, turn, reversal and ordered release");
            rail.Actions[5].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            if (hud.Count != 0) throw new Exception("HUD retained contacts after disabling");
            Console.WriteLine("PASS · non-interactive combat HUD, four contacts and clean dismissal");
            Console.WriteLine("PASS · shared shot, Ctrl frees the cursor mid-fight, F1 lifts a held shot");
            foreach (bool rightFire in new[] { true, false })
            foreach (var firstButton in new[] { MouseButton.Left, MouseButton.Right })
            foreach (var liftButton in new[] { MouseButton.Left, MouseButton.Right })
            {
                var paired = new Layout();
                paired.PairMouse(rightFire);
                surface.Load(paired, false);
                await FocusPlayback();
                Play();
                Route(Key.W, true); Route(Key.D, true);
                MouseEdge(firstButton, true);
                MouseEdge(firstButton == MouseButton.Left ? MouseButton.Right : MouseButton.Left, true);
                overlay.RelativeMotion(150, -8);
                Route(Key.Space, true);
                if (!surface.Locked || !surface.Engine.ScopedCombat || surface.Engine.Count != 5)
                    throw new Exception("Jump and paired camera must hold five contacts");
                Route(Key.Space, false); Route(Key.A, true); Route(Key.D, false);
                MouseEdge(liftButton, false);
                if (!surface.Locked || surface.Engine.ScopedCombat || surface.Engine.Count != 3) throw new Exception("Premature paired release");
                overlay.RelativeMotion(-400, 10);
                MouseEdge(liftButton == MouseButton.Left ? MouseButton.Right : MouseButton.Left, false);
                if (!surface.Locked || !surface.Engine.Steering || !surface.Engine.Looking || surface.Engine.Count != 2)
                    throw new Exception("Lost steering or camera after paired release");
                Route(Key.W, false); Route(Key.A, false);
                Route(Key.F1, true);
                if (surface.Playing) throw new Exception("F1 kept a paired contact");
            }
            Console.WriteLine("PASS · paired ADS, shoot, jump, diagonal reversal and both release orders");
            // Use the live editor and the window's routed input handlers, not TouchEngine.Key directly.
            overlay.TogglePanel();
            await Task.Delay(150);
            surface.Load(new Layout { Nodes = [] }, true);
            await FocusPlayback();
            var buttons = new[] { MouseButton.Left, MouseButton.Right, MouseButton.Middle, MouseButton.XButton1, MouseButton.XButton2 };
            foreach (var button in buttons)
            {
                for (int i = 0; i < 3; i++)
                {
                    surface.Place("Tap", .2 + .28 * i, .15 + .13 * Array.IndexOf(buttons, button));
                    surface.ListenForButton();
                    MouseEdge(button, true); MouseEdge(button, false);
                    if (surface.Selected?.Key != Surface.MouseName(button)) throw new Exception("Live binding " + button);
                }
            }
            for (int i = 0; i < 3; i++)
            {
                surface.EditAt(new Point(surface.ActualWidth * (.15 + .32 * i), surface.ActualHeight * .9), MouseButton.Left);
                Route(Key.Q, true); Route(Key.Q, false);
            }
            var saved = Layout.Read(surface.Map.Export());
            if (saved.Nodes.Count != 18 || saved.Nodes.Any(n => !n.Together)) throw new Exception("Live grouping");
            overlay.ClosePanel(true);
            surface.Load(saved, false);
            await FocusPlayback();
            Play();
            int startMouse = ReadPackets().Length;
            foreach (var button in buttons)
            {
                MouseEdge(button, true);
                if (surface.Engine.Count != 3) throw new Exception("Live press " + button + " · " + surface.Engine.Count);
                MouseEdge(button, false);
                if (surface.Engine.Count != 0) throw new Exception("Live release " + button);
            }
            Route(Key.Q, true);
            if (surface.Engine.Count != 3) throw new Exception("Three points on the same keyboard key");
            surface.Release();
            // The independent fixture appends one record per packet. On a busy
            // disk a fixed delay can expire before even the first append.
            // Wait for the complete burst, then verify the entire suffix,
            // including any unexpected extra contacts, in the original order.
            var mouseDeadline = Environment.TickCount64 + 3000;
            while (ReadPackets().Length < startMouse+36 && Environment.TickCount64 < mouseDeadline)
                await Task.Delay(25);
            await Task.Delay(50);
            var mousePackets = ReadPackets().Skip(startMouse).ToArray();
            if (mousePackets.Length != 36 || mousePackets.Where((p, i) => !p.StartsWith(i % 6 < 3 ? "0200" : "0201")).Any())
                throw new Exception("Unexpected mouse packet order · " + mousePackets.Length);
            Console.WriteLine("PASS · live remap, L/R/middle/X1/X2 and Q each send three down and three up");
            await timed.Task.WaitAsync(TimeSpan.FromSeconds(4));
            for (int retry = 0; retry < 30 && (wholeSession == null || wholeSession.Samples.Any(t => t == null)); retry++) await Task.Delay(100);
            if (wholeSession == null || wholeSession.Samples.Any(t => t == null || t.Max < t.P95)) throw new Exception("Missing session input category");
            Console.WriteLine("PASS · session keyboard, five mouse buttons, release, combat aim, steering, firing, queue and write histograms");
            Console.WriteLine("PASS · key handling, UI dispatch, raw-to-write, burst and queue timings without synthetic response data");
            // Waiting for the histograms yields to Windows. Re-establish the same
            // foreground precondition as the mapped mouse test above.
            await FocusPlayback();
            foreach (bool mapped in new[] { false, true })
                foreach (bool preview in new[] { true, false })
                {
                    surface.Preview = preview;
                    surface.Load(saved with { LeftWhileUnlocked = mapped }, false);
                    foreach (bool playing in preview ? new[] { false } : new[] { false, true })
                    {
                        if (playing) Play();
                        // The cursor never presses a mapped point. The preview has no cursor mode.
                        int expected = mapped && (preview || playing) ? 3 : 1;
                        MouseEdge(MouseButton.Left, true);
                        if (surface.Engine.Count != expected)
                            throw new Exception($"Free pointer mismatch · mapped {mapped}, preview {preview}, playing {playing}, count {surface.Engine.Count}, focused {overlay.HasInputFocus}, capture {surface.IsMouseCaptured}");
                        MouseEdge(MouseButton.Left, false);
                        if (surface.Engine.Count != 0) throw new Exception("Free pointer stuck");
                    }
                }
            surface.Preview = false;
            Console.WriteLine("PASS · the cursor always touches directly, the mapped left button follows the layout in the game and in the preview");
            await FocusPlayback();
            await ModeTests.Run(overlay, surface, rail);
            if (Environment.GetEnvironmentVariable("BD_TEST_DROP") == "1")
            {
                surface.Preview = false;
                surface.Load(new Layout(), false);
                await FocusPlayback();
                Route(Key.W, true); Route(Key.F1, true);
                if (!surface.Locked || surface.Engine.Count == 0) throw new Exception("Input before minimize");
                player!.WindowState = WindowState.Minimized;
                await Task.Delay(300);
                if (overlay.HasInputFocus || surface.Locked || surface.Engine.Count != 0) throw new Exception("Minimized input");
                player.WindowState = WindowState.Normal;
                player.Activate();
                await Task.Delay(300);
                await FocusPlayback();
                if (!player.Attached || surface.Engine.Count != 0) throw new Exception("Restore after minimize");
                Console.WriteLine("PASS · minimize releases touch and pointer lock");
                Route(Key.W, true); Route(Key.F1, true); overlay.RelativeMotion(3, 0);
                overlay.Display(240, 480);
                if (surface.Locked || surface.Engine.Count != 0) throw new Exception("Rotation retained input");
                overlay.Display(480, 240);
                await FocusPlayback();
                Play();
                Route(Key.W, true);
                if (surface.Engine.Count != 1) throw new Exception("missing held key before drop");
                File.WriteAllText(Android.Tool("drop-stream"), "1");
                for (int i = 0; i < 60 && overlay.IsVisible; i++) await Task.Delay(50);
                if (overlay.IsVisible || surface.Engine.Count != 0 || player?.IsVisible == true) throw new Exception("orphaned overlay or player");
                File.Delete(Android.Tool("drop-stream"));
                await Task.Delay(300);
                int afterDrop = ReadPackets().Length;
                for (int i = 0; i < 120 && !run.IsCompleted && !Application.Current.Windows.OfType<Overlay>().Any(w => w.IsVisible); i++)
                    await Task.Delay(100);
                var replacement = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible);
                await Task.Delay(200);
                // The new channel may cancel the last gesture of the old one, never press or move.
                var history = ReadPackets();
                if (replacement == null || replacement == overlay || replacement.Busy ||
                    history.Skip(afterDrop).Any(late => !late.StartsWith("0203") && !late.StartsWith("0201") ||
                        !history.Take(afterDrop).Any(p => p.StartsWith("0200") && p.Substring(4, 16) == late.Substring(4, 16))))
                    throw new Exception("Reconnect did not start cleanly");
                var replacementPlayer = Application.Current.Windows.OfType<PlayerWindow>().Single();
                if (!replacementPlayer.Attached || player == replacementPlayer) throw new Exception("Stale child");
                replacementPlayer.Close();
                await run.WaitAsync(TimeSpan.FromSeconds(8));
                if (replacementPlayer.IsVisible || replacement.IsVisible) throw new Exception("Player close failed");
                Console.WriteLine("PASS · rotation releases input and reconnect creates a fresh session with no replay");
            }
        }
        finally
        {
            session.Stop();
            if (!run.IsCompleted) await run.WaitAsync(TimeSpan.FromSeconds(9));
        }
        if (!File.ReadAllText(Android.Tool("bridge.log")).Contains("forward --remove")) throw new Exception("cleanup");
        Console.WriteLine("PASS · scrcpy decoder, texture + FPS logs, overlay, multi-touch transport and cleanup");
        if (integrated)
        {
            var messages = new List<string>();
            var fallback = new TaskCompletionSource<Live>(TaskCreationOptions.RunContinuationsAsynchronously);
            File.WriteAllText(Android.Tool("reject-video-once"), "1");
            var retry = new Session(device, phone, prefs, () => { }, m => { Console.WriteLine(m); messages.Add(m); },
                current => { if (current.Stats?.Rendered > 0) fallback.TrySetResult(current); });
            var rerun = retry.Run();
            try
            {
                await Task.WhenAny(rerun, fallback.Task).WaitAsync(TimeSpan.FromSeconds(20));
                if (rerun.IsCompleted) await rerun;
                if (!fallback.Task.IsCompletedSuccessfully || fallback.Task.Result.Mode.Integrated ||
                    fallback.Task.Result.Plan != resourceProbe.Task.Result.Plan || !prefs.Options.Integrated ||
                    !Application.Current.Windows.OfType<Overlay>().Any(w => w.IsVisible) ||
                    Application.Current.Windows.OfType<PlayerWindow>().Any() ||
                    messages.Count(m => m.Contains("Thử lại cửa sổ gốc")) != 1)
                    throw new Exception("Standalone retry did not preserve settings and controls");
                var classic = Application.Current.Windows.OfType<Overlay>().Single();
                var classicSurface = ((Grid)classic.Content).Children.OfType<Surface>().Single();
                await WaitForFixtureFocus(classic, classicSurface);
                await PresentedFixture(classic, integratedColor);
                Console.WriteLine("PASS · same test video visible through classic, resized and fullscreen players");
                Console.WriteLine("PASS · failed startup retries once standalone with the same plan");
            }
            finally { retry.Stop(); await rerun.WaitAsync(TimeSpan.FromSeconds(9)); }
            await RecoveryTests.Run(phone);
            await PointerTests.Run(phone);
        }
        if (Environment.GetEnvironmentVariable("BD_TEST_DROP") == "0")
        {
            await VerifyWirelessProbe(phone);
            var available = await Diagnostics.Encoders(device, default);
            if (!available.SequenceEqual(["h264", "h265"]) || await GameTuning.Focus(device, default) != "demo.example")
                throw new Exception("Encoder discovery or foreground detection failed");
            Console.WriteLine("PASS · scoped encoder listing and Android foreground package");
            var diagnostic = await Diagnostics.Run(device, phone, prefs.Options with { Record = true, ScreenOff = true }, default);
            if (!diagnostic.Completed || diagnostic.Pc is not { Samples: >= 3 } || diagnostic.Transport?.Count != 31 || diagnostic.MeanFps is not > 0 ||
                diagnostic.P10Fps == null || diagnostic.BufferMs != 0 || diagnostic.Environment != MeasurementContext.From(phone, Plan.Pick(phone, prefs.Options), device) ||
                string.IsNullOrWhiteSpace(diagnostic.Decoder) ||
                diagnostic.Texture != "480x240" || !File.ReadAllText(Android.Tool("bridge.log")).Contains("control=false"))
                throw new Exception("Read-only benchmark failed · " + diagnostic.Summary());
            Console.WriteLine("PASS · 15-second read-only benchmark, 31 echoes, p10 FPS and decoder · " + diagnostic.Decoder);
            var cpuTrial = await Diagnostics.Run(device, phone, prefs.Options with { Hardware = false }, default);
            if (!cpuTrial.Completed || cpuTrial.Texture != diagnostic.Texture || cpuTrial.Cap != diagnostic.Cap ||
                cpuTrial.Codec != diagnostic.Codec || cpuTrial.Decoder == "d3d11va") throw new Exception("CPU decoder control trial");
            Console.WriteLine("PASS · controlled software decode at same size, codec and cap · " + cpuTrial.Decoder);
            bool received = false;
            var buffered = await Diagnostics.Run(device, phone, prefs.Options with { Record = true, ScreenOff = true, Uhid = true },
                default, new(diagnostic.Codec, prefs.Options.Hardware, 4), _ => received = true);
            if (!received || !buffered.Completed || buffered.Texture != diagnostic.Texture || buffered.Cap != diagnostic.Cap ||
                buffered.Codec != diagnostic.Codec || buffered.BufferMs != 4 || buffered.Environment != diagnostic.Environment)
                throw new Exception("Buffered diagnostic changed video plan");
            Console.WriteLine("PASS · read-only 4 ms video trial and optional Windows timestamps preserve size, bitrate, codec and cap");
            var packets = ReadPackets().Length;
            int fixedViewport=0;
            foreach (bool on in new[] { false, true, false })
            {
                using var test = SharpControl.Create(40) ?? throw new Exception("Sharp map");
                if (!on) test.Toggle();
                var trial = Diagnostics.Run(device, phone, prefs.Options with { Hardware = true }, default,
                    new(diagnostic.Codec, true, 0), sharp: test, viewport:fixedViewport);
                await test.SampleTrial(trial);
                var sharpVideo = await trial;
                if (fixedViewport!=0 && fixedViewport!=test.Viewport)
                    throw new Exception("Failed to preserve USB trial viewport");
                fixedViewport=test.Viewport;
                if (test.AdapterLuid == null || test.RenderStats(sharpVideo.Cap) is not { Count: >=60, P95: > 0, P99: > 0 })
                    throw new Exception("Missing video submit timings");
                Console.WriteLine("PASS · " + test.RenderStats(sharpVideo.Cap)?.Label);
                if (test.Resized || test.Viewport == 0 || test.P95Us.HasValue != on)
                    throw new Exception("Changing viewport or missing GPU p95");
                if (!sharpVideo.Completed || sharpVideo.Texture != diagnostic.Texture || sharpVideo.Cap != diagnostic.Cap ||
                    sharpVideo.Decoder != diagnostic.Decoder || ReadPackets().Length != packets ||
                    (on ? test.Status is not (1 or 2) || test.Sequence < 2 || test.CostUs < 1 : test.Status != 3 || test.Sequence != 0))
                    throw new Exception("Read-only comparison or GPU timestamp");
                Console.WriteLine($"PASS · read-only GPU trial · enabled {on} · {test.Sequence} timings · last {test.CostUs} us");
            }
            using (var stop = new CancellationTokenSource())
            using (var test = SharpControl.Create(20) ?? throw new Exception("Sharp cancellation map"))
            {
                var trial = Diagnostics.Run(device, phone, prefs.Options with { Hardware = true }, stop.Token,
                    new(diagnostic.Codec, true, 0), sharp: test);
                var observe = test.SampleTrial(trial);
                for (int i = 0; i < 80 && test.Status == 0 && !trial.IsCompleted; i++) await Task.Delay(100);
                stop.Cancel();
                try { await trial; throw new Exception("Sharp comparison ignored cancellation"); }
                catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
                await observe.WaitAsync(TimeSpan.FromSeconds(2));
                if (test.Status is not (1 or 2) || ReadPackets().Length != packets)
                    throw new Exception("Unexpected input or missing video on cancelled trial");
                Console.WriteLine("PASS · cancelled active GPU trial and sample loop, no touch packets");
            }
            if (Glass.Motion)
            {
                var before = ReadPackets().Length;
                var effect = await EffectsProbe.Run(device, phone, prefs.Options, default);
                if (effect.Environment != diagnostic.Environment || effect.P10On == null || effect.P10Off == null ||
                    string.IsNullOrWhiteSpace(effect.Decoder) || effect.Periods.Any(p => p.Pc == null) || !effect.SamplesComplete || effect.Completed || effect.Texture != "480x240" || effect.Periods.Length != 4 ||
                    ReadPackets().Length != before)
                    throw new Exception("Read-only comparison failed " + string.Join(", ", effect.Periods.Select(p => $"{p.Samples}/{p.Rtt?.Count}/{p.Animations}")));
                Console.WriteLine("PASS · four read-only phases with the actual toolbar, no touch packets");
            }
        }
    }
}
