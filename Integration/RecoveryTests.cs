using BDuong;
using BDuongStacks;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// Synthetic device only. Proves the PC side of recovery, not Android behaviour.
internal static class RecoveryTests
{
    internal static async Task Run(Phone phone)
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Missing isolated fixture");
        await Crash();
        var device = Device.Parse(await Android.Adb(default, "devices", "-l")).Single();
        await Abort(device, phone);
        await Channel(device, phone);
        await Reconnect(device, phone);
        await HeldAcrossLoss(device, phone);
    }

    // A new server cannot lift another server's fingers one by one, see LostContacts.
    static bool Cancelled(string[] sent, string[] held) => sent.Length == 2 && sent[0].StartsWith("0203") && sent[1].StartsWith("0201") &&
        sent[0].Substring(4, 16) == sent[1].Substring(4, 16) && held.Contains(sent[0].Substring(4, 16));

    internal static async Task Until(Func<bool> ready, double seconds, string what, Task? run = null)
    {
        for (double t = 0; t < seconds; t += .05)
        {
            if (ready()) return;
            if (run is { IsCompleted: true }) { await run; break; }
            await Task.Delay(50);
        }
        throw new Exception("Timed out · " + what);
    }

    static async Task Crash()
    {
        var folder = Directory.CreateTempSubdirectory("BD-guard-");
        try
        {
            var log = new ErrorLog(folder.FullName, "0.0.0");
            List<string> order = [];
            var asked = new TaskCompletionSource();
            var ui = System.Windows.Threading.Dispatcher.CurrentDispatcher;
            new CrashGuard(log, () => { order.Add("release"); throw new IOException("private-release"); },
                path => { order.Add(path); asked.TrySetResult(); return Task.CompletedTask; }).Attach(ui);
            _ = ui.BeginInvoke(new Action(() => throw new InvalidOperationException("private-serial")));
            await asked.Task.WaitAsync(TimeSpan.FromSeconds(5));
            string text = File.ReadAllText(log.Current);
            if (order is not ["release", var shown] || shown != log.Current || text.Contains("private-") ||
                !text.Contains("InvalidOperationException") || !text.Contains("System.IO.IOException"))
                throw new Exception("Crash guard order, privacy or log " + text);
            Console.WriteLine("PASS · UI error releases input first, then reports one local log without messages");
        }
        finally { folder.Delete(true); }
    }

    static async Task Abort(Device device, Phone phone)
    {
        var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
        prefs.Active.Nodes.Add(new("B", .3, .3));
        var session = new Session(device, phone, prefs, () => { }, Console.WriteLine, _ => { });
        var run = session.Run();
        try
        {
            await Until(() => Application.Current.Windows.OfType<Overlay>().Any(w => w.IsVisible), 15, "video before abort", run);
            var overlay = Application.Current.Windows.OfType<Overlay>().Single(w => w.IsVisible);
            var surface = ((Grid)overlay.Content).Children.OfType<Surface>().Single();
            await Program.WaitForFixtureFocus(overlay, surface);
            int before = Program.ReadPackets().Length;
            surface.Engine.Key("B", true);
            await Task.Delay(150);
            if (surface.Engine.Count != 1) throw new Exception("Held contact before abort");
            session.Abort();
            if (surface.Engine.Count != 0) throw new Exception("Abort kept a contact");
            try { await run.WaitAsync(TimeSpan.FromSeconds(12)); } catch (OperationCanceledException) { }
            var sent = Program.ReadPackets().Skip(before).ToArray();
            if (sent.Length != 2 || !sent[0].StartsWith("0200") || !sent[1].StartsWith("0201") ||
                Application.Current.Windows.OfType<PlayerWindow>().Any()) throw new Exception("Abort release " + string.Join(" ", sent));
            Console.WriteLine("PASS · aborting after an app error lifts the held finger and closes the session");
        }
        finally
        {
            if (!run.IsCompleted) { session.Stop(); await run.WaitAsync(TimeSpan.FromSeconds(12)); }
        }
    }

    static async Task Channel(Device device, Phone phone)
    {
        var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
        prefs.Active.Nodes.Add(new("B", .3, .3));
        prefs.Active.Nodes.Add(new("V", .7, .6));
        List<string> notes = [];
        Live? last = null;
        int reports = 0;
        var session = new Session(device, phone, prefs, () => { }, m => { Console.WriteLine(m); notes.Add(m); },
            l => { last = l; if (l.Stats?.Rendered > 0) reports++; });
        var run = session.Run();
        try
        {
            await Until(() => reports > 0 && Application.Current.Windows.OfType<Overlay>().Any(w => w.IsVisible), 15, "video", run);
            var overlay = Application.Current.Windows.OfType<Overlay>().Single(w => w.IsVisible);
            var player = Application.Current.Windows.OfType<PlayerWindow>().Single();
            var surface = ((Grid)overlay.Content).Children.OfType<Surface>().Single();
            nint child = player.Child;
            void Route(Key key, bool down) => surface.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(surface), 0, key) { RoutedEvent = down ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent });
            // Keep the real F1 lock without desk movement in the recorded stream.
            void Play()
            {
                lock (surface.InputGate)
                {
                    surface.ToggleGame();
                    if (!surface.Locked || !overlay.UnregisterMouse()) throw new Exception("F1 did not start an isolated game mode");
                }
            }
            int Reopened() => notes.Count(n => n.StartsWith("Đã mở lại kênh"));
            async Task Drop()
            {
                int before = Reopened();
                File.WriteAllText(Android.Tool("drop-control"), "1");
                await Until(() => Reopened() > before, 12, "touch channel", run);
            }

            await Program.WaitForFixtureFocus(overlay, surface);
            Play();
            Route(Key.B, true); Route(Key.V, true);
            if (surface.Engine.Count != 2) throw new Exception("Two held contacts before the drop");
            await Task.Delay(150);
            var held = Program.ReadPackets().TakeLast(2).Select(p => p.Substring(4, 16)).Order().ToArray();
            int count = Program.ReadPackets().Length;
            await Drop();
            await Task.Delay(250);
            var after = Program.ReadPackets().Skip(count).ToArray();
            if (!Cancelled(after, held)) throw new Exception("Expected one cancelled gesture, got " + string.Join(" ", after));
            if (surface.Engine.Count != 0 || surface.GameMode || !overlay.IsVisible || !player.Attached || player.Child != child || last?.VideoRun != 1)
                throw new Exception("Touch recovery disturbed the picture, kept a contact or live keys");
            Console.WriteLine("PASS · dead touch channel reopens under the same video, cancels two held fingers and replays nothing");

            await Program.WaitForFixtureFocus(overlay, surface);
            count = Program.ReadPackets().Length;
            Route(Key.B, false); Route(Key.V, false);
            Play();
            Route(Key.B, true); Route(Key.B, false);
            await Task.Delay(200);
            after = Program.ReadPackets().Skip(count).ToArray();
            if (after.Length != 2 || !after[0].StartsWith("0200") || !after[1].StartsWith("0201"))
                throw new Exception("Input after recovery " + string.Join(" ", after));
            Console.WriteLine("PASS · the key map works on the new channel");

            overlay.TogglePanel();
            await Task.Delay(120);
            surface.Place("Swipe", .65, .25);
            await Drop();
            if (!overlay.EditorVisible || !surface.Map.Nodes.Any(n => n.Tool == "Swipe")) throw new Exception("Lost an unsaved draft");
            overlay.ClosePanel(false);
            Console.WriteLine("PASS · an unsaved layout draft survives the swap");

            await Program.WaitForFixtureFocus(overlay, surface);
            File.WriteAllText(Android.Tool("refuse-control"), "1");
            File.WriteAllText(Android.Tool("drop-control"), "1");
            await Until(() => surface.InputActive?.Invoke() == false, 5, "input block", run);
            surface.ToggleGame();
            Route(Key.B, true);
            if (surface.GameMode || surface.Engine.Count != 0) throw new Exception("Input accepted without a channel");
            await Until(() => notes.Any(n => n.Contains("điều khiển mặc định")), 25, "bounded give-up", run);
            int rendered = reports;
            await Until(() => reports >= rendered + 2, 6, "video after give-up", run);
            if (overlay.IsVisible || run.IsCompleted || notes.Count(n => n.Contains("điều khiển mặc định")) != 1)
                throw new Exception("Fallback after bounded attempts");
            Console.WriteLine("PASS · four refused attempts block input, then fall back once while video keeps running");
        }
        finally
        {
            File.Delete(Android.Tool("refuse-control"));
            File.Delete(Android.Tool("drop-control"));
            session.Stop();
            await run.WaitAsync(TimeSpan.FromSeconds(12));
        }
    }

    // Android keeps the fingers of a dead server down. Whether the same session
    // reconnects or the user opens another one, the next channel must cancel them first.
    static async Task HeldAcrossLoss(Device device, Phone phone)
    {
        foreach (bool sameSession in new[] { true, false })
        {
            var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
            prefs.Active.Nodes.Add(new("B", .3, .3));
            var session = new Session(device, phone, prefs, () => { }, Console.WriteLine, _ => { });
            var run = session.Run();
            Overlay? first = null, second = null;
            try
            {
                await Until(() => (first = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible)) != null, 15, "video", run);
                var surface = ((Grid)first!.Content).Children.OfType<Surface>().Single();
                await Program.WaitForFixtureFocus(first, surface);
                surface.Engine.Key("B", true);
                await Task.Delay(150);
                var sent = Program.ReadPackets();
                if (surface.Engine.Count != 1 || !sent[^1].StartsWith("0200")) throw new Exception("Held contact before the loss");
                // The control server dies first, so no lift reaches the phone.
                File.WriteAllText(Android.Tool("refuse-control"), "1");
                File.WriteAllText(Android.Tool("drop-control"), "1");
                await Until(() => surface.InputActive?.Invoke() == false, 5, "control drop", run);
                File.WriteAllText(Android.Tool("drop-stream"), "1");
                await Until(() => !first.IsVisible, 8, "video drop");
                if (!sameSession)
                {
                    session.Stop();
                    try { await run.WaitAsync(TimeSpan.FromSeconds(12)); } catch (OperationCanceledException) { }
                }
                if (Program.ReadPackets().Length != sent.Length) throw new Exception("A lift reached a dead server");
                // Seen on a real phone: the first video after the cable returns fails once.
                if (sameSession) File.WriteAllText(Android.Tool("reject-video-once"), "1");
                File.Delete(Android.Tool("drop-stream"));
                File.Delete(Android.Tool("refuse-control"));
                if (!sameSession)
                {
                    session = new Session(device, phone, prefs, () => { }, Console.WriteLine, _ => { });
                    run = session.Run();
                }
                await Until(() => (second = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible && w != first)) != null, 25, "next channel", run);
                await Task.Delay(300);
                var after = Program.ReadPackets().Skip(sent.Length).ToArray();
                if (!Cancelled(after, [sent[^1].Substring(4, 16)]))
                    throw new Exception("Expected one cancelled gesture, got " + string.Join(" ", after));
                if (sameSession && (File.Exists(Android.Tool("reject-video-once")) || Application.Current.Windows.OfType<PlayerWindow>().SingleOrDefault() is not { Attached: true }))
                    throw new Exception("One failed start after reconnecting dropped the integrated window");
                Console.WriteLine("PASS · a finger held when the phone vanished is cancelled once by " + (sameSession ? "the reconnected session" : "the next session"));
            }
            finally
            {
                File.Delete(Android.Tool("drop-stream"));
                File.Delete(Android.Tool("refuse-control"));
                File.Delete(Android.Tool("drop-control"));
                File.Delete(Android.Tool("reject-video-once"));
                if (!run.IsCompleted) { session.Stop(); await run.WaitAsync(TimeSpan.FromSeconds(12)); }
            }
        }
    }

    static async Task Reconnect(Device device, Phone phone)
    {
        var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
        List<string> notes = [];
        var session = new Session(device, phone, prefs, () => { }, m => { Console.WriteLine(m); notes.Add(m); }, _ => { });
        var run = session.Run();
        Overlay? previous = null;
        int packets = Program.ReadPackets().Length;
        try
        {
            for (int loss = 1; loss <= 6; loss++)
            {
                Overlay? current = null;
                await Until(() => (current = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible && w != previous)) != null,
                    25, "session " + loss, run);
                previous = current;
                await Task.Delay(300);
                // An unplugged cable kills the touch channel and the video together.
                // Refuse new channels so the video dies while one is still reopening.
                if (loss % 2 == 0)
                {
                    File.WriteAllText(Android.Tool("refuse-control"), "1");
                    File.WriteAllText(Android.Tool("drop-control"), "1");
                    await Until(() => !File.Exists(Android.Tool("drop-control")), 5, "control drop " + loss);
                }
                File.WriteAllText(Android.Tool("drop-stream"), "1");
                await Until(() => !previous!.IsVisible, 8, "drop " + loss);
                File.Delete(Android.Tool("drop-stream"));
                File.Delete(Android.Tool("refuse-control"));
            }
            try { await run.WaitAsync(TimeSpan.FromSeconds(12)); throw new Exception("Reconnected without a limit"); }
            catch (IOException e) when (e.Message.Contains("5 lần")) { }
            // Each new channel cancels what the dead one may have left. Never a press or a movement.
            var sent = Program.ReadPackets().Skip(packets).ToArray();
            if (notes.Count(n => n.StartsWith("Đã tìm lại điện thoại")) != 5 || sent.Any(p => !p.StartsWith("0203") && !p.StartsWith("0201")) ||
                sent.Select(p => p.Substring(4, 16)).Distinct().Count() > 1 ||
                Application.Current.Windows.OfType<PlayerWindow>().Any()) throw new Exception("Reconnect count, replay or orphan");
            Console.WriteLine("PASS · five consecutive losses recover, the sixth stops, no input replay or orphan window");
        }
        finally
        {
            File.Delete(Android.Tool("drop-stream"));
            File.Delete(Android.Tool("refuse-control"));
            if (!run.IsCompleted) { session.Stop(); await run.WaitAsync(TimeSpan.FromSeconds(12)); }
        }
    }
}
