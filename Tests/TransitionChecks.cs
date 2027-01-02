using BDuong;

static class TransitionChecks
{
    sealed class Manual : TimeProvider
    {
        public long Time;
        public int Reads;
        public override long TimestampFrequency => 1000;
        public override long GetTimestamp() { Reads++; return Time; }
    }
    public static void Run(Action<bool, string> check)
    {
        CombatTransitions(check);
        var paired=ShooterProfile.Prepare(new Layout());
        paired.Fps=paired.Fps with { FireMs=40,AdsMs=55,RightScale=.75,ScopedFireScale=.93,
            Vertical=new(.85,.9,.82) };
        var watch=new Manual();
        var engine=new TouchEngine(paired,_=>{}){ Clock=watch };
        engine.PreparePlayback();
        engine.Key("Mouse2",true); engine.Key("Mouse1",true);
        var frame=new LookFrames(120,1000);
        void Flick()
        {
            foreach(int count in new[]{30,-24,16,-22})
                frame.AddTimed(count,0,paired.Aim,watch.Time,800,MouseFeel.Competitive);
            watch.Reads=0;
            frame.Flush(engine);
        }
        watch.Time=12; Flick();
        check(watch.Reads==1,"Four legs share one timestamp for both fire and scope");
        watch.Time=60; Flick(); Flick();
        check(watch.Reads==0,"No transition clock reads once scoped fire has settled");
        engine.Release();
        foreach (int rate in new[]{60,120,240})
        {
            var smooth=ShooterProfile.Prepare(new());
            smooth.Fps=smooth.Fps with { Feel=MouseFeel.Smooth, AdsMs=100, RightScale=.5, Vertical=new(.25,null,null) };
            var timer=new Manual();
            var probe=new TouchEngine(smooth,_=>{}) { Clock=timer };
            probe.Key("Mouse1",true);
            timer.Time=50;
            var mid=probe.AimAxes(rate);
            check(mid.X is >.75 and <.82 && mid.Y is >.625 and <.73 && probe.Count==1,
                "Smooth averages both axes over one tick while ADS remains pressed");
            timer.Time=130;
            var end=probe.AimAxes(rate);
            check(end.X==.5 && end.Y==.25,"Smooth reaches the saved per-axis scale");
            probe.Release();
        }
        CheckFullPad(check);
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
        e.Key("W", true); e.ReleaseForCursor();
        check(!e.Moving && e.Count == 0 && output[^1] is { Action: 1 } lifted && lifted.Id == start.Id, "F1 cancels a half-way turn and lifts the stick");
        e.Key("W", false); e.Key("A", false);
        e.Key("A", true); e.Key("W", true); e.Advance(10);
        check(e.Moving && e.Count == 1, "stick turns again after F1");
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
        foreach (bool vertical in new[] { false, true })
        {
            string first = vertical ? "W" : "D", winner = vertical ? "S" : "A";
            string held = vertical ? "D" : "W";
            var pair = ShooterProfile.Prepare(new Layout());
            pair.Fps = pair.Fps with { WalkKey = "LeftShift" };
            output.Clear();
            var combat = new TouchEngine(pair, output.Add);
            combat.PreparePlayback();
            combat.Key(held, true);
            combat.Key(first, true);
            combat.Key("Mouse2", true);
            combat.Key("Mouse1", true);
            combat.Look(.001, 0);
            combat.Key(winner, true);
            var destination = output[^1];
            int writes = output.Count;
            combat.Key(first, false);
            check(combat.Combat && combat.Count == 4 && output.Count == writes,
                "releasing the overridden direction sends no redundant MOVE");
            combat.Key("LeftShift", true);
            check(output.Count == writes + 1 && output[^1].Id == destination.Id && output[^1] != destination,
                "walk changes the radius of the same diagonal contact");
            combat.Key("LeftShift", false);
            check(output[^1] == destination, "running restores the original destination");
            combat.Key(winner, false);
            combat.Key(held, false);
            check(output[^1].Id == destination.Id && output[^1].Action == 1 && combat.Count == 3,
                "only steering ends when the last direction is released");
            combat.Release();
        }
        output.Clear();
        e.Look(0, .023);
        for (int i = 0; i < 70; i++) e.Look(-.02, 0);
        // A restart may choose a row clear of buttons once. No finger ever moves vertically.
        var sweep = output.TakeLast(100).ToArray();
        check(output.Count(c => c.Action == 1) is >= 3 and <= 4 && sweep.Select(c => c.Y).Distinct().Count() <= 2 &&
            sweep.GroupBy(c => c.Id).All(g => g.Select(c => c.Y).Distinct().Count() == 1),
            "long sweep stays level between horizontal restarts");
        e.Release();
    }
    static void CombatTransitions(Action<bool,string> check)
    {
        foreach (bool right in new[]{true,false})
        {
            var map = new Layout();
            map.PairMouse(right);
            map.Fps = map.Fps.ForShooter() with { AdsMs = 50, FireMs = 40, RightScale = .5,
                FireScale = .6, ScopedFireScale = .8, Vertical = new(.8,.8,.5) };
            map = Layout.Read(map.Export());
            var preset = MousePreset.From(map);
            check(preset.FireMs == 40 && !(preset with {FireMs=101}).Valid(),"Fire timing survives JSON");
            var time = new Manual();
            var log = new List<Contact>();
            var engine = new TouchEngine(map,log.Add) { Clock = time };
            string shot = right ? "Mouse2" : "Mouse1", ads = right ? "Mouse1" : "Mouse2";
            engine.Key("W",true); engine.Key("A",true); engine.Key(ads,true);
            time.Time = 50;
            void Gain(double x,double y)
            {
                engine.Up("Look"); engine.Look(.001,.001);
                check(Math.Abs(log[^1].X-log[^2].X-.001*x)<1e-8 &&
                    Math.Abs(log[^1].Y-log[^2].Y-.001*y)<1e-8,"Continuous scoped gain on both axes");
            }
            engine.Key(shot,true); Gain(.5,.8);
            check(engine.ScopedCombat && engine.Count==4,"Button does not wait on gain");
            time.Time=70; Gain(.45,.6);
            engine.Key(shot,false); Gain(.45,.6);
            check(!engine.HoldingFire(shot) && engine.Count==3,"Lift does not wait on gain");
            time.Time=110; Gain(.5,.8);
            engine.Key(shot,true);
            time.Time=150; Gain(.4,.4);
            var ids = new HashSet<long>();
            foreach(var point in log) { if(point.Action==0)ids.Add(point.Id);else if(point.Action==1)ids.Remove(point.Id); }
            ids.Remove(log[^1].Id);
            log.Clear();
            for(int i=0;i<1000;i++)
            {
                string a=i%2==0?"D":"A", b=i%2==0?"A":"D";
                engine.Key(a,true); engine.Key(b,false);
                engine.Look(i%7<4?.05:-.055,i%3==0?.003:-.0015,120,true);
                if(!engine.ScopedCombat || engine.Count!=4) throw new Exception("Missing contact on diagonal reversal");
            }
            check(ids.Count==3 && !log.Any(p=>p.Action==1 && ids.Contains(p.Id)), "1000 reversals keep pad, fire and ADS IDs");
            engine.Release();
            check(engine.Count==0,"Clean up ramp and all contacts");
            Gain(1,1);
        }
    }

