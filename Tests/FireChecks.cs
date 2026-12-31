using BDuong;

static class FireChecks
{
    public static void Replay(Layout source, Action<bool, string> check)
    {
        string before = source.Export();
        var quick = ShooterProfile.Create(source);
        check(quick.Nodes.Exists(n => n is { Fire: true, Key: "Mouse2", Disabled: false }) &&
              quick.Fps is { FireLock: true, Worker: true, LastDirection: true } && source.Export() == before,
            "one-click shooter profile uses the imported shooting point without touching the source");
        var priorRmb = source.Nodes.Find(n => n is { Key: "Mouse2", Disabled: false, Layer: 0 });
        if (priorRmb != null && (priorRmb.X != source.SuggestedFire!.X || priorRmb.Y != source.SuggestedFire.Y))
            check(quick.Nodes.Contains(priorRmb with { Disabled = true }), "preserve the displaced CFG point for reassignment");
        var map = Layout.Read(before);
        var suggested = map.SuggestedFire!;
        int fire = map.PlaceFire(suggested.X, suggested.Y);
        check(map.Nodes[fire] is { Fire: true, Key: "Mouse2", Layer: 0 } && source.Export() == before, "use a separate fire layout");
        map.Fps = map.Fps with { RightScale = .25, AdsMs = 0, SteeringMs = 20 };
        map = Layout.Read(map.Export());
        var b = map.Nodes[fire];
        var records = new List<Contact>();
        var engine = new TouchEngine(map, records.Add);
        var area = engine.CameraArea;
        engine.PreparePlayback();
        check(area.Usable && engine.CameraArea == area && !area.Contains(b.X, b.Y), "fire point outside stable camera area");
        engine.Key(map.Pad[0], true);
        long stick = records[0].Id;
        engine.Key(map.Pad[3], true);
        engine.Key("Mouse2", true);
        long shot = records[^1].Id;
        engine.Key("Mouse2", true);
        engine.Look(.001, .001);
        check(Math.Abs(records[^1].X - records[^2].X - .001 * map.SensitivityX * map.Aim.ReferenceDpi / map.Aim.MouseDpi) < 1e-8, "no ADS slowdown on right fire");
        for (int i = 0; i < 60; i++)
        {
            engine.Look(i % 2 == 0 ? -.58 : .61, .34, accelerated: true);
            engine.Advance(1000d / 120);
            if (i == 15) engine.Key(map.Pad[3], false);
            if (i == 28) engine.Key(map.Pad[1], true);
        }
        check(engine.Count == 3 && records.Where(c => c.Id == shot).Single() == new Contact(shot, 0, b.X, b.Y),
            "shot stays pinned through turns, reversals and steering");
        check(records.Where(c => c.Id != stick && c.Id != shot).All(c => area.Contains(c.X, c.Y)), "camera never crosses the joystick or fire point");
        long camera = records.Last(c => c.Id != stick && c.Id != shot).Id;
        engine.Key("Mouse2", false);
        check(engine.Count == 2 && records[^1] == new Contact(shot, 1, b.X, b.Y) &&
            records.Last(c => c.Id == camera).Action == 2, "F1 camera and stick survive button up");
        engine.Key("Mouse2", true);
        engine.ReleaseForCursor();
        check(engine.Count == 0 && records.Last(c => c.Id == stick).Action == 1 && !engine.Steering,
            "F1 lifts the shot, the camera and the stick for the cursor");
        engine.Release();
        check(records.GroupBy(p => p.Id).All(g => g.First().Action == 0 && g.Last().Action == 1 &&
            g.Count(p => p.Action == 0) == 1 && g.Count(p => p.Action == 1) == 1), "one down/up pair for every contact");
    }

