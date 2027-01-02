using BDuong;

// The camera finger may cross buttons but must never land on one: the game would
// press that button and the camera would stay dead until the next lift.
static class LandingChecks
{
    // Buttons packed along the right edge, as in most shooters on a phone.
    internal static Layout Hud() => new()
    {
        Nodes = [new("WASD", .18, .72), new("Look", .97, .94), new("Mouse1", .82, .84), new("Mouse2", .93, .55),
            new("Space", .92, .69), new("C", .93, .9), new("Z", .86, .9), new("R", .885, .09), new("D1", .855, .15),
            new("D2", .885, .155), new("D3", .91, .15), new("F", .935, .37), new("G", .875, .365), new("H", .82, .37),
            new("E", .67, .915), new("Q", .73, .94), new("Mouse4", .575, .855), new("Mouse5", .67, .475)],
        Radius = .14, Aim = new Aim().Balanced(),
        Fps = new FpsControls() { Feel = MouseFeel.Competitive, FireLock = true, Worker = true, LastDirection = true }
    };

    static double Gap(Binding b, Contact c, double aspect) =>
        Math.Sqrt(Math.Pow((b.X - c.X) * aspect, 2) + Math.Pow(b.Y - c.Y, 2));

    public static void Run(Action<bool, string> check)
    {
        foreach (double aspect in new[] { 4d / 3, 16d / 9, 2340d / 1080, 20d / 9 })
        foreach (var mode in Enum.GetValues<CameraMode>())
        foreach (bool paired in new[] { false, true })
        foreach (double speed in new[] { 3d, 12d, 40d })
        {
            var map = Hud();
            map.Aim = map.Aim with { Camera = mode };
            if (paired) map.PairMouse(false);
            map = Layout.Read(map.Export());
            int width = (int)Math.Round(1080 * aspect);
            var output = new List<Contact>();
            var e = new TouchEngine(map, output.Add) { Aspect = aspect, TouchPixels = (width, 1080), CoalesceLookPixels = true };
            e.PreparePlayback();
            var frames = new LookFrames(120, 1000);
            var buttons = map.Nodes.Where(n => n.Key is not ("WASD" or "Look")).ToArray();
            var random = new Random(1560);
            long x = 0, y = 0, outX = 0, outY = 0;
            int downs = 0;
            bool clear = true, inside = true, exact = true;
            Contact prior = default;
            int ms = 0, length = 0;
            double vx = 0, vy = 0, ax = 0, ay = 0;
            for (int t = 1; t <= 20000; t++)
            {
                if (ms++ >= length)
                {
                    double angle = (random.NextDouble() - .5) * (random.Next(5) == 0 ? 3 : .7);
                    double way = random.Next(2) == 0 ? 1 : -1;
                    (vx, vy, ms, length) = (way * speed * .8 * Math.Cos(angle), speed * .8 * Math.Sin(angle), 0, random.Next(150, 450));
                }
                ax += vx; ay += vy;
                int ix = (int)ax, iy = (int)ay;
                ax -= ix; ay -= iy; x += ix; y += iy;
                frames.AddTimed(ix, iy, map.Aim, t, 800, map.Fps.Feel);
                if (t * 120 / 1000 == (t - 1) * 120 / 1000) continue;
                frames.Flush(e);
                foreach (var c in output)
                {
                    inside &= e.CameraArea.Contains(c.X, c.Y);
                    if (c.Action == 0)
                    {
                        downs++;
                        // One pixel of slack keeps the fraction carried across the lift.
                        foreach (var b in buttons)
                            clear &= Gap(b, c, aspect) >= (b.Fire || b.Key == "Mouse1" ? .10 : .075) - 2d / 1080;
                        clear &= c.X > .06 / aspect - 1e-3 && c.X < 1 - .06 / aspect + 1e-3 && c.Y is > .059 and < .941;
                    }
                    else if (c.Action == 2)
                    {
                        outX += Contact.Pixel(c.X, width) - Contact.Pixel(prior.X, width);
                        outY += Contact.Pixel(c.Y, 1080) - Contact.Pixel(prior.Y, 1080);
                    }
                    prior = c;
                }
                output.Clear();
                // Whole pixels at both ends of a stroke, never a loss that grows with lifts.
                exact &= Math.Abs(outX - x * width / 1920d) <= 2.5 && Math.Abs(outY - y) <= 2.5;
            }
            check(downs > 5 && clear && inside && e.ClippedSweeps == 0,
                $"Camera lands clear of every button · {mode} · {aspect:0.00} · {speed} · {paired} · {downs}");
            check(exact, $"A moved landing keeps every pixel of travel · {mode} · {aspect:0.00} · {speed} · {paired}");
        }

        // Without buttons nearby the chosen origin is used as it is.
        var open = new Layout { Nodes = [new("WASD", .15, .75), new("Look", .6, .45)], Aim = new Aim().Balanced() };
        var first = new List<Contact>();
        new TouchEngine(open, first.Add) { Aspect = 20d / 9 }.Look(.01, 0);
        check(first[0] is { Action: 0, X: .60, Y: .45 }, "a clear origin stays where the player put it");

        // A Look point dropped on a mapped control stays there: twin-stick shooters aim with that stick.
        foreach (bool indexed in new[] { true, false })
        {
            var twin = new Layout { Nodes = [new("WASD", .18, .72), new("Look", .82, .72), new("Mouse1", .822, .725), new("Space", .93, .5)] };
            var presses = new List<Contact>();
            var aim = new TouchEngine(twin, presses.Add) { Aspect = 20d / 9 };
            if (indexed) aim.PreparePlayback();
            for (int i = 0; i < 300; i++) aim.Look(i % 60 < 30 ? .02 : -.02, 0);
            check(aim.CameraResets > 3 && presses.Where(c => c.Action == 0).All(c => c is { X: .82, Y: .72 }), "a Look point on a stick keeps its place");
            aim.Release();
            presses.Clear();
            twin.Aim = new Aim().Balanced() with { StartX = .82, StartY = .72 };
            if (indexed) aim.PreparePlayback();
            aim.Look(.001, 0);
            check(Math.Sqrt(Math.Pow((presses[0].X - .822) * 20 / 9, 2) + Math.Pow(presses[0].Y - .725, 2)) >= .0999, "an automatic origin leaves the button");
            aim.Release();
        }

        // A zone drawn right on a button still works, as before, when nothing is free.
        var tight = Hud();
        tight.Aim = new Aim(.915, .35, .955, .39, true);
        var taken = new List<Contact>();
        var forced = new TouchEngine(tight, taken.Add) { Aspect = 20d / 9 };
        for (int i = 0; i < 40; i++) forced.Look(i % 2 == 0 ? .01 : -.01, 0);
        check(forced.Looking && taken.All(c => forced.CameraArea.Contains(c.X, c.Y)), "a covered zone never disables the camera");
        forced.Release();

        // Restarts happen in the middle of a fight, so they must not allocate.
        var hot = new TouchEngine(Layout.Read(Hud().Export()), static _ => { }) { Aspect = 20d / 9, TouchPixels = (2400, 1080) };
        hot.PreparePlayback();
        void Sweep() { for (int i = 0; i < 4000; i++) hot.Look(i % 200 < 100 ? .03 : -.03, i % 90 < 45 ? .01 : -.01, 120, true); }
        Sweep();
        long resets = hot.CameraResets, bytes = GC.GetAllocatedBytesForCurrentThread();
        Sweep();
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        check(hot.CameraResets > resets + 100 && bytes == 0, $"landing search is free of allocations ({bytes} bytes)");
        hot.Release();
    }
}
