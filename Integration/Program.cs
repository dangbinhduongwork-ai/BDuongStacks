using BDuong;
using BDuongStacks;
using System.IO;
using System.Windows;

internal static class Program
{
    [STAThread]
    public static int Main()
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += async (_, _) =>
        {
            try { await Run(); app.Shutdown(0); }
            catch (Exception e) { Console.Error.WriteLine(e); app.Shutdown(1); }
        };
        return app.Run();
    }

    static async Task Run()
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Use scripts/integration.ps1");
        var device = Device.Parse(await Android.Adb(default, "devices", "-l")).Single();
        if (device.Serial != "fixture-device") throw new Exception("Missing fixture");
        var phone = await Android.Probe(device.Serial, default);
        if (phone.Hz != 120 || phone.Width != 1080) throw new Exception("probe");
        var prefs = new Preferences { Options = new() { Audio = false } };
        var done = new TaskCompletionSource<bool>();
        var session = new Session(device, phone, prefs, () => { }, Console.WriteLine, l =>
        {
            Console.WriteLine($"{l.Size} {l.Stats} {l.Decoder}");
            if (l.Stats?.Rendered > 0 && l.Size == "480 × 240" && l.Plan.Fps == 120) done.TrySetResult(true);
        });
        var run = session.Run();
        try
        {
            await Task.WhenAny(run, done.Task).WaitAsync(TimeSpan.FromSeconds(15));
            if (run.IsCompleted) await run;
            if (!done.Task.IsCompleted) throw new Exception("No decoded frames");
            var overlay = Application.Current.Windows.OfType<Overlay>().Single();
            var surface = ((System.Windows.Controls.Grid)overlay.Content).Children.OfType<Surface>().Single();
            if (!overlay.IsVisible || surface.ActualWidth < 100) throw new Exception("overlay dimensions");
            prefs.Maps["Alt"] = new Layout();
            overlay.TogglePanel();
            await Task.Delay(160);
            if (!overlay.EditorVisible || !surface.Editing) throw new Exception("Live panel missing");
            surface.Place("Swipe", .65, .25);
            overlay.ClosePanel(false);
            if (surface.Map.Nodes.Any(n => n.Tool == "Swipe") || overlay.EditorVisible) throw new Exception("Live rollback");
            overlay.TogglePanel();
            overlay.NextProfile();
            surface.Place("Zoom", .5, .5);
            overlay.ClosePanel(true);
            if (prefs.Selected != "Alt" || !prefs.Active.Nodes.Any(n => n.Tool == "Zoom")) throw new Exception("Live scheme save");
            overlay.NextProfile();
            Console.WriteLine("PASS · live controls, undo, save and scheme switch");
            surface.Engine.Key("W", true); surface.Engine.Key("Space", true);
            surface.Release();
            await Task.Delay(300);
            var packets = File.ReadAllLines(Android.Tool("packet.log"));
            if (packets.Length != 5 || !packets[0].StartsWith("0200") || !packets[1].StartsWith("0202") ||
                !packets[4].StartsWith("0201") || packets[0].Substring(36, 8) != "08700438") throw new Exception("touch");
            if (Environment.GetEnvironmentVariable("BD_TEST_DROP") == "1")
            {
                File.WriteAllText(Android.Tool("drop-stream"), "1");
                try { await run.WaitAsync(TimeSpan.FromSeconds(7)); }
                catch (IOException ex) { Console.WriteLine("Device disconnect: " + ex.Message); }
                if (Application.Current.Windows.OfType<Overlay>().Any()) throw new Exception("orphaned overlay");
            }
        }
        finally
        {
            session.Stop();
            if (!run.IsCompleted) await run.WaitAsync(TimeSpan.FromSeconds(9));
        }
        if (!File.ReadAllText(Android.Tool("bridge.log")).Contains("forward --remove")) throw new Exception("cleanup");
        Console.WriteLine("PASS · scrcpy decoder, texture + FPS logs, overlay, multi-touch transport and cleanup");
    }
}