    static void CheckFullPad(Action<bool, string> check)
    {
        foreach (bool indexed in new[] { false, true })
        foreach (bool rightFire in new[] { false, true })
        foreach (bool group in new[] { false, true })
        {
            var map = ShooterProfile.Prepare(new Layout());
            map.PairMouse(rightFire);
            map.Fps = map.Fps with { RightScale = .4, AdsMs = 0 };
            string aim = rightFire ? "Mouse1" : "Mouse2";
            if (group) map.AddTouch(map.Nodes.FindIndex(n => n.Key == aim && !n.Disabled), .77, .4);
            List<Contact> output = [];
            var e = new TouchEngine(map, output.Add);
            if (indexed) e.PreparePlayback();
            e.Key("W", true);
            e.Key("D", true);
            e.Look(.001, 0);
            double hip = output[^1].X - output[^2].X;
            int need = group ? 2 : 1;
            for (int i = 0; i < 9 - need; i++) e.Move("other" + i, .1, .3);
            var warnings = new List<(string, int, int)>();
            e.InsufficientContacts += (k, left, n) => warnings.Add((k, left, n));
            int before = output.Count;
            e.Key(aim, true);
            e.Key(aim, true);
            check(!e.LocksAim(aim) && !e.ModifiedLook && warnings.SequenceEqual([(aim, need - 1, need)]) &&
                output.Count == before, "a rejected ADS must not lock the cursor or emit a partial group");
            e.Look(.001, 0);
            e.Look(.001, 0);
            check(hip > 0 && Math.Abs(output[^1].X - output[^2].X - hip) < 1e-8,
                "a rejected ADS must preserve hip sensitivity");
            e.Up("other0");
            e.Key(aim, false);
            e.Key(aim, true);
            check(e.Count == 10 && e.LocksAim(aim) && e.ModifiedLook, "retry ADS on next press with enough slots");
            e.Look(.001, 0);
            e.Look(.001, 0);
            check(Math.Abs(output[^1].X - output[^2].X - hip * .4) < 1e-8, "ADS gain on an accepted press");
            e.Key(map.FireButton, true);
            check(!e.HoldingFire(map.FireButton) && !e.LocksAim(map.FireButton) && e.LocksAim(aim) &&
                warnings.Count == 2 && warnings[^1] == (map.FireButton, 0, 1), "rejected fire preserves existing ADS");
            e.Key(map.FireButton, false);
            e.Up("other1");
            e.Key(map.FireButton, true);
            check(e.Combat && e.LocksAim(aim) && e.Count == 10, "accepted fire after a rejected press keeps ADS and WASD");
            e.Release();
            check(e.Count == 0 && !e.ModifiedLook && output.GroupBy(c => c.Id).All(g => g.Count(c => c.Action == 1) == 1),
                "blur after capacity retry releases each touch exactly once");
        }
        var paired = ShooterProfile.Prepare(new Layout());
        paired.Layers[0] = "RightShift";
        paired.Nodes.Add(new("Mouse2", .85, .25) { Layer = 1 });
        paired.Fps = paired.Fps with { RightScale = .5, AdsMs = 0 };
        List<Contact> events = [];
        var layered = new TouchEngine(paired, events.Add);
        layered.PreparePlayback();
        layered.Key("Mouse1", true);
        layered.Key("RightShift", true);
        layered.Key("Mouse2", true);
        layered.Key("RightShift", false);
        layered.Key("Mouse1", false);
        layered.Look(.001, 0);
        check(layered.LocksAim("Mouse2") && !layered.HoldingFire("Mouse2") &&
            Math.Abs(events[^1].X - events[^2].X - .0005) < 1e-8, "second ADS owner survives a layer change and first release");
        double lastLook = events[^1].X;
        layered.Key("Mouse2", false);
        layered.Look(.001, 0);
        check(!layered.ModifiedLook && Math.Abs(events[^1].X - lastLook - .001) < 1e-8, "last ADS owner restores gain");
        layered.Release();
    }
}
