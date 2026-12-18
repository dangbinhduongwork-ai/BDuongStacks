using BDuong;

static class TrackingChecks
{
    public static void Run(Action<bool, string> check)
    {
        // A shallow V has a positive dot product even though the minor axis reversed.
        foreach (int dpi in new[] { 800, 1600, 3200 })
        foreach (int rate in new[] { 60, 120, 240 })
        foreach (bool vertical in new[] { false, true })
        foreach (int sign in new[] { -1, 1 })
        foreach (bool split in new[] { false, true })
        foreach (bool stopMajor in new[] { false, true })
        foreach (var feel in new[] { MouseFeel.Competitive, MouseFeel.Adaptive })
        {
            var map = ShooterProfile.Prepare(new Layout());
            map.PairMouse(true);
            map.Aim = map.Aim with { MouseDpi = dpi };
            var samples = new List<Contact>();
            var engine = new TouchEngine(map, samples.Add);
            engine.PreparePlayback();
            engine.Key("W", true);
            engine.Key("D", true);
            engine.Key("Mouse2", true);
            engine.Key("Mouse1", true);
            var held = samples.Select(c => c.Id).ToHashSet();
            var frame = new LookFrames(rate, 8000);
            int ticks = 0;
            void Move(int a, int b)
            {
                int major = a * (dpi / 800), minor = b * sign * (dpi / 800);
                frame.AddTimed(vertical ? minor : major, vertical ? major : minor, map.Aim, ++ticks, dpi, feel);
            }
            // Keep the adaptive sample above its acceleration ramp for exact XY checks.
            int first = feel == MouseFeel.Adaptive ? 24 : 16;
            Move(first, 8);
            if (stopMajor) Move(8, 0);
            int advance = stopMajor ? 0 : 16;
            if (split) for (int i = 0; i < 8; i++) Move(advance / 8, -1);
            else Move(advance, -8);
            frame.Flush(engine);
            var look = samples.Where(c => !held.Contains(c.Id)).ToArray();
            double Major(Contact c) => vertical ? c.Y * 1080 : c.X * 1920;
            double Minor(Contact c) => (vertical ? c.X * 1920 : c.Y * 1080) * sign;
            int apex = first + (stopMajor ? 8 : 0);
            string which = $"dpi={dpi} rate={rate} vertical={vertical} sign={sign} split={split} stopMajor={stopMajor} feel={feel}";
            check(engine.Count == 4 && held.Count == 3 && engine.Combat && look.Length > 1 &&
                look.Any(c => Math.Abs(Minor(c) - Minor(look[0]) - 8) < 1e-6 &&
                    Math.Abs(Major(c) - Major(look[0]) - apex) < 1e-6) &&
                Math.Abs(Minor(look[^1]) - Minor(look[0])) < 1e-6 &&
                Math.Abs(Major(look[^1]) - Major(look[0]) - (apex + advance)) < 1e-6, "preserve minor reversal " + which);
            engine.Key("A", true);
            engine.Key("D", false);
            Move(16, 6);
            Move(8, -1);
            frame.Clear();
            engine.Release();
            samples.Clear();
            frame.Flush(engine);
            check(samples.Count == 0 && engine.Count == 0, "discard partial turn on blur " + which);
            Move(6, 4);
            Move(2, -1);
            frame.Flush(engine);
            check(samples.Count == 2, "filter one count of jitter " + which);
            engine.Release();
        }
    }
}