    public static void Run(Action<bool, string> check)
    {
        var prefs = new Preferences { Options = new() { Size = 1920, Fps = 60, Mbps = 15, Uhid = true, VideoBuffer = 8, Codec = "h265", SmartFps = true } };
        var original = prefs.Active;
        var originalName = prefs.Selected;
        prefs.AppMaps["test.app"] = originalName;
        original.Nodes.RemoveAll(b => b.Key == "Mouse2");
        original.Nodes.Add(new("WheelDown", .89, .71) { Fire = true });
        string before = original.Export();
        string created = ShooterProfile.Apply(prefs);
        check(prefs.Active.Nodes.Exists(b => b is { Fire: true, X: .89, Y: .71, Key: "Mouse2" }) &&
            prefs.Active.Has("WheelDown") && prefs.Selected != originalName &&
            prefs.AppMaps["test.app"] == originalName && original.Export() == before,
            "recover RMB from a wheel rebind on an isolated copy");
        check(prefs.Options is { Size: 0, Fps: 0, Mbps: 0, VideoBuffer: 0, SmartFps: true, UseOverlay: true, Codec: "h265" } &&
            ShooterProfile.Apply(prefs) == created && prefs.Maps.Count == 2, "shooter preset is idempotent and preserves codec");
        prefs.Selected = originalName;
        original.Nodes.Add(new("Mouse2", .8, .12));
        var settings = prefs.Options;
        try { ShooterProfile.Apply(prefs); throw new Exception("RMB collision accepted"); }
        catch (InvalidDataException) { }
        check(prefs.Selected == originalName && prefs.Maps.Count == 2 && settings == prefs.Options, "reject an unrelated RMB action atomically");
        foreach (int sweep in new[] { -1, 1 })
        foreach (bool rightFire in new[] { true,false })
        foreach (string scenario in new[] { "ok", "lost", "early", "fire", "switch" })
        {
            var training = ShooterProfile.Prepare(new());
            training.PairMouse(rightFire);
            var engine = new TouchEngine(training,_=>{});
            engine.PreparePlayback();
            var drill = new TouchEngine.CombatDrill(engine,true);
            string trigger = training.FireButton, sight = rightFire ? "Mouse1" : "Mouse2";
            void Press(string key,bool down=true) { engine.Key(key,down); drill.Observe(); }
            void Pan(double dx) { engine.Look(dx,.001); drill.Observe(true); }
            Press("W"); Press("D"); Press(trigger); Pan(sweep*.002);
            check(drill.Step==DrillStep.Scope && drill.PromptIndex==2,"Unscoped shot cannot advance");
            Press(sight);
            check(drill.Step==DrillStep.Sweep && drill.PromptIndex==3,"Wait for a fresh scoped movement");
            Pan(sweep*.003);
            check(engine.ScopedCombat && drill.Step==DrillStep.Reverse && drill.PromptIndex==4,"Hold scope through sweep");
            Press("D",false); Press("A");
            if(scenario=="lost") { engine.Release(); drill.Observe(); }
            if(scenario=="early") { Press(sight,false); Press(sight); }
            if(scenario=="fire") Press(trigger,false);
            Pan(-sweep*.004);
            if(scenario is "ok" or "switch")
            {
                check(drill.Step==DrillStep.LiftScope && drill.PromptIndex==5,"Reversal needs scope");
                Press(sight,false);
                check(drill.Step==DrillStep.LiftFire && engine.Combat && drill.PromptIndex==6,"Keep moving and firing");
                if(scenario=="switch") Press(sight);
                Press(trigger,false); engine.Up("Look"); Press("A",false); Press("W",false);
            }
            check(scenario=="ok" ? drill.Step==DrillStep.Complete && engine.Count==0 :
                drill.Step==DrillStep.Interrupted && drill.PromptIndex is 4 or 6,"Scoped drill " + scenario);
            engine.Release();
        }
        foreach (int sweep in new[] { -1, 1 })
        foreach (bool interrupted in new[] { false, true })
        {
            var trainingMap = ShooterProfile.Create(new());
            var contacts = new List<Contact>();
            var engine = new TouchEngine(trainingMap, contacts.Add);
            engine.PreparePlayback();
            var exercise = new TouchEngine.CombatDrill(engine);
            void Edge(string key, bool down = true) { engine.Key(key, down); exercise.Observe(); }
            Edge("W"); Edge("D"); Edge("Mouse2");
            check(exercise.Step == DrillStep.Sweep, "drill waits for actual camera motion");
            engine.Look(sweep * .8, .02);
            exercise.Observe(true, true);
            check(exercise.FirstResetMs != null && exercise.ResetCount > 0 && exercise.BacklogSamples == 1, "edge restart and queue evidence");
            check(exercise.Step == DrillStep.Reverse && engine.Count == 3, "independent movement, shot and aim in drill");
            if (interrupted)
            {
                Edge("Mouse2", false); Edge("Mouse2");
                check(exercise.Reason.Contains("Nhả bắn sớm") && exercise.FailedAt == DrillStep.Reverse && exercise.Step == DrillStep.Interrupted, "early release cannot pass by pressing again");
            }
            else
            {
                Edge("A"); Edge("D", false);
                check(exercise.Step == DrillStep.Reverse, "a change of direction also needs motion");
                engine.Look(-sweep * .8, .01); exercise.Observe(true);
                Edge("A", false);
                Edge("Mouse2", false);
                check(exercise.Step == DrillStep.LiftPad, "lift fire while steering");
                engine.Up("Look"); Edge("W", false); Edge("A", false);
                int count = contacts.Count;
                exercise.Observe(true);
                check(exercise.Step == DrillStep.Complete && engine.Count == 0 && contacts.Count == count, "drill requires clean final lift and emits no input");
            }
            engine.Release();
        }
        foreach (bool indexed in new[] { false, true })
        foreach (bool rightFirst in new[] { false, true })
        foreach (bool rightUp in new[] { false, true })
        {
            var shared = new Layout();
            var n = shared.PlaceFire(.84, .74);
            shared.PlaceTouch("Mouse1", .73, .65);
            var events = new List<Contact>();
            var engine = new TouchEngine(shared, events.Add);
            if (indexed) engine.PreparePlayback();
            engine.Key("W", true); engine.Key("D", true); engine.Look(.01, -.02);
            engine.Key(rightFirst ? "Mouse2" : "Mouse1", true);
            engine.Key(rightFirst ? "Mouse1" : "Mouse2", true);
            var shot = events.Single(c => c.Action == 0 && c.X == .84 && c.Y == .74);
            check(engine.Count == 4 && shared.SharesFire(shared.Nodes[n]), "three independent fingers plus one secondary tap");
            var view = new FingerView[10];
            check(engine.CopyFingers(view) == 4 && view.Take(4).Select(p => p.Role).Distinct().Count() == 4 &&
                view.Single(p => p.Role == FingerRole.Fire).Id == shot.Id && engine.CopyFingers(view.AsSpan(0, 2)) == 2,
                "HUD snapshot has one marker per finger including the shared trigger");
            engine.Key(rightUp ? "Mouse2" : "Mouse1", false);
            engine.Look(-.04, .05);
            check(events.Count(c => c.Id == shot.Id) == 1 && engine.Count == (rightUp ? 4 : 3), "first release never lifts shared shot");
            engine.Key(rightUp ? "Mouse1" : "Mouse2", false);
            check(events.Count(c => c.Id == shot.Id && c.Action == 1) == 1 && engine.Count == 2, "last owner lifts exactly once");
            engine.Release();
            check(engine.CopyFingers(view) == 0, "HUD clears when play loses focus");
            for (int i = 0; i < 8; i++) engine.Move("test" + i, .2, .2);
            engine.Key("Mouse2", true); engine.Key("Mouse1", true);
            check(engine.Count == 10 && events[^1].X == .73, "group preflight counts only new contacts");
            engine.Release(); engine.Key("Mouse1", false); engine.Key("Mouse2", false);
            check(engine.Count == 0 && events.GroupBy(p => p.Id).All(g => g.Last().Action == 1 && g.Count(c => c.Action == 1) == 1), "focus loss cancels all owners");
        }
        foreach (double direction in new[] { -1d, 1d })
        {
            (Contact End, int Writes) Sweep(bool compact)
            {
                var events = new List<Contact>();
                var engine = new TouchEngine(ShooterProfile.Create(new()), events.Add);
                engine.Key("W", true); engine.Key("D", true); engine.Key("Mouse2", true);
                engine.Look(.001, .001);
                long camera = events[^1].Id;
                events.Clear();
                engine.Look(direction * .016, .003, accelerated: true, compact: compact);
                check(events.All(c => c.Id == camera && c.Action == 2), "batch touches only the existing camera");
                return (events[^1], events.Count);
            }
            var normal = Sweep(false);
            var grouped = Sweep(true);
            check(Math.Abs(normal.End.X - grouped.End.X) < 1e-9 &&
                Math.Abs(normal.End.Y - grouped.End.Y) < 1e-9 && grouped.Writes < normal.Writes,
                "queue pressure reduces camera writes with identical displacement in combat");
        }
        foreach (bool right in new[] { false, true })
        foreach (bool first in new[] { false, true })
        foreach (bool lift in new[] { false, true })
        {
            var pair = new Layout();
            pair.PairMouse(right);
            var e = new TouchEngine(Layout.Read(pair.Export()), _ => { });
            var area390 = e.CameraArea;
            var scope390 = pair.Nodes.Single(n => n.Key == (right ? "Mouse1" : "Mouse2"));
            check(area390.Usable && !area390.Contains(scope390.X, scope390.Y), "camera avoids paired scope");
            e.PreparePlayback();
            check(area390 == e.CameraArea, "playback and preview share scope exclusion");
            e.Key("W", true); e.Key("D", true);
            e.Aspect = .6;
            check(e.CameraArea == new TouchEngine(pair, _ => { }) { Aspect = .6 }.CameraArea, "rotation refreshes camera bounds");
            e.Aspect = 16d / 9;
            check(e.CameraArea == area390, "landscape restored");
            e.Key(first ? "Mouse1" : "Mouse2", true);
            e.Key(first ? "Mouse2" : "Mouse1", true);
            e.Look(.25, .03);
            check(e.Count == 4 && e.Combat && e.HoldingFire(right ? "Mouse2" : "Mouse1"), "dual mouse combat");
            e.Key("A", true); e.Key("D", false);
            e.Key(lift ? "Mouse1" : "Mouse2", false);
            e.Look(-.33, -.02);
            check(e.Count == 3 && e.LocksAim(lift ? "Mouse2" : "Mouse1"), "other button keeps camera");
            e.Release();
            check(e.Count == 0, "paired mouse focus release");
        }
        foreach (bool right in new[] { false, true })
        {
            var paired = new Layout();
            paired.PairMouse(right);
            paired.Fps = paired.Fps with { FireScale = .8, RightScale = .5, ScopedFireScale = .6, AdsMs = 0 };
            var saved = MousePreset.From(paired);
            paired.Fps = paired.Fps with { FireScale = 1, ScopedFireScale = 1 };
            saved.Apply(paired);
            check(MousePreset.From(paired) == saved && !(saved with { FireScale = 0 }).Valid(), "fire scales survive preset switch");
            var log = new List<Contact>();
            var camera = new TouchEngine(paired, log.Add);
            void VerifyGain(double expected)
            {
                camera.Look(.001, 0, accelerated: true);
                check(Math.Abs(log[^1].X - log.Take(log.Count - 1).Last(c => c.Id == log[^1].Id).X - .001 * expected * paired.SensitivityX *
                    paired.Aim.ReferenceDpi / paired.Aim.MouseDpi) < 1e-8, "independent scoped fire sensitivity");
            }
            string fireKey = right ? "Mouse2" : "Mouse1", aimKey = right ? "Mouse1" : "Mouse2";
            camera.Key(fireKey, true); VerifyGain(.8);
            camera.Key(aimKey, true); VerifyGain(.3);
            camera.Key(fireKey, false); VerifyGain(.5);
            camera.Key(aimKey, false); VerifyGain(1);
            camera.Release();
        }
        foreach (bool right400 in new[] { false, true })
        foreach (int mask400 in new[] {0,1,2,3})
        {
            var m400 = ShooterProfile.Prepare(new Layout());
            m400.PairMouse(right400);
            m400.Fps = m400.Fps with { RightScale = .5, FireScale = .8, ScopedFireScale = .6,
                Vertical = new(.7, .9, .4), AdsMs = 0 };
            var saved400 = MousePreset.From(m400);
            var map400 = Layout.Read(m400.Export());
            check(MousePreset.From(map400) == saved400 && !(saved400 with { Vertical = new(null,0,null) }).Valid(), "Y profile round trip");
            var points400 = new List<Contact>();
            var e400 = new TouchEngine(map400, points400.Add);
            e400.PreparePlayback();
            if ((mask400 & 1) != 0) e400.Key(right400 ? "Mouse2" : "Mouse1", true);
            if ((mask400 & 2) != 0) e400.Key(right400 ? "Mouse1" : "Mouse2", true);
            e400.Look(.001, .001, accelerated:true);
            var (gx,gy) = mask400 switch { 0 => (1d,1d), 1 => (.8,.9), 2 => (.5,.7), _ => (.3,.28) };
            double unit400 = .001 * map400.Aim.ReferenceDpi / map400.Aim.MouseDpi;
            check(Math.Abs(points400[^1].X - points400[^2].X - gx*unit400)<1e-9 &&
                Math.Abs(points400[^1].Y - points400[^2].Y - gy*unit400)<1e-9, "XY gain per combat state");
            e400.Release();
        }
        var timing = new SessionLatency();
        timing.Edge(SessionLatency.Lift("Mouse1"), 2, InputContext.None);
        timing.Edge(SessionLatency.Lift("Mouse2"), 3, InputContext.Fire);
        var samples = timing.Snapshot().Samples;
        check(samples[(int)InputPath.LeftUp]?.Count == 1 && samples[(int)InputPath.RightUp]?.Count == 1 &&
            samples[(int)InputPath.Release]?.Count == 2, "separate mouse releases preserve global counters");
        var lab = ShooterProfile.Prepare(new Layout());
        lab.Fps = lab.Fps with { MatchAspect = true, Feel = MouseFeel.Raw, AdsMs = 0 };
        lab.SensitivityX = lab.SensitivityY = 1;
        string savedLab = lab.Export();
        foreach (int dpi in new[] {400,800,1600,3200})
        foreach (double ratio in new[] {16d/9,19.5/9,20d/9,21d/9})
        foreach (int rate in new[] {120,240})
        {
            var beforeDpi = lab.Aim;
            lab.Aim = beforeDpi with { MouseDpi=dpi };
            var run = AimTrial.Run(lab,ratio,AimPattern.Circle,4000,60,rate);
            var stop = run.Output[^1];
            check(run.Rate==rate && run.Fingers==4 && Math.Abs(stop.X)+Math.Abs(stop.Y)<.001,
                "120/240 raw path across DPI and aspect ratios");
            lab.Aim=beforeDpi;
        }
        foreach (int hz in new[] { 125, 250, 500, 1000, 2000, 4000, 8000 })
        foreach (var pattern in Enum.GetValues<AimPattern>())
        {
            var trial = AimTrial.Run(lab, 20d / 9, pattern, hz, 120);
            var end = trial.Output[^1];
            check(trial.Fingers == 4 && trial.Clipped == 0 && double.IsFinite(end.X + end.Y), "lab holds four fingers");
            check(pattern switch
            {
                AimPattern.Horizontal => Math.Abs(end.Y) < .001 && end.X > 0,
                AimPattern.Vertical => Math.Abs(end.X) < .001 && end.Y > 0,
                AimPattern.Diagonal => Math.Abs(end.X + end.Y) < .001 && end.X > 0,
                _ => Math.Abs(end.X) + Math.Abs(end.Y) < .001
            }, "trial axis or return to origin");
        }
        foreach (int dpi in new[] {400,800,1600,3200})
        foreach (int rate in new[] {120,240})
        foreach (int hz in new[] {125,250,500,1000,2000,4000,8000})
        foreach (var feel in new[] { MouseFeel.Raw, MouseFeel.Smooth, MouseFeel.Competitive })
        {
            var aim = lab.Aim;
            var fps = lab.Fps;
            lab.Aim = new Aim(.62,.32,.69,.42,true,.65,.37) { MouseDpi=dpi };
            lab.Fps = fps with { Feel=feel };
            var turns = AimTrial.Run(lab, 20d/9, AimPattern.Zigzag, hz, 120, rate);
            var (x,y) = turns.PixelTravel;
            check(Math.Abs(x)<=1 && Math.Abs(y)<=1 && turns.Fingers==4 && turns.Clipped==0 && turns.Resets>0,
                $"Zigzag returns on sample grid after lifts at {rate}/{hz} Hz and {dpi} DPI ({feel}, {x}, {y}, {turns.Resets})");
            lab.Aim = aim;
            lab.Fps = fps;
        }
        check(savedLab == lab.Export(), "preview leaves original bindings intact");
        Replay(new Layout(), check);
        var empty = new Layout { Nodes = [] };
        int index = empty.PlaceFire(.8, .8);
        check(empty.Has("Look") && empty.PlaceFire(.83, .81) == index && empty.Nodes.Count == 2, "reuse existing Fire and Look");
        var map = Layout.Read(empty.Export());
        map.PlaceTouch("Mouse2", .7, .8);
        map.SetLayerKey(1, "F8");
        map.PlaceTouch("Mouse2", .62, .3, 1);
        foreach (bool indexed in new[] { true, false })
        {
            var log = new List<Contact>();
            var e = new TouchEngine(map, log.Add);
            if (indexed) e.PreparePlayback();
            e.Key("Mouse2", true); e.BeginFireDrag("Mouse2", .11, .78);
            e.Key("F8", true); e.Pointer(.12, .75);
            check(e.Count == 3 && e.NeedsPointer && log[^1].X > .62, "unlocked drag uses camera delta and latched group");
            e.Key("Mouse2", false);
            check(e.Count == 0 && !e.NeedsPointer, "unlocked release lifts only temporary look and group");
            e.Key("Mouse2", true); e.BeginFireDrag("Mouse2", .15, .74); e.Pointer(.16, .78);
            check(e.Count == 1 && !e.NeedsPointer, "ordinary layered tap does not start a swipe");
            e.Release();
            e.Key("Mouse2", true); e.BeginFireDrag("Mouse2", .12, .78); e.Pointer(.11, .79); e.Release();
            e.Pointer(.16, .52); e.Key("Mouse2", false);
            check(e.Count == 0 && !e.NeedsPointer, "focus loss cancels fire and swipe");
        }
        var custom = new Layout { Nodes = [new("Mouse2", .8, .2, "Moba")] };
        string old = custom.Export();
        try { custom.PlaceFire(.84, .74); throw new Exception("replaced custom right-click"); }
        catch (InvalidDataException) { check(custom.Export() == old, "never overwrite an unrelated gesture"); }
        var hold = empty.Nodes[index];
        foreach (var bad in new[] { hold with { Pulse = true }, hold with { When = TapMode.Release }, hold with { ContactMs = 60 }, hold with { Kind = "Repeat" } })
        {
            empty.Nodes[index] = bad;
            try { Layout.Read(empty.Export()); throw new Exception("non-hold fire accepted"); }
            catch (InvalidDataException) { check(true, "reject invalid fire"); }
        }
    }
}
