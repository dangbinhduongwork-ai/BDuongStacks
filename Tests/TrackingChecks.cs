using BDuong;

static class TrackingChecks
{
    static void CheckCorners(Action<bool, string> check)
    {
        foreach (int hz in new[] { 125, 250, 500, 1000, 2000, 4000, 8000 })
        foreach (int rate in new[] { 120, 240 })
        foreach (int sign in new[] { -1, 1 })
        foreach (var feel in new[] { MouseFeel.Competitive, MouseFeel.Raw, MouseFeel.Smooth })
        {
            var map = ShooterProfile.Prepare(new Layout());
            map.Fps = map.Fps with { Feel=feel, AdsMs=0, FireMs=0 };
            var points = new List<Contact>();
            var engine = new TouchEngine(map, points.Add);
            engine.PreparePlayback();
            foreach (var key in new[] { "W","D","Mouse2","Mouse1" }) engine.Key(key,true);
            var frames = new LookFrames(rate, hz);
            points.Clear();
            frames.AddTimed(8*sign,0,map.Aim,0,map.Aim.ReferenceDpi,feel);
            frames.AddTimed(0,-sign,map.Aim,1,map.Aim.ReferenceDpi,feel);
            frames.AddTimed(0,-sign,map.Aim,2,map.Aim.ReferenceDpi,feel);
            frames.Flush(engine, map.Fps.Filter(), compact:true);
            check(engine.Count==4 && engine.ScopedCombat && points.Count>=3 &&
                points[0].Y==points[1].Y && points[0].X!=points[1].X &&
                points[^1].X==points[1].X && points[^1].Y!=points[1].Y &&
                !frames.HasTail, $"Split elbow {feel} {hz}/{rate} sign {sign}");
            points.Clear();
            frames.AddTimed(6,0,map.Aim,3,map.Aim.ReferenceDpi,feel);
            frames.AddTimed(0,1,map.Aim,4,map.Aim.ReferenceDpi,feel);
            frames.AddTimed(0,-1,map.Aim,5,map.Aim.ReferenceDpi,feel);
            frames.Flush(engine);
            check(points.Count==1 && points[0].Action==2, "Single-count noise must not create an extra turn");
            foreach (int drift in new[] { 1, 3 })
            {
                points.Clear();
                frames.AddTimed(sign*8,0,map.Aim,6,map.Aim.ReferenceDpi,feel);
                frames.AddTimed(sign*drift,sign*3,map.Aim,7,map.Aim.ReferenceDpi,feel);
                frames.Flush(engine,compact:true);
                check(engine.ScopedCombat && engine.Count==4 && points.Count==(drift==1 ? 2 : 1) &&
                    (drift!=1 || points[0].Y!=points[1].Y && points[0].X!=points[1].X),
                    $"Preserve sharp oblique turn without subdividing diagonal {feel} {hz}/{rate} drift {drift}");
            }
            points.Clear();
            frames.AddTimed(16,0,map.Aim,8,2*map.Aim.ReferenceDpi,feel);
            frames.AddTimed(1,2,map.Aim,9,2*map.Aim.ReferenceDpi,feel);
            frames.AddTimed(0,2,map.Aim,10,2*map.Aim.ReferenceDpi,feel);
            frames.Flush(engine,compact:true);
            check(points.Count==2 && points[0].Y!=points[1].Y,"Scaled DPI split turn");
            engine.Release();
            check(points.Count(p=>p.Action==1)==4 && engine.Count==0, "Release all four contacts after elbow");
        }
    }
    public static void Run(Action<bool, string> check)
    {
        var timing = new RenderIntervals();
        CheckCorners(check);
        var precise = ShooterProfile.Prepare(new Layout());
        precise.Fps = precise.Fps with { Feel=MouseFeel.Adaptive, AdsMs=0, FireMs=0 };
        var moves = new List<Contact>();
        var scope = new TouchEngine(precise,moves.Add);
        scope.PreparePlayback();
        foreach (var key in new[] { "W","D","Mouse2","Mouse1" }) scope.Key(key,true);
        var small = new LookFrames(120,120);
        moves.Clear();
        small.AddTimed(1,1,precise.Aim,1,800,MouseFeel.Adaptive);
        small.Flush(scope,.32);
        small.AddTimed(-1,-1,precise.Aim,2,800,MouseFeel.Adaptive);
        small.Flush(scope,.32);
        check(scope.ScopedCombat && moves.Count==3 && Math.Abs(moves[0].X-moves[^1].X)<1e-8 &&
            Math.Abs(moves[0].Y-moves[^1].Y)<1e-8 && !small.HasTail, "Return one count on both axes under ADS");
        var rapidFrames = new LookFrames(120,8000);
        var points = new FingerView[10];
        var start = new FingerView[10];
        scope.CopyFingers(start);
        for(int tick=0;tick<12500;tick++)
        {
            moves.Clear();
            for(int i=0;i<8;i++) rapidFrames.AddTimed(i%2==0?6:-6,0,precise.Aim,tick*8+i,800,MouseFeel.Raw);
            rapidFrames.Flush(scope,compact:tick%2==0);
            if(moves.Count!=8 || scope.CopyFingers(points)!=4 || !scope.ScopedCombat)
                throw new Exception("Lost rapid correction or contact");
            for(int i=0;i<4;i++)
                if(points[i].Id!=start[i].Id || points[i].Role!=start[i].Role ||
                    Math.Abs(points[i].X-start[i].X)>1e-8 || points[i].Y!=start[i].Y)
                    throw new Exception("Contact drift under rapid corrections");
        }
        scope.Release();
        check(scope.Count==0,"100000 alternating corrections with four held contacts and clean release");
        for(int i=0;i<500;i++) timing.Add(8333,700);
        for(int i=0;i<12;i++) timing.Add(20000,3000);
        check(timing.Read(120) is { Count:512, P95:8333, P99:20000, Submit95:700, LongestRun:12 } &&
            timing.Read(60) is { LongestRun:0 }, "Render clock percentiles and cap");
        for(int i=0;i<512;i++) timing.Add(8333,600);
        check(timing.Read(120) is { P99:8333, LongestRun:0 }, "Expired frame intervals roll out");
        timing.Add(600000,20);
        check(timing.Read(120)==null,"Idle gap resets presentation estimates");
        Contact[] sweep = [new(1,2,.1,.1),new(1,2,.2,.1),new(1,2,.3,.1),new(1,2,.2,.1),new(1,2,.1,.1)];
        check(MovePressure.ScopedWifi(sweep,1,10)==5 && MovePressure.ScopedWifi(sweep,3,7)==5,"Avoid fresh and empty queues");
        Contact[] pixels = [new(1,2,.1,.1),new(1,2,.1001,.1),new(1,2,.2,.1),new(1,2,.3,.1),
            new(1,2,.3001,.1),new(1,2,.2001,.1),new(1,2,.1,.1)];
        foreach (bool scoped in new[]{false,true})
        foreach (bool stressed in new[]{false,true})
        foreach (int queued in new[]{0,1,2,4,12})
        foreach (double age in new[]{double.NaN,4,4.3,8,8.4,20})
        {
            var copy = pixels.ToArray();
            int count=MovePressure.Wifi(copy,queued,age,1920,1080,true,scoped,stressed);
            check(copy[0]==pixels[0] && copy[count-1]==pixels[^1] && copy[..count].Any(c => Contact.Pixel(c.X,1920)==576),
                "Wi-Fi keeps the original endpoints and reversal pixel");
            if (queued==0 || !(age>=(stressed ? 1000d/240 : 8)))
                check(count==pixels.Length && copy.SequenceEqual(pixels),"No premature Wi-Fi thinning");
            if (queued==1 && !stressed && age>8.33)
                check(count==(scoped?5:7),"Only duplicate pixels removed under early scoped pressure");
            foreach (var barrier in new Contact[]{new(1,0,.3,.2),new(1,1,.3,.2),new(2,2,.3,.2)})
            {
                var blocked=pixels.ToArray();
                blocked[3]=barrier;
                var saved=blocked.ToArray();
                check(MovePressure.Wifi(blocked,queued,age,1920,1080,true,scoped,stressed)==saved.Length &&
                    saved.SequenceEqual(blocked),"Wi-Fi does not rewrite contact boundaries");
            }
        }
        var burst = new MovePressure.Burst();
        var cable = sweep.ToArray();
        check(MovePressure.ScopedUsb(cable,0,15)==5 && MovePressure.ScopedUsb(cable,3,4)==5 &&
            MovePressure.ScopedUsb(cable,1,4.2)==3 && cable[1]==sweep[2] && cable[2]==sweep[4],
            "USB preserves last point and turn during pressure");
        Contact[] edge = [..sweep,new(1,1,.1,.1)];
        Contact[] tiny=[sweep[0],sweep[0],sweep[2],sweep[2],sweep[4]];
        check(MovePressure.Usb(tiny,2,4,1920,1080,true,true,true)==5 &&
              MovePressure.Usb(tiny,2,5,1920,1080,true,true,false)==5 &&
              MovePressure.Usb(tiny,2,5,1920,1080,true,false,true)==5,
              "Keep fresh USB motion or unconfirmed bursts");
        check(MovePressure.Usb(tiny,2,5,1920,1080,true,true,true)==3 &&
              tiny[0]==sweep[0] && tiny[1]==sweep[2] && tiny[2]==sweep[4],"Keep one reversal across queued USB moves");
        check(MovePressure.Usb(edge,2,10,1920,1080,true,true,true)==edge.Length,"USB never thins a press");
        check(MovePressure.ScopedUsb(edge,2,10)==edge.Length && MovePressure.ScopedUsb(sweep,2,double.NaN)==5,
            "USB respects releases and invalid timing");
        check(!burst.Update(2,100,5,0) && burst.Update(2,108,5,0) &&
            !burst.Update(1,200,5,0) && !burst.Update(0,206,8,3),"No burst from a spike, empty queue or long gap");
        var urgent = sweep.ToArray();
        check(MovePressure.ScopedWifi(urgent,1,4,true)==5 && MovePressure.ScopedWifi(urgent,1,5,true)==3 &&
            urgent[1].X==.3 && urgent[2].X==.1,"Scoped Wi-Fi burst preserves turns and last position");
        Contact[] mixed = [..sweep,new(3,1,.3,.4)];
        check(MovePressure.ScopedWifi(mixed,2,6,true)==6,
            "Keep mixed packets intact during an early Wi-Fi burst");
        var lift = sweep.Append(new Contact(1,1,.1,.1)).ToArray();
        check(MovePressure.ScopedWifi(lift,3,9)==6 && lift[^1].Action==1,"Retain all moves before an edge");
        check(MovePressure.ScopedWifi(sweep,3,9)==3 && sweep[1].X==.3 && sweep[2].X==.1,"Scoped Wi-Fi turn and final position");
        var a = MousePreset.From(new Layout()) with { Right = .8, FireScale = .7, ScopedFireScale = .9 };
        var b = a with { X = 1.25, Y = 1.5, Right = .6, Aim = a.Aim with { MouseDpi = 1200 } };
        foreach (var state in Enum.GetValues<AimState>())
        foreach (bool y in new[] { false, true })
        {
            var fit = CombatCalibration.Fit(a, b, state, y, 10.1, 9.9, 10, 12)!;
            double Speed(MousePreset p) => CombatCalibration.Gain(p, state, y) * (y ? p.Y : p.X) / p.Aim.MouseDpi;
            check(Math.Abs(Speed(fit) / Speed(a) - 10d / 12) < 1e-8 &&
                CombatCalibration.Gain(fit, state, !y) == CombatCalibration.Gain(b, state, !y), "calibrate one combat axis " + state);
            check(CombatCalibration.Fit(a, fit, state, y, 10, 9.9, 10.1, 12) == fit, "repeat calculation is idempotent");
            var copy = new Layout();
            fit.Apply(copy);
            var saved = Layout.Read(copy.Export());
            check(MousePreset.From(saved) == fit && saved.PreviousMouse != null, "combat gains and undo survive save");
        }
        foreach (double bad in new[] { .01, 8.9, 11.1, double.NaN, double.PositiveInfinity })
            check(CombatCalibration.Fit(a, b, AimState.Ads, false, 10, bad, 10, 11) == null, "reject unreliable measurements");
        check(CombatCalibration.Fit(a, b with { MatchAspect = !a.MatchAspect }, AimState.Fire, false, 9, 9, 9, 10) == null &&
            CombatCalibration.Fit(a, b, AimState.Ads, true, 10, 10, 10, .1) == null, "reject aspect changes and out-of-range scale");
        foreach (int size in new[] { 720, 1080, 1920, 2400 })
        foreach (bool vertical in new[] { false, true })
        foreach (int depth in new[] { 2, 4, 8, 32 })
        {
            var sweep24 = Enumerable.Range(1,8).Select(i => new Contact(9,2,
                vertical ? .3 : (24*i+.25)/size, vertical ? (24*i+.25)/size : .3)).ToArray();
            var usb = sweep24.ToArray();
            var wifi = sweep24.ToArray();
            check(MovePressure.Usb(usb,depth,20,size,size,true,true,true)==8 && usb.SequenceEqual(sweep24) &&
                  MovePressure.Wifi(wifi,depth,20,size,size,true,true,true)==8 && wifi.SequenceEqual(sweep24),
                  "A delayed packet cannot amplify a 24px camera step");
        }
        var line = Enumerable.Range(1, 13).Select(i => new Contact(9, 2, i / 512d, .3)).ToArray();
        var old = line.ToArray();
        check(MovePressure.Reduce(old, 8, 17, 1920, 1080, true) == 3 &&
            old[0] == line[0] && old[1] == line[6] && old[2] == line[12], "deep combat queue keeps endpoints and midpoint");
        check(MovePressure.Reduce(line.ToArray(), 7, 17, combat: true) == 5 &&
              MovePressure.Reduce(line.ToArray(), 8, 16, combat: true) == 5 &&
              MovePressure.Reduce(line.ToArray(), 8, 17) == 5, "no extra thinning outside late combat");
        var path = line.Concat(line.Take(12).Reverse()).Append(new Contact(9, 1, .1, .3))
            .Append(new Contact(12, 0, .3, .2)).ToArray();
        int len = MovePressure.Reduce(path, 16, 30, combat: true);
        check(len == 7 && path[2] == line[^1] && path[4] == line[0] && path[5].Action == 1 && path[6].Action == 0,
            "reversal, lift and fresh press survive backlog");
        foreach (bool rightFire in new[] { true, false })
        foreach (bool across in new[] { true, false })
        foreach (int rate in new[] { 60, 90, 120, 240 })
        {
            var map = new Layout();
            map.PairMouse(rightFire);
            var frames = new LookFrames(rate, 120);
            var changes = new List<Contact>();
            var engine = new TouchEngine(map, changes.Add);
            engine.PreparePlayback();
            engine.Key("W", true); engine.Key("D", true);
            engine.Key("Mouse1", true); engine.Key("Mouse2", true);
            frames.AddTimed(2, 2, map.Aim, 1, 800, MouseFeel.Adaptive);
            frames.Flush(engine, .3);
            var view = new FingerView[10];
            check(engine.ScopedCombat && engine.CopyFingers(view) == 4 &&
                view.Take(4).Select(p => p.Role).ToHashSet().SetEquals([FingerRole.Stick, FingerRole.Fire, FingerRole.Scope, FingerRole.Aim]),
                "four separate roles in either mouse configuration");
            var first = changes[^1];
            frames.AddTimed(across ? -1 : 2, across ? 2 : -1, map.Aim, 2, 800, MouseFeel.Adaptive);
            frames.Flush(engine, .3);
            var second = changes[^1];
            check(frames.HasTail && (across ? second.X < first.X : second.Y < first.Y), "immediate single-axis reversal");
            frames.Flush(engine);
            check(!frames.HasTail && (across ? changes[^1].X == second.X && changes[^1].Y > second.Y :
                changes[^1].Y == second.Y && changes[^1].X > second.X), "orthogonal tail unaffected");
            engine.Key(rightFire ? "Mouse1" : "Mouse2", false);
            check(!engine.ScopedCombat && engine.Combat && engine.Count == 3, "leaving ADS preserves shooting");
            engine.Release();
        }
        // A small reverse correction may be shorter than the buffered part
        // of the preceding flick. The old filter threw that distance away.
        foreach (var feel in new[] { MouseFeel.Smooth, MouseFeel.Adaptive })
        foreach (var rate in new[] { 60, 90, 120, 240 })
        foreach (var sign in new[] { -1, 1 })
        {
            Layout map = new();
            map.Fps = map.Fps with { Feel = feel };
            double RunStroke(double smoothing)
            {
                double total = 0;
                Contact prior = default;
                var engine = new TouchEngine(map, c => {
                    if (c.Action == 2 && c.Id == prior.Id) total += (c.X-prior.X)*1920;
                    prior = c;
                });
                var frame = new LookFrames(rate,1000);
                int stamp = 0;
                for(int i = 0; i < 64; i++)
                {
                    foreach(int dx in new[]{8,-1,-7})
                    {
                        frame.AddTimed(sign*dx,0,map.Aim,stamp+=12,800,feel);
                        frame.Flush(engine,smoothing);
                    }
                    frame.Flush(engine);
                }
                engine.Release();
                return total;
            }
            check(Math.Abs(RunStroke(map.Fps.Filter())-RunStroke(0))<1e-7,
                $"No discarded {feel} tail on repeated small reversals at {rate} Hz");
        }
        var trace = new AimTrace();
        for (int i = 0; i < 20; i++)
            trace.Update([new(FingerRole.Fire, 1, .9, .4), new(FingerRole.Aim, 2, i * .01, .5)], i*33);
        check(trace.Points.Length == 12 && trace.Points[0].X == .08 && trace.Points[^1].X == .19,
            "Trail has a fixed bound and ignores shots");
        check(trace.Update([new(FingerRole.Aim, 2, .19, .5)], 1027) && trace.Points.Length == 1,
            "Stationary trace fades after 400 ms");
        trace.Update([new(FingerRole.Aim, 2, .2, .5)], 1030);
        trace.Update([new(FingerRole.Aim, 3, .6, .5)], 1040);
        check(trace.Points.Length == 1 && trace.Points[0].Id == 3 &&
              trace.Update([], 1050) && trace.Points.IsEmpty, "Never join two aim fingers or retain a hidden path");
        // The longer axis can keep moving even while the shorter one reverses.
        foreach (int hz in new[] { 125, 250, 500, 1000, 2000, 4000, 8000 })
        foreach (bool vertical in new[] { false, true })
        foreach (int sign in new[] { -1, 1 })
        {
            var map = ShooterProfile.Prepare(new Layout());
            var motionPoints = new List<Contact>();
            var engine = new TouchEngine(map, motionPoints.Add);
            engine.PreparePlayback();
            foreach (var k in new[] { "W", "A", "Mouse2", "Mouse1" }) engine.Key(k, true);
            var frames = new LookFrames(120, hz);
            void Feed(int minor, int major, long now) => frames.AddTimed(vertical ? major : minor * sign,
                vertical ? minor * sign : major, map.Aim, now, 800, MouseFeel.Smooth);
            double Axis(Contact c) => (vertical ? c.Y : c.X) * sign;
            Feed(6, 9, 1);
            frames.Flush(engine, .30);
            var origin = Axis(motionPoints[^1]);
            Feed(-1, 10, 2);
            frames.Flush(engine, .30);
            var reverse = Axis(motionPoints[^1]);
            frames.Flush(engine);
            check(reverse < origin && Axis(motionPoints[^1]) == reverse && engine.ScopedCombat,
                "Smooth small correction is immediate, orthogonal tail survives");
            motionPoints.Clear();
            Feed(12, 2, 3);
            Feed(-12, -2, 4);
            frames.Flush(engine, .30);
            check(motionPoints.Count >= 2 && Axis(motionPoints[0]) > Axis(motionPoints[^1]) && !frames.HasTail,
                "Smooth out-and-back keeps both legs within one mouse tick");
            engine.Release();
        }
        // A shallow V has a positive dot product even though the minor axis reversed.
        foreach (int dpi in new[] { 800, 1600, 3200 })
        foreach (int rate in new[] { 60, 120, 240 })
        foreach (bool vertical in new[] { false, true })
        foreach (int sign in new[] { -1, 1 })
        foreach (bool split in new[] { false, true })
        foreach (bool stopMajor in new[] { false, true })
        foreach (var feel in new[] { MouseFeel.Competitive, MouseFeel.Adaptive, MouseFeel.Raw, MouseFeel.Precision })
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
            int first = feel switch { MouseFeel.Adaptive => 24, MouseFeel.Precision => 32, _ => 16 };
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
