using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using BDuong;
using BDuongStacks;

// Real phone only, started by hand. Answers one question the fixture cannot:
// which fingers Android still holds after a control server dies, and whether
// one cancelled gesture from the next server clears them. Never prints the serial.
internal static class DeviceTouchTest
{
    static readonly Regex Pointer = new(@"Pointer\(id=(\d+)", RegexOptions.NonBacktracking);
    static string serial = "", package = "";
    static int width, height;

    static async Task<(Device, Phone)> Connect(string allowed)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        if (File.Exists(Android.Tool("fixture-only"))) throw new Exception("Needs the real engine");
        if (!ForegroundApp.Valid(allowed)) throw new ArgumentException("Invalid package");
        package = allowed;
        var ready = Device.Parse(await Android.Adb(default, "devices", "-l")).Where(d => d.State == "device" && Diagnostics.IsUsb(d)).ToArray();
        if (ready.Length != 1) throw new Exception($"Need exactly one authorized USB phone, found {ready.Length}");
        serial = ready[0].Serial;
        var phone = await Android.Probe(serial, default);
        (width, height) = (phone.Width, phone.Height);
        await Guard();
        if ((await Held()).Length is > 0 and var stuck)
        {
            // Left by an earlier failed run, or a real finger. Only the first can be cancelled.
            await using var clean = Link();
            await clean.Open(default);
            Send(clean, new(8000, 3, .5, .2)); Send(clean, new(8000, 1, .5, .2));
            await Task.Delay(400);
            int rest = (await Held()).Length;
            Console.WriteLine($"Leftover fingers {stuck}, after one cancel {rest}");
            if (rest != 0) throw new Exception("Someone is touching the phone");
        }
        Console.WriteLine($"Android API {phone.Api}, {width}x{height}");
        return (ready[0], phone);
    }

    internal static async Task<int> Run(string allowed)
    {
        await Connect(allowed);
        foreach (var (name, fingers, signal) in new[]
            { ("SIGTERM, 1 finger", 1, "-15"), ("SIGTERM, 3 fingers", 3, "-15"), ("SIGKILL, 3 fingers", 3, "-9"), ("socket closed, 3 fingers", 3, "") })
            await Case(name, fingers, signal);
        return 0;
    }

    static async Task Case(string name, int fingers, string signal)
    {
        var before = await Servers();
        await using var old = Link();
        await old.Open(default);
        var points = Enumerable.Range(0, fingers).Select(i => new Contact(9000 + i, 0, .3 + .2 * i, .2)).ToArray();
        await using var fresh = Link();
        bool down = false;
        try
        {
            await Guard();
            down = true;
            foreach (var p in points) Send(old, p);
            await Task.Delay(250);
            var held = await Held();
            var mine = (await Servers()).Except(before).ToArray();
            if (mine.Length != 1) throw new Exception($"Expected one new control server, found {mine.Length}");
            var clock = Stopwatch.StartNew();
            if (signal.Length > 0) await Android.Adb(default, "-s", serial, "shell", "kill", signal, mine[0]);
            else await old.DisposeAsync();
            while (signal.Length > 0 && !old.Failed && clock.ElapsedMilliseconds < 5000) await Task.Delay(10);
            Console.WriteLine($"{name}: held {held.Length}, loss noticed={old.Failed} after {clock.ElapsedMilliseconds} ms");
            await Task.Delay(500);
            var soon = await Held();
            await Task.Delay(2500);
            var stuck = await Held();
            await fresh.Open(default);
            var opened = await Held();
            await Guard();
            var (left, w, h) = old.Unlifted();
            fresh.QueueContacts(left, w, h);
            await Task.Delay(400);
            var lifted = await Held();
            // A new press must still start and end cleanly.
            Send(fresh, new(9100, 0, .5, .2));
            await Task.Delay(200);
            var pressed = await Held();
            Send(fresh, new(9100, 1, .5, .2));
            await Task.Delay(200);
            var final = await Held();
            down = final.Length != 0;
            // A cancel may repeat. One without a gesture must be ignored.
            Send(fresh, new(9200, 3, .5, .2)); Send(fresh, new(9200, 1, .5, .2));
            Send(fresh, new(9201, 0, .5, .2));
            await Task.Delay(200);
            var extra = await Held();
            Send(fresh, new(9201, 1, .5, .2));
            await Task.Delay(200);
            Console.WriteLine($"  after a spare cancel, press: {extra.Length}, released: {(await Held()).Length}");
            Console.WriteLine($"  left after 0.5 s: {soon.Length}, 3 s: {stuck.Length}, new server open: {opened.Length}, after cancel: {lifted.Length}, new press: {pressed.Length}, released: {final.Length}");
        }
        finally
        {
            if (down)
            {
                Send(fresh, points[0] with { Action = 3 }); Send(fresh, points[0] with { Action = 1 });
                await Task.Delay(300);
                Console.WriteLine($"  cleanup, still held: {(await Held()).Length}");
            }
        }
    }

    // The person pulls the cable twice while the real session holds one finger.
    // Uses the production session with throwaway settings, never the saved profile.
    internal static async Task<int> Cable(string allowed)
    {
        var (device, phone) = await Connect(allowed);
        var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
        prefs.Active.Nodes.Add(new("B", .3, .2));
        var session = new Session(device, phone, prefs, () => { }, m => Console.WriteLine("  app: " + m), _ => { });
        var run = session.Run();
        Overlay? previous = null, current = null;
        async Task Next()
        {
            for (int i = 0; i < 600; i++)
            {
                if (run.IsCompleted) await run;
                current = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible && w != previous);
                if (current != null) return;
                await Task.Delay(100);
            }
            throw new TimeoutException("No session");
        }
        try
        {
            await Next();
            for (int pull = 1; pull <= 2; pull++)
            {
                var surface = ((Grid)current!.Content).Children.OfType<Surface>().Single();
                for (int i = 0; i < 100 && !current.HasInputFocus; i++) { current.Activate(); await Task.Delay(200); }
                // Android may show its own USB dialog after the cable returns.
                for (int i = 0; i < 60; i++)
                {
                    try { await Guard(); break; }
                    catch (Exception) when (i < 59) { await Task.Delay(1000); }
                }
                surface.Engine.Key("B", true);
                await Task.Delay(300);
                Console.WriteLine($"PULL {pull}: holding {(await Held()).Length} finger. Unplug now, plug back within 20 s.");
                int last = 0;
                var clock = Stopwatch.StartNew();
                while (current.IsVisible && clock.Elapsed.TotalSeconds < 120)
                {
                    try { last = (await Held()).Length; } catch (Exception e) when (e is IOException or TimeoutException) { }
                    await Task.Delay(200);
                }
                if (current.IsVisible) throw new TimeoutException("The cable was not pulled");
                Console.WriteLine($"PULL {pull}: phone gone, held just before {last}");
                previous = current;
                await Next();
                await Task.Delay(600);
                Console.WriteLine($"PULL {pull}: reconnected, still held {(await Held()).Length}");
            }
            return 0;
        }
        finally
        {
            session.Stop();
            try { await run.WaitAsync(TimeSpan.FromSeconds(12)); } catch (Exception e) when (e is OperationCanceledException or IOException or TimeoutException) { }
        }
    }

    static TouchLink Link() => new(serial, new SessionLatency(), m => Console.WriteLine("  link: " + m), false, false);
    static void Send(TouchLink link, Contact c) => link.QueueContacts([c], width, height);

    // Refuse to touch anything but the app named on the command line.
    static async Task Guard()
    {
        var now = ForegroundApp.Parse(await Android.Adb(default, "-s", serial, "shell", "dumpsys window | grep mCurrentFocus="));
        if (now != package) throw new Exception("Foreground app is not " + package + ". Nothing sent.");
    }

    static async Task<string[]> Held()
    {
        string dump = await Android.Adb(default, "-s", serial, "shell", "dumpsys input");
        int at = dump.IndexOf("TouchStatesByDisplay:", StringComparison.Ordinal);
        if (at < 0) throw new Exception("This Android build does not list touch states");
        int end = dump.IndexOf("CursorStatesByDisplay:", at, StringComparison.Ordinal);
        string section = end < 0 ? dump[at..] : dump[at..end];
        return [.. section.Split("touchingPointers=[").Skip(1)
            .SelectMany(x => Pointer.Matches(x.Split("downTimeInTarget")[0]).Select(m => m.Groups[1].Value)).Distinct()];
    }

    // Our control-only servers. The caller compares sets, so a running app session is never picked.
    static async Task<string[]> Servers() =>
        [.. (await Android.Adb(default, "-s", serial, "shell", "ps -A -o PID,ARGS")).Split('\n').Select(x => x.Trim())
            .Where(x => x.Contains(" app_process / com.genymobile.scrcpy.Server ") && !x.Contains("CLASSPATH=") && x.Contains("video=false"))
            .Select(x => x.Split(' ')[0])];
}
