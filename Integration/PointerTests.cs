using BDuong;
using BDuongStacks;
using System.Buffers.Binary;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

// The arrow that the phone draws in cursor mode. Synthetic device only: this proves what the PC
// sends and in which order, not what Android shows.
internal static class PointerTests
{
    internal static async Task Run(Phone phone)
    {
        if (!File.Exists(Android.Tool("fixture-only"))) throw new Exception("Missing isolated fixture");
        phone = phone with { Api = PhoneCursor.MinimumApi };
        var device = Device.Parse(await Android.Adb(default, "devices", "-l")).Single();
        await Arrow(device, phone);
        await Unavailable(device, phone);
    }

    // Alone, this group starts before anything has written the packet log.
    static string[] Log() => new FileInfo(Android.Tool("packet.log")) is { Exists: true, Length: > 0 } ? Program.ReadPackets() : [];
    static bool Press(string line) => line.StartsWith("0200");
    static (int X, int Y) Point(string line)
    {
        var report = Convert.FromHexString(line["uhid point ".Length..]);
        // The two low bits of X only count the reports.
        return (BinaryPrimitives.ReadUInt16LittleEndian(report.AsSpan(1)) & ~3, BinaryPrimitives.ReadUInt16LittleEndian(report.AsSpan(3)));
    }

