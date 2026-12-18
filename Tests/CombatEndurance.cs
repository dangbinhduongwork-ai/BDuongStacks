using BDuong;

static class CombatEndurance
{
    // Synthetic timestamps only. This checks invariants, never hardware speed.
    public static void Run(Action<bool, string> check)
    {
        foreach (int hz in new[] { 125, 500, 1000, 4000, 8000 })
        foreach (int fps in new[] { 60, 90, 120, 240 })
        foreach (bool rightFire in new[] { false, true })
        {
            var map = ShooterProfile.Prepare(new Layout());
            map.PairMouse(rightFire);
            map.Fps = map.Fps with { Feel = hz switch { 125 => MouseFeel.Raw, 500 or 4000 => MouseFeel.Competitive, _ => MouseFeel.Adaptive } };
            var before = MouseSetup.From(map);
            var bound = map.Nodes.FindIndex(n => !n.Fire && n.Key == (rightFire ? "Mouse1" : "Mouse2"));
            map.Nodes[bound] = map.Nodes[bound] with { X = .92 };
            check(MouseSetup.From(map) != before, "mouse-role changes reset rate learning");
            var contacts = new HashSet<long>();
            int downs = 0, ups = 0;
            var engine = new TouchEngine(map, c =>
            {
                if (c.Action == 0) downs++;
                if (c.Action == 1) ups++;
                if (c.X is not (>= 0 and <= 1) || c.Y is not (>= 0 and <= 1) ||
                    !(c.Action switch { 0 => contacts.Add(c.Id), 1 => contacts.Remove(c.Id), 2 => contacts.Contains(c.Id), _ => false }))
                    throw new InvalidOperationException("Unbalanced touch stream");
            });
            engine.PreparePlayback();
            engine.Key("W", true); engine.Key("D", true);
            string first = fps is 60 or 120 ? "Mouse2" : "Mouse1";
            string second = first == "Mouse2" ? "Mouse1" : "Mouse2";
            engine.Key(first, true); engine.Key(second, true);
            engine.Key("Space", true); engine.Key("C", true);
            var frames = new LookFrames(fps, hz);
            var roles = new FingerView[10];
            int packet = 0;
            bool right = true;
            long? stick = null, fire = null, ads = null;
            for (int tick = 1; tick <= fps * 60; tick++)
            {
                if (tick % (fps / 2) == 0)
                {
                    engine.Key(right ? "A" : "D", true);
                    engine.Key(right ? "D" : "A", false);
                    right = !right;
                }
                while (packet < (long)tick * hz / fps)
                {
                    packet++;
                    frames.AddTimed((packet / 17 % 2 == 0 ? 1 : -1) * 3, packet / 8 % 2 == 0 ? 1 : -1,
                        map.Aim, packet, 800, map.Fps.Feel);
                }
                frames.Flush(engine, map.Fps.Filter(), tick % 12 < 4);
                if (tick % fps != 0) continue;
                int count = engine.CopyFingers(roles);
                if (count != 6 || !engine.ScopedCombat || contacts.Count != count)
                    throw new Exception($"Missing combat finger at {hz}/{fps} after {tick} ticks");
                foreach (var p in roles.AsSpan(0, count))
                {
                    long expected = p.Role switch
                    {
                        FingerRole.Stick => stick ??= p.Id, FingerRole.Fire => fire ??= p.Id,
                        FingerRole.Scope => ads ??= p.Id, FingerRole.Aim or FingerRole.Other => p.Id, _ => -1
                    };
                    if (expected != p.Id) throw new Exception("Steer, ADS or shot changed finger during sweep");
                }
            }
            frames.Clear();
            engine.Key(first, false);
            engine.Look(-.01, .01, accelerated: true, compact: true);
            check(engine.Count == 5 && engine.Steering && engine.Looking && engine.LocksAim(second) && !engine.ScopedCombat,
                "six touches and independent release " + first + "/" + hz + "/" + fps);
            engine.Release();
            frames.Flush(engine);
            check(downs == ups && contacts.Count == 0 && engine.Count == 0 && packet == hz * 60,
                "60 synthetic seconds, 120 reversals and clean blur " + hz + "/" + fps);
        }
    }
}
