using BDuong;

static class TransitionChecks
{
    sealed class Manual : TimeProvider
    {
        public long Time;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() => Time;
    }
    public static void Run(Action<bool, string> check)
    {
        var map = new Layout { Fps = new(RightScale: .4) { AdsMs = 100, SteeringMs = 40, LastDirection = true } };
        var time = new Manual();
        List<Contact> output = [];
        var e = new TouchEngine(map, output.Add) { Clock = time };
        void Gain(double expected)
        {
            output.Clear();
            e.Up("Look"); e.Look(.001, 0);
            check(Math.Abs(output[^1].X - output[^2].X - .001 * expected) < 1e-8, "ADS interpolation");
        }
        e.Key("Mouse2", true); Gain(1);
        time.Time = 50; Gain(.7);
        e.Key("Mouse2", false); Gain(.7);
        time.Time = 100; Gain(.85);
        time.Time = 150; Gain(1);
        e.Key("Mouse2", true); time.Time = 300; Gain(.4);
        e.Release(); Gain(1); e.Release();
        output.Clear();
        e.Key("A", true);
        var start = output[^1];
        e.Key("D", true);
        e.Advance(20);
        check(e.Moving && output[^1].Id == start.Id && Math.Abs(output[^1].X - map.Nodes[0].X) < 1e-7, "steer halfway");
        e.Key("D", false); e.Advance(40);
        check(!e.Moving && Math.Abs(output[^1].X - start.X) < 1e-7, "retarget while moving");
        e.Key("W", true); e.ReleaseForLookToggle();
        check(!e.Moving && e.Count == 1 && output[^1].Y < start.Y, "F1 completes direction");
        e.Key("W", false); e.Key("A", false);
        e.Advance(80);
        check(!e.Moving && e.Count == 0 && output[^1].Action == 1, "immediate brake");
        var preset = MousePreset.From(map);
        (preset with { AdsMs = 200 }).Apply(map);
        var restored = Layout.Read(map.Export());
        restored.PreviousMouse!.Apply(restored);
        check(restored.Fps.AdsMs == 100 && restored.Fps.SteeringMs == 40, "ADS A/B and JSON");
        check(!(map.Fps with { SteeringMs = 81 }).Valid(map) && !(preset with { AdsMs = -1 }).Valid(), "bounded timings");
        e.Key("A", true); e.Key("D", true); e.Advance(24); e.Key("A", false); e.Advance(16);
        check(!e.Moving && output[^1].X > map.Nodes[0].X, "release of losing direction never restarts steering");
        e.Release();
        map.Fps = map.Fps.ForShooter();
        var saved = Layout.Read(map.Export()).Fps;
        check(saved.FireLock && saved.LastDirection && saved.SteeringMs == 0 && saved.Worker &&
            saved.Feel == MouseFeel.Competitive && saved.RightScale == .4 && saved.ResolveHz(60) == 120, "shooter profile round trip");
        output.Clear();
        e.Look(0, .023);
        double y = output[^1].Y;
        for (int i = 0; i < 70; i++) e.Look(-.02, 0);
        check(output.Count(c => c.Action == 1) is >= 3 and <= 4 && output.TakeLast(100).All(c => c.Y == y),
            "long sweep keeps vertical position on every horizontal restart");
        e.Release();
    }
}
