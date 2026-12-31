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
    }

    static async Task Until(Func<bool> ready, double seconds, string what, Task? run = null)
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
            int Reopened() => notes.Count(n => n.StartsWith("Đã mở lại kênh"));
            async Task Drop()
            {
                int before = Reopened();
                File.WriteAllText(Android.Tool("drop-control"), "1");
                await Until(() => Reopened() > before, 12, "touch channel", run);
            }

            await Program.WaitForFixtureFocus(overlay, surface);
            Route(Key.B, true); Route(Key.V, true);
            if (surface.Engine.Count != 2) throw new Exception("Two held contacts before the drop");
            await Task.Delay(150);
            var held = Program.ReadPackets().TakeLast(2).Select(p => p.Substring(4, 16)).Order().ToArray();
            int count = Program.ReadPackets().Length;
            await Drop();
            await Task.Delay(250);
            var after = Program.ReadPackets().Skip(count).ToArray();
            if (after.Length != 2 || after.Any(p => !p.StartsWith("0201")) ||
                !after.Select(p => p.Substring(4, 16)).Order().SequenceEqual(held))
                throw new Exception("Expected exactly the two missing lifts, got " + string.Join(" ", after));
            if (surface.Engine.Count != 0 || !overlay.IsVisible || !player.Attached || player.Child != child || last?.VideoRun != 1)
                throw new Exception("Touch recovery disturbed the picture or kept a contact");
            Console.WriteLine("PASS · dead touch channel reopens under the same video, lifts two held fingers and replays nothing");

            await Program.WaitForFixtureFocus(overlay, surface);
            count = Program.ReadPackets().Length;
            Route(Key.B, false); Route(Key.V, false);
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
            Route(Key.B, true);
            if (surface.Engine.Count != 0) throw new Exception("Input accepted without a channel");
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
}
