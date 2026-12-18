using BDuong;

static class CombatMatrix
{
    public static void Run(Action<bool, string> check)
    {
        foreach (int poll in new[] { 125, 500, 1000, 2000, 4000, 8000 })
        foreach (int hz in new[] { 60, 90, 120, 144, 240 })
        foreach (bool right in new[] { false, true })
        {
            var pair = ShooterProfile.Prepare(new Layout());
            pair.PairMouse(right);
            pair.Fps = pair.Fps with { MatchAspect = true, RightScale = .75 };
            var events = new List<Contact>();
            var touch = new TouchEngine(pair, events.Add) { Aspect = 20d / 9, TouchPixels = (2400, 1080) };
            touch.PreparePlayback();
            var region = touch.CameraArea;
            touch.Key("W", true); touch.Key("D", true);
            touch.Key("Mouse2", true); touch.Key("Mouse1", true);
            var pinned = events.Where(c => c.Action == 0).Select(c => c.Id).ToHashSet();
            var frames = new LookFrames(hz, poll);
            for (int i = 1; i <= poll; i++)
            {
                frames.AddTimed((i * 10 / poll) % 2 == 0 ? 8 : -8, i % 3 - 1, pair.Aim, i, 800, MouseFeel.Competitive);
                if (i * hz / poll != (i - 1) * hz / poll) frames.Flush(touch);
                if (i == poll / 2) { touch.Key("A", true); touch.Key("D", false); }
            }
            bool holds = touch.Combat && touch.Count == 4 && pinned.Count == 3 &&
                events.Where(c => !pinned.Contains(c.Id)).All(c => region.Contains(c.X, c.Y));
            touch.Release();
            check(holds && touch.Count == 0 && events.GroupBy(c => c.Id).All(g =>
                g.First().Action == 0 && g.Last().Action == 1 && g.Count(c => c.Action == 1) == 1),
                $"paired raw input and blur {poll}/{hz}/{right}");
        }
        check(MotionSource.Current(int.MaxValue - 1, int.MinValue + 1, 3) &&
            !MotionSource.Current(int.MaxValue - 1, int.MinValue + 1, 2), "discard prior lock at clock wrap");
        var stress = ShooterProfile.Prepare(new Layout());
        var random = new Random(391);
        string[] keys = ["W","A","S","D","Mouse1","Mouse2","Space","R","C"];
        var active = new HashSet<long>();
        bool valid391 = true;
        var core = new TouchEngine(stress, c =>
        {
            valid391 &= c.Action switch { 0 => active.Add(c.Id), 1 => active.Remove(c.Id), 2 => active.Contains(c.Id), _ => false };
        });
        core.PreparePlayback();
        for (int i = 1; i <= 200000; i++)
        {
            if (i % 317 == 0)
            {
                core.Release();
                valid391 &= active.Count == 0 && !core.Combat && !core.LocksAim("Mouse1") && !core.LocksAim("Mouse2");
            }
            else if (i % 4 == 0) core.Look(random.Next(-200,201)/1920d, random.Next(-80,81)/1080d, accelerated: true);
            else core.Key(keys[random.Next(keys.Length)], random.Next(2) == 0);
            valid391 &= active.Count == core.Count && active.Count <= 10;
        }
        core.Release();
        check(valid391 && active.Count == 0, "200000 randomized input, repeat, release and focus events");
        var source = new Layout();
        source.PlaceFire(.84, .74);
        source.PlaceTouch("Mouse1", .73, .65);
        var map = ShooterProfile.Create(source);
        var shot = map.SuggestedFire!;
        foreach (double aspect in new[] { 4d / 3, 16d / 9, 18d / 9, 19.5 / 9, 20d / 9, 21d / 9 })
        foreach (int rate in new[] { 60, 90, 120 })
        foreach (bool rightFirst in new[] { false, true })
        foreach (bool rightUp in new[] { false, true })
        {
            var live = new HashSet<long>();
            bool valid = true, aiming = false;
            int shots = 0;
            long stick = 0, trigger = 0, extra = 0;
            LookArea area = default;
            void Track(Contact c)
            {
                valid &= c.Action switch { 0 => live.Add(c.Id), 1 => live.Remove(c.Id), 2 => live.Contains(c.Id), _ => false };
                if (!aiming)
                {
                    if (stick == 0) stick = c.Id;
                    if (c.X == shot.X && c.Y == shot.Y && c.Action == 0) { trigger = c.Id; shots++; }
                    if (c.X == .73 && c.Y == .65) extra = c.Id;
                }
                else if (c.Id != stick && c.Id != trigger && c.Id != extra)
                    valid &= area.Contains(c.X, c.Y);
                if (aiming && c.Id == trigger && c.Action != 1) valid = false;
            }
            var engine = new TouchEngine(map, Track) { Aspect = aspect };
            engine.PreparePlayback();
            area = engine.CameraArea;
            engine.Key("W", true); engine.Key("D", true);
            engine.Key(rightFirst ? "Mouse2" : "Mouse1", true);
            engine.Key(rightFirst ? "Mouse1" : "Mouse2", true);
            aiming = true;
            for (int i = 0; i < 120; i++)
            {
                if (i % 20 == 10) { engine.Key("D", false); engine.Key("A", true); }
                if (i % 20 == 0) { engine.Key("A", false); engine.Key("D", true); }
                engine.Look(Math.Sin(.73 * i) * .6, Math.Cos(.31 * i) * .2);
                engine.Advance(1000d / rate);
                valid &= engine.Combat && live.Count == 4 && live.Contains(stick) && live.Contains(trigger) && live.Contains(extra);
            }
            engine.Key(rightUp ? "Mouse2" : "Mouse1", false);
            valid &= live.Count == (rightUp ? 4 : 3) && live.Contains(trigger);
            engine.Key(rightUp ? "Mouse1" : "Mouse2", false);
            valid &= live.Count == 2 && !live.Contains(trigger);
            engine.Release();
            check(valid && area.Usable && shots == 1 && live.Count == 0 && engine.Count == 0,
                $"combat matrix aspect={aspect:F3}, rate={rate}, rightFirst={rightFirst}, rightUp={rightUp}");
        }
    }
}