    static async Task Arrow(Device device, Phone phone)
    {
        var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
        prefs.Active.Nodes.Add(new("B", .3, .3));
        List<string> notes = [];
        var session = new Session(device, phone, prefs, () => { }, m => { Console.WriteLine(m); notes.Add(m); }, _ => { });
        int began = Log().Length;
        var run = session.Run();
        try
        {
            Overlay? found = null;
            await RecoveryTests.Until(() => (found = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible)) != null, 15, "video", run);
            var overlay = found!;
            var surface = ((Grid)overlay.Content).Children.OfType<Surface>().Single();
            void Key(Key key, bool down) => surface.RaiseEvent(new KeyEventArgs(Keyboard.PrimaryDevice,
                PresentationSource.FromVisual(surface), 0, key) { RoutedEvent = down ? Keyboard.KeyDownEvent : Keyboard.KeyUpEvent });
            void Left(bool down) => surface.RaiseEvent(new MouseButtonEventArgs(Mouse.PrimaryDevice, Environment.TickCount, MouseButton.Left)
            { RoutedEvent = down ? Mouse.MouseDownEvent : Mouse.MouseUpEvent });
            Point At(double x, double y) => new(surface.ActualWidth * x, surface.ActualHeight * y);
            Task Until(Func<bool> ready, string what, double seconds = 8) => RecoveryTests.Until(ready, seconds, what, run);
            // The desk mouse may rest over the window and add points of its own. Ask for our own again.
            async Task Aim(double x, double y)
            {
                var (rawX, rawY) = PhoneCursor.Point(x, y, phone.Height, phone.Width, phone.Panel);
                await Until(() =>
                {
                    overlay.PointAt(At(x, y));
                    return Log().LastOrDefault(l => l.StartsWith("uhid point")) is { } last && Point(last) == (rawX & ~3, rawY);
                }, $"arrow at {x} {y}");
            }
            async Task Ready(string what)
            {
                await Program.WaitForFixtureFocus(overlay, surface);
                await Until(() => overlay.PhoneArrow, what);
            }

            await Ready("first arrow");
            var start = Log().Skip(began).Where(l => l.StartsWith("uhid")).ToArray();
            if (!start[0].StartsWith("uhid create BDuongStacks")) throw new Exception("Point before the device · " + start[0]);
            await Aim(.25, .5);
            await Aim(.9, .1);
            await Until(() => { overlay.PointAt(At(.9, .1)); return surface.Cursor == Cursors.None; }, "one arrow only");
            Console.WriteLine("PASS · the phone draws the arrow at the mouse and Windows hides its own");

            // A report that arrives after the finger would cancel it on a real phone.
            for (int i = 0; i < 12; i++)
            {
                await Aim(i % 2 == 0 ? .3 : .6, .4);
                await Until(() => { overlay.PointAt(At(.45, .2 + .01 * i)); return !Idle(); }, "fresh point");
                int before = Log().Length;
                Left(true);
                if (surface.Engine.Count != 1) throw new Exception("Cursor press");
                await Until(() => Log().Skip(before - 1).Any(Press), "press");
                Left(false);
                var lines = Log();
                int press = Array.FindLastIndex(lines, Press), point = Array.FindLastIndex(lines, press, l => l.StartsWith("uhid point"));
                if (!lines[point..press].Contains("uhid heard") || lines[point..press].Contains("uhid destroy"))
                    throw new Exception("The finger did not wait for the phone · " + string.Join(" | ", lines[Math.Max(0, point - 2)..(press + 1)]));
                await Until(() => surface.Engine.Count == 0, "lift");
            }
            bool Idle()
            {
                var lines = Log();
                int point = Array.FindLastIndex(lines, l => l.StartsWith("uhid point"));
                return point < 0 || lines[point..].Contains("uhid heard");
            }
            Console.WriteLine("PASS · a press waits until the phone has taken in the last point");

            // A drag needs an arrow that follows the hand. Android leaves its own where the press began.
            await Aim(.5, .5);
            Left(true);
            overlay.PointAt(At(.5, .5));
            if (surface.Cursor != Cursors.None) throw new Exception("A click must not flash a second arrow");
            int drag = Log().Count(l => l.StartsWith("uhid point"));
            overlay.PointAt(At(.7, .5));
            if (surface.Cursor != Cursors.Arrow) throw new Exception("No arrow during a drag");
            await Task.Delay(120);
            if (Log().Count(l => l.StartsWith("uhid point")) != drag) throw new Exception("A point was sent under a finger");
            Left(false);
            await Aim(.7, .5);
            await Until(() => { overlay.PointAt(At(.7, .5)); return surface.Cursor == Cursors.None; }, "arrow after the drag");
            Console.WriteLine("PASS · no point is sent under a finger and the PC arrow follows a drag");

            // The link stalls: the phone does not answer. The device goes first, then the finger.
            File.WriteAllText(Android.Tool("hold-echo"), "1");
            int stalled = Log().Length;
            await Until(() => { overlay.PointAt(At(.2, .2)); return Log().Skip(stalled).Any(l => l.StartsWith("uhid point")); }, "unanswered point");
            Left(true);
            await Until(() => Log().Skip(stalled).Any(Press), "press during a stall");
            Left(false);
            File.Delete(Android.Tool("hold-echo"));
            var order = Log().Skip(stalled).TakeWhile(l => !Press(l)).ToArray();
            if (order[^1] != "uhid destroy") throw new Exception("A finger followed an unanswered point · " + string.Join(" | ", order));
            await Until(() => surface.Cursor == Cursors.Arrow || overlay.PhoneArrow, "PC arrow during a stall");
            await Ready("arrow after a stall");
            await Aim(.4, .6);
            Console.WriteLine("PASS · a stalled link removes the arrow before the finger and brings it back");

            // W is already down, so F1 presses the stick in the same step.
            int game = Log().Length;
            Key(System.Windows.Input.Key.W, true);
            lock (surface.InputGate)
            {
                surface.ToggleGame();
                if (!surface.Locked || !overlay.UnregisterMouse()) throw new Exception("F1 did not start an isolated game mode");
            }
            if (overlay.PhoneArrow) throw new Exception("The arrow stayed in the game");
            await Until(() => Log().Skip(game).Any(Press), "stick");
            order = [.. Log().Skip(game).Where(l => l.StartsWith("uhid destroy") || Press(l))];
            if (order[0] != "uhid destroy") throw new Exception("The stick moved before the arrow was gone");
            overlay.PointAt(At(.3, .3));
            await Task.Delay(300);
            if (Log().Skip(game).SkipWhile(l => l != "uhid destroy").Any(l => l.StartsWith("uhid point") || l.StartsWith("uhid create")))
                throw new Exception("The pointer came back during the game");
            Key(System.Windows.Input.Key.W, false);
            surface.ToggleGame();
            await Ready("arrow after the game");
            await Aim(.35, .45);
            Console.WriteLine("PASS · F1 removes the pointer before the first finger and brings it back afterwards");

            // The choice works at once, without a new session.
            int choice = Log().Length;
            prefs.Options = prefs.Options with { PhoneCursor = false };
            await Until(() => Log().Skip(choice).Contains("uhid destroy") && surface.Cursor == Cursors.Arrow, "switch off");
            prefs.Options = prefs.Options with { PhoneCursor = true };
            await Ready("switch on");
            overlay.TogglePanel();
            await Until(() => !overlay.PhoneArrow && surface.Cursor == Cursors.Cross, "editor");
            overlay.ClosePanel(false);
            await Ready("arrow after editing");
            Console.WriteLine("PASS · the option and the key editor take the arrow away and give it back");

            // A new touch channel needs a new device.
            int dropped = Log().Length;
            File.WriteAllText(Android.Tool("drop-control"), "1");
            await Until(() => notes.Any(n => n.StartsWith("Đã mở lại kênh")), "touch channel", 12);
            await Ready("arrow on the new channel");
            if (!Log().Skip(dropped).Any(l => l.StartsWith("uhid create"))) throw new Exception("No device on the new channel");
            await Aim(.15, .85);
            Console.WriteLine("PASS · the arrow returns on a reopened touch channel");
        }
        finally
        {
            File.Delete(Android.Tool("hold-echo"));
            File.Delete(Android.Tool("drop-control"));
            session.Stop();
            await run.WaitAsync(TimeSpan.FromSeconds(12));
        }
    }

    // A phone that refuses the device, or is too old for it, keeps the arrow of Windows.
    static async Task Unavailable(Device device, Phone phone)
    {
        foreach (bool old in new[] { false, true })
        {
            var prefs = new Preferences { Options = new() { Audio = false, UseHistory = false, Integrated = true } };
            var session = new Session(device, old ? phone with { Api = PhoneCursor.MinimumApi - 1 } : phone, prefs, () => { }, Console.WriteLine, _ => { });
            File.WriteAllText(Android.Tool("no-uhid"), "1");
            int began = Log().Length, asked = Asked();
            var run = session.Run();
            try
            {
                Overlay? overlay = null;
                await RecoveryTests.Until(() => (overlay = Application.Current.Windows.OfType<Overlay>().SingleOrDefault(w => w.IsVisible)) != null, 15, "video", run);
                var surface = ((Grid)overlay!.Content).Children.OfType<Surface>().Single();
                await Program.WaitForFixtureFocus(overlay, surface);
                await Task.Delay(1200);
                surface.Engine.Move("direct", .5, .5);
                surface.Engine.Up("direct");
                await Task.Delay(200);
                if (overlay.PhoneArrow || surface.Cursor != Cursors.Arrow || Log().Skip(began).Any(l => l.StartsWith("uhid")) ||
                    !Log().Skip(began).Any(Press) || Asked() - asked != (old ? 0 : 1))
                    throw new Exception($"Fallback to the PC arrow · old {old}, asked {Asked() - asked}");
            }
            finally
            {
                File.Delete(Android.Tool("no-uhid"));
                session.Stop();
                await run.WaitAsync(TimeSpan.FromSeconds(12));
            }
        }
        Console.WriteLine("PASS · a phone without the virtual pointer keeps the Windows arrow and is asked only once");
        static int Asked() => File.ReadAllLines(Android.Tool("bridge.log")).Count(l => l.Contains("/dev/uhid"));
    }
}
