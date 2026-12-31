using BDuong;
using BDuongStacks;
using System.IO;
using System.Windows;
using System.Windows.Controls;

// Synthetic device only. Proves the PC side of recovery, not Android behaviour.
internal static class RecoveryTests
{
    internal static async Task Run(Phone phone)
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Missing isolated fixture");
        await Crash();
        var device = Device.Parse(await Android.Adb(default, "devices", "-l")).Single();
        await Abort(device, phone);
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
}
