using BDuong;

// One thumb: the finger that holds the shot also turns the camera, for games that
// ignore a second finger while their fire button is down.
static class OneThumbChecks
{
    const double Aspect = 2340d / 1080;
    const int Width = 2340, Height = 1080;

    static Layout Map(bool pairedMouse = false)
    {
        var map = LandingChecks.Hud();
        if (pairedMouse) map.PairMouse(false);
        int shot = map.Nodes.FindIndex(n => n.Key == "Mouse1");
        map.Nodes[shot] = map.Nodes[shot] with { OneThumb = true };
        return Layout.Read(map.Export());
    }

    static TouchEngine Engine(Layout map, List<Contact> log, bool indexed = true)
    {
        var e = new TouchEngine(map, log.Add) { Aspect = Aspect, TouchPixels = (Width, Height), CoalesceLookPixels = true };
        if (indexed) e.PreparePlayback();
        return e;
    }

    public static void Run(Action<bool, string> check)
    {
        foreach (bool indexed in new[] { true, false })
        foreach (bool paired in new[] { true, false })
        {
            var map = Map(paired);
            var shot = map.Nodes.Single(n => n.Key == "Mouse1");
            var log = new List<Contact>();
            var e = Engine(map, log, indexed);
            e.Key("W", true); e.Key("D", true);
            long stick = log[0].Id;
            e.Look(.02, .01, accelerated: true);
            long camera = log[^1].Id;
            log.Clear();
            e.Key("Mouse1", true);
            check(log.Count == 2 && log[0] is { Action: 1 } up && up.Id == camera &&
                log[1] == new Contact(log[1].Id, 0, shot.X, shot.Y) && e.ThumbOnShot && !e.Looking && e.Turning && e.Count == 2,
                "the thumb leaves the camera before it presses the shot");
            long finger = log[1].Id;
            log.Clear();
            e.Look(-.05, -.04, accelerated: true);
            check(log.Count > 0 && log.All(c => c.Id == finger && c.Action == 2) &&
                Math.Abs(log[^1].X - shot.X + .05 * map.SensitivityX) < 1e-9 &&
                Math.Abs(log[^1].Y - shot.Y + .04 * map.SensitivityY) < 1e-9, "the same finger drags with normal sensitivity");
            check(e.HoldingFire("Mouse1") == paired && e.Combat == paired, "a marked shot still counts as combat");
            if (paired)
            {
                e.Key("Mouse2", true);
                long scope = log[^1].Id;
                log.Clear();
                e.Look(.01, .01, accelerated: true);
                check(e.ScopedCombat && e.Count == 3 && log.All(c => c.Id != scope && c.Id != stick), "the scope finger stays put");
                e.Key("Mouse2", false);
            }
            var last = log.Last(c => c.Id == finger);
            log.Clear();
            e.Key("Mouse1", false);
            check(log.Count == 1 && log[0] == last with { Action = 1 } && !e.ThumbOnShot && !e.Turning && e.Count == 1, "one release where the thumb is");
            e.Look(.01, 0, accelerated: true);
            check(e.Looking && log[1].Action == 0 && log[1].X != shot.X, "the camera finger returns with the next motion");
            e.Key("Mouse1", true); e.Look(.1, .1, accelerated: true);
            e.ReleaseForCursor();
            check(e.Count == 0 && !e.ThumbOnShot && log.GroupBy(c => c.Id).All(g => g.Last().Action == 1), "F1 lifts a dragged shot");
            e.Look(.01, 0, accelerated: true);
            check(e.Looking, "no stale thumb after F1");
            e.Release();
        }

        // A long drag leaves the screen: press the same button again and keep every pixel.
        foreach (var (dx, dy) in new[] { (.031, 0d), (-.043, 0d), (0d, .027), (0d, -.05), (.024, .017), (-.02, .03) })
        foreach (bool flick in new[] { false, true })
        {
            var map = Map();
            map.SensitivityX = map.SensitivityY = 1;
            var shot = map.Nodes.Single(n => n.Key == "Mouse1");
            var log = new List<Contact>();
            var e = Engine(map, log);
            e.Key("Mouse1", true);
            double wantX = 0, wantY = 0;
            int outX = 0, outY = 0, down = 0;
            bool valid = true;
            Contact prior = log[0];
            log.Clear();
            for (int i = 0; i < 900; i++)
            {
                double scale = flick && i % 90 == 0 ? 40 : 1;
                e.Look(dx * scale, dy * scale, accelerated: true);
                wantX += dx * scale * Width; wantY += dy * scale * Height;
                foreach (var c in log)
                {
                    valid &= c.X is >= .0099 and <= .9901 && c.Y is >= .0099 and <= .9901;
                    if (c.Action == 0)
                    {
                        down++;
                        valid &= Math.Abs(c.X - shot.X) * Width <= 1 && Math.Abs(c.Y - shot.Y) * Height <= 1;
                    }
                    if (c.Action == 2)
                    {
                        outX += Contact.Pixel(c.X, Width) - Contact.Pixel(prior.X, Width);
                        outY += Contact.Pixel(c.Y, Height) - Contact.Pixel(prior.Y, Height);
                    }
                    prior = c;
                }
                log.Clear();
                valid &= e.Count == 1 && e.ThumbOnShot && Math.Abs(outX - wantX) <= 1.01 && Math.Abs(outY - wantY) <= 1.01;
            }
            check(valid && down > 10 && e.CameraResets == down && e.ClippedSweeps == 0, $"A dragged shot restarts on its button · {dx} {dy} {flick} {down}");
            e.Key("Mouse1", false);
            check(e.Count == 0 && log.Count == 1, "one release after many restarts");
        }

        // A button on the very edge holds still there instead of tapping in place.
        var corner = Map();
        int edge = corner.Nodes.FindIndex(n => n.Key == "Mouse1");
        corner.Nodes[edge] = corner.Nodes[edge] with { X = .97, Y = .5 };
        var held = new List<Contact>();
        var still = Engine(corner, held);
        still.Key("Mouse1", true);
        for (int i = 0; i < 50; i++) still.Look(.05, 0, accelerated: true);
        check(held.Count(c => c.Action == 0) == 1 && still.Count == 1 && held[^1].X <= .99, "no tapping on the edge");
        still.Release();

        // One key, two points: only the chosen finger follows the mouse.
        var both = Map();
        both.Nodes.Add(new("Mouse1", .33, .12) { Together = true });
        both.Nodes[both.Nodes.FindIndex(n => n.Key == "Mouse1")] = both.Nodes.First(n => n.Key == "Mouse1") with { Together = true };
        both = Layout.Read(both.Export());
        foreach (bool indexed in new[] { true, false })
        {
            var log = new List<Contact>();
            var e = Engine(both, log, indexed);
            e.Key("Mouse1", true);
            long fixedId = log.Single(c => c.X == .33).Id;
            e.Look(-.3, -.2, accelerated: true);
            check(e.Count == 2 && log.Count(c => c.Id == fixedId) == 1 && log[^1].Id != fixedId && log[^1].Action == 2, "a second point of the group stays still");
            e.Key("Mouse1", false);
            check(e.Count == 0 && !e.ThumbOnShot, "group release");
        }

        // Two keys on one marked shot share the finger until the last one lifts.
        var shared = Map(true);
        var point = shared.Nodes.Single(n => n.Key == "Mouse1");
        shared.Nodes.Add(new("V", point.X, point.Y));
        shared = Layout.Read(shared.Export());
        var twin = new List<Contact>();
        var pair = Engine(shared, twin);
        pair.Key("Mouse1", true); pair.Key("V", true); pair.Key("Mouse1", false);
        pair.Look(-.02, 0, accelerated: true);
        check(pair.Count == 1 && pair.ThumbOnShot && twin.Count(c => c.Action == 0) == 1 && twin[^1].Action == 2, "shared shot keeps turning");
        pair.Key("V", false);
        check(pair.Count == 0 && !pair.ThumbOnShot, "last owner lifts the dragged shot");

        // A game that needs one thumb drags its shot without any setup.
        foreach (bool indexed in new[] { true, false })
        foreach (bool right in new[] { true, false })
        foreach (bool mirrored in new[] { true, false })
        foreach (bool paired in new[] { true, false })
        {
            var plain = LandingChecks.Hud();
            if (paired) plain.PairMouse(false);
            int mouse = plain.Nodes.FindIndex(n => n.Key == "Mouse1");
            plain.Nodes[mouse] = plain.Nodes[mouse] with { X = right ? .82 : .32 };
            if (mirrored)
            {
                plain.Nodes = [.. plain.Nodes.Select(n => n with { X = 1 - n.X })];
                plain.Aim = plain.Aim with { Left = 1 - plain.Aim.Right, Right = 1 - plain.Aim.Left, StartX = 1 - plain.Aim.OriginX, StartY = plain.Aim.OriginY };
            }
            plain = Layout.Read(plain.Export());
            foreach (bool game in new[] { false, true })
            {
                var log = new List<Contact>();
                var e = Engine(plain, log, indexed);
                e.OneThumb = game;
                e.Look(.01, 0, accelerated: true);
                e.Key("Mouse1", true);
                bool drags = game && right;
                check(e.ThumbOnShot == drags && e.Looking == !drags, $"only a shot under the camera thumb is dragged · {right} {mirrored} {paired} {game}");
                log.Clear();
                e.Look(-.02, .01, accelerated: true);
                Span<FingerView> fingers = new FingerView[10];
                int shown = e.CopyFingers(fingers);
                check(e.Turning && log.Count > 0 && shown == (drags ? 1 : 2) &&
                    (!drags || fingers[0].Role == FingerRole.Fire && fingers[0].Id == log[^1].Id), "the dragged shot is still shown as the shot");
                e.Release();
                check(e.Count == 0 && e.OneThumb == game, "the game choice outlives a release");
            }
            // The player's own choice wins over the game in both directions.
            foreach (bool choice in new[] { true, false })
            {
                var own = Layout.Read(plain.Export());
                int i = own.Nodes.FindIndex(n => n.Key == "Mouse1");
                own.Nodes[i] = own.Nodes[i] with { OneThumb = choice };
                var e = Engine(own, [], indexed);
                e.OneThumb = !choice;
                e.Key("Mouse1", true);
                check(e.ThumbOnShot == choice, "an explicit choice wins");
                e.Release();
            }
        }
        var marked = LandingChecks.Hud();
        int wheel = marked.Nodes.Count;
        marked.Nodes.Add(new("WheelDown", .83, .92) { Fire = true });
        check(marked.IsShot(marked.Nodes.Single(n => n.Key == "Mouse1")) && !marked.IsShot(marked.Nodes[wheel]) &&
            !marked.IsShot(marked.Nodes.Single(n => n.Key == "Mouse2")), "a wheel notch never takes the camera");
        marked.Nodes[marked.Nodes.FindIndex(n => n.Key == "Mouse2")] = marked.Nodes.Single(n => n.Key == "Mouse2") with { Fire = true };
        check(!marked.IsShot(marked.Nodes.Single(n => n.Key == "Mouse1")) && marked.IsShot(marked.Nodes.Single(n => n.Key == "Mouse2")),
            "a marked mouse button replaces the left one");
        check(ForegroundApp.OneThumb("com.dts.freefireth") && ForegroundApp.OneThumb("com.dts.freefiremax") &&
            !ForegroundApp.OneThumb("com.example.game") && !ForegroundApp.OneThumb(null), "only listed games");

        // Pairing the mouse never leaves the sight with the camera.
        var swapped = LandingChecks.Hud();
        swapped.Nodes[swapped.Nodes.FindIndex(n => n.Key == "Mouse2")] = swapped.Nodes.Single(n => n.Key == "Mouse2") with { OneThumb = true };
        swapped.PairMouse(false);
        check(swapped.Nodes.Single(n => n.Key == "Mouse2").OneThumb == null, "the sight stays still after pairing");

        // Profile rules.
        check(!LandingChecks.Hud().Export().Contains("OneThumb") && Layout.Read(Map().Export()).Nodes.Single(n => n.Key == "Mouse1").OneThumb == true,
            "the choice is stored only when made");
        foreach (var wrong in new Func<Binding, Binding>[] { n => n with { Pulse = true }, n => n with { Kind = "Repeat" },
            n => n with { When = TapMode.Hold }, n => n with { ContactMs = 60 } })
        {
            var timed = Map();
            int i = timed.Nodes.FindIndex(n => n.Key == "Mouse1");
            timed.Nodes[i] = wrong(timed.Nodes[i]);
            timed = Layout.Read(timed.Export());
            var e = Engine(timed, []);
            e.OneThumb = true;
            e.Look(.01, 0, accelerated: true);
            e.Key("Mouse1", true); e.Advance(1000);
            check(!e.ThumbOnShot && e.Looking && !timed.IsShot(timed.Nodes[i]), "only a held point can take the camera");
            e.Release();
        }
        foreach (bool right in new[] { true, false })
        foreach (int sweep in new[] { -1, 1 })
        {
            var training = ShooterProfile.Prepare(new());
            training.PairMouse(right);
            int fire = training.Nodes.FindIndex(n => n.Fire);
            training.Nodes[fire] = training.Nodes[fire] with { OneThumb = true };
            ShooterProfile.Verify(training, Aspect);
            check(true, "shooter profile accepts a dragged shot");
            var e = new TouchEngine(training, _ => { });
            e.PreparePlayback();
            var drill = new TouchEngine.CombatDrill(e, true);
            string trigger = training.FireButton, sight = right ? "Mouse1" : "Mouse2";
            void Press(string key, bool down = true) { e.Key(key, down); drill.Observe(); }
            void Pan(double dx) { e.Look(dx, .001, accelerated: true); drill.Observe(true); }
            Press("W"); Press("D"); Press(trigger); Press(sight); Pan(sweep * 1.5);
            Press("D", false); Press("A"); Pan(-sweep * 1.5);
            Press(sight, false); Press(trigger, false); Press("A", false); Press("W", false);
            check(drill.Step == DrillStep.Complete && e.Count == 0 && e.CameraResets > 0, "drill survives a restarted shot");
        }

        // Every contact lives once, whatever the order of keys, drags and focus changes.
        var random = new Random(1560);
        var live = new HashSet<long>();
        bool sound = true;
        string[] keys = ["W", "A", "S", "D", "Mouse1", "Mouse2", "Space", "R", "C"];
        var stress = new TouchEngine(Map(true), c => sound &= c.Action switch
        { 0 => live.Add(c.Id), 1 => live.Remove(c.Id), 2 => live.Contains(c.Id), _ => false }) { Aspect = Aspect, TouchPixels = (Width, Height) };
        stress.PreparePlayback();
        for (int i = 1; i <= 200000; i++)
        {
            if (i % 317 == 0) stress.Release();
            else if (i % 3 == 0) stress.Look(random.Next(-300, 301) / 1920d, random.Next(-200, 201) / 1080d, accelerated: true);
            else stress.Key(keys[random.Next(keys.Length)], random.Next(2) == 0);
            sound &= live.Count == stress.Count && live.Count <= 10 && !(stress.ThumbOnShot && stress.Looking);
        }
        stress.Release();
        check(sound && live.Count == 0 && !stress.ThumbOnShot, "200000 random events with a dragged shot");

        var hot = new TouchEngine(Map(), static _ => { }) { Aspect = Aspect, TouchPixels = (Width, Height) };
        hot.PreparePlayback();
        hot.Key("Mouse1", true);
        void Sweep() { for (int i = 0; i < 4000; i++) hot.Look(i % 200 < 100 ? .03 : -.03, .01, 120, true); }
        Sweep();
        long bytes = GC.GetAllocatedBytesForCurrentThread();
        Sweep();
        bytes = GC.GetAllocatedBytesForCurrentThread() - bytes;
        check(bytes == 0 && hot.CameraResets > 100, $"a dragged shot is free of allocations ({bytes} bytes)");
        hot.Release();
    }
}
