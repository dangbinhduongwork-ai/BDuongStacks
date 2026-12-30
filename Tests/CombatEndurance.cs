using BDuong;

static class CombatEndurance
{
    static void CheckCursor(Action<bool,string> check)
    {
        var session = new SessionLatency();
        long ms = System.Diagnostics.Stopwatch.Frequency / 1000;
        var original = session.Mark();
        for (int i=0;i<SessionLatency.Capacity-24;i++) session.Scoped(ms,ms,ms,50*ms);
        var start = session.Mark();
        for (int i=1;i<=100;i++) session.Scoped(ms,ms,ms,(i+1)*ms);
        var end = session.Mark();
        session.Scoped(ms,ms,ms,999*ms);
        check(session.Between(original,end,out var expired)==null && expired!.Contains("bộ đệm") &&
            session.Between(end,end,out var none)==null && none!.Contains("Chưa có"),"Explain expired and missing measurements");
        var busy=session.Mark();
        for (int i=0;i<275*180;i++) session.Scoped(ms,ms,ms,3*ms);
        check(session.Between(busy,session.Mark(),out var why) is { Count:49500, P95:2, P99:2 } && why==null,
            "Retain three minutes of scoped input at 275 writes per second");
        check(session.Between(start,end) is { Count:100, P95:95, P99:99, Max:100 } &&
              session.Between(original,start)==null && session.Between(end,start)==null,
              "Count both sides of ring wrap, discard expired windows and ignore later writes");
        session.BeginScope(2*ms);
        session.Scoped(ms,ms,ms,30*ms);
        check(session.Between(start,end)==null && session.CurrentScope()==null,"Scope reset invalidates A/B cursor");
        var clean = session.Mark();
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i=0;i<120;i++) session.Scoped(3*ms,4*ms,5*ms,6*ms);
        long bytes = GC.GetAllocatedBytesForCurrentThread()-before;
        check(bytes==0 && session.Between(clean,session.Mark()) is { Count:120, P99:3 },
              "First scoped writes after a rate change reuse existing histograms");
    }

    // Synthetic timestamps only. This checks invariants, never hardware speed.
    public static void Run(Action<bool, string> check)
    {
        var timing = new SessionLatency();
        CheckSocketRanks(check);
        BurstAimChecks.Run(check);
        CheckCursor(check);
        WirelessCombat.Run(check);
        FineAimChecks.Run(check);
        long ms = System.Diagnostics.Stopwatch.Frequency/1000;
        timing.Scoped(ms,3*ms,6*ms,7*ms);
        timing.Scoped(4,3,2,1);
        var times = timing.Snapshot();
        check(times.Samples[(int)InputPath.ScopedDispatch] is { Count:1, Max:2 } &&
            times.Samples[(int)InputPath.ScopedQueue]?.Max == 3 &&
            times.Samples[(int)InputPath.ScopedWrite]?.Max == 1 &&
            times.Samples[(int)InputPath.ScopedMotion]?.Max == 6 && times.Details().Count()==4,
            "Four-finger PC stages use one matched packet and ignore reversed clocks");
        var soak = new TouchEngine(ShooterProfile.Prepare(new Layout()), _ => {});
        for (int i=1;i<120;i++) timing.Scoped(ms,3*ms,6*ms,7*ms);
        var report = new InputHealth(null,null,null,120,1,0,120) { Session=timing.Snapshot(), CurrentScope=timing.CurrentScope() };
        timing.BeginScope(10*ms);
        timing.Scoped(ms,3*ms,6*ms,12*ms);
        check(timing.CurrentScope()==null && timing.Snapshot().Samples[(int)InputPath.ScopedMotion]?.Count==121,
            "Previous write stays in session when it completes after the rate change");
        for(int i=0;i<120;i++) timing.Scoped(10*ms,11*ms,12*ms,13*ms);
        var segment=timing.CurrentScope()!;
        check(segment.Samples[(int)InputPath.ScopedMotion] is { Count:120,P95:3 } &&
            segment.Samples.Count(s=>s?.Count==120)==4 && !SessionStats.FourTouches(segment,240).Contains("vượt") &&
            timing.Snapshot().Samples[(int)InputPath.ScopedMotion]?.P95==6,"120 → 240 Hz does not reuse the 6 ms window");
        check(LatencyAdvice.Evaluate(report,null,null,null,null,null,null,34,false).Code=="combat-queue" &&
            LatencyAdvice.Evaluate(report,null,null,null,null,null,null,43,false).Code=="heat",
            "Four-contact queue diagnosis never overrides temperature");
        var render = new RenderIntervals();
        var view = new FingerView[10];
        for (int cycle=0;cycle<21600;cycle++)
        {
            soak.PreparePlayback();
            soak.Key("W",true);
            soak.Key(cycle%2==0?"A":"D",true);
            soak.Key("Mouse2",true);
            soak.Key("Mouse1",true);
            for (int frame=0;frame<40;frame++)
            {
                render.Add(8333,200);
                soak.Look(frame%2==0?.002:-.002,.001,accelerated:true,compact:cycle%2==0);
                if (!soak.ScopedCombat || soak.CopyFingers(view)!=4) throw new Exception("Lost a combat contact");
            }
            // Both possible mouse-up orders around a focus change. Late key-ups
            // after rotation or another focus loss must not recreate a contact.
            string early = cycle % 2 == 0 ? "Mouse1" : "Mouse2";
            if (cycle % 3 != 0) soak.Key(early, false);
            soak.Release();
            soak.Key("Mouse1",false);
            soak.Key("Mouse2",false);
            soak.Release();
            if (soak.Count!=0) throw new Exception("Stuck contact on focus loss");
        }
        check(render.Read(120) is { Count:512, LongestRun:0 },"Two virtual hours at 120 Hz, 21600 focus cycles");
        foreach (int hz in new[] { 125, 250, 500, 1000, 2000, 4000, 8000 })
        foreach (int fps in new[] { 60, 90, 120, 240 })
        foreach (bool rightFire in new[] { false, true })
        {
            var map = ShooterProfile.Prepare(new Layout());
            map.PairMouse(rightFire);
            map.Fps = map.Fps with { Feel = hz switch { 125 => MouseFeel.Raw, 2000 => MouseFeel.Fine, 500 or 4000 => MouseFeel.Competitive, _ => MouseFeel.Adaptive } };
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

    static void CheckSocketRanks(Action<bool,string> check)
    {
        var timer=new SessionLatency();
        var values=new List<double>();
        var rng=new Random(119);
        foreach (double invalid in new[]{double.NaN,double.PositiveInfinity,-1d}) timer.Observe(InputPath.Queue,invalid);
        check(timer.Snapshot().Samples[(int)InputPath.Queue]==null,"No invalid values in transport statistics");
        for (int i=0;i<3600;i++)
        {
            double sample=i switch
            {
                <100 => i%3==0 ? .64 : .63,
                <800 => rng.NextDouble()*10,
                <1500 => 10+rng.NextDouble()*90,
                <2800 => 100+rng.NextDouble()*900,
                _ => 1000+rng.NextDouble()*1000
            };
            values.Add(sample);
            timer.Observe(InputPath.Queue,sample);
            if (i>100 && i%43!=0 && i!=3599) continue;
            var sorted=values.Order().ToArray();
            double Upper(double v) => Math.Min(sorted[^1], v switch {
                <=10 => Math.Ceiling(v*100)/100, <=100 => Math.Ceiling(v*10)/10,
                <=1000 => Math.Ceiling(v), _ => sorted[^1] });
            var expected=new TailStats(sorted.Length,Upper(sorted[i-sorted.Length/20]),
                i>=99?Upper(sorted[i-sorted.Length/100]):null,sorted[^1]);
            var observed=timer.Snapshot().Samples[(int)InputPath.Queue];
            check(observed==expected && ReferenceEquals(observed,timer.Snapshot().Samples[(int)InputPath.Queue]),
                "Blocked histogram keeps exact queue p95, p99, maximum and cached result");
        }
    }
}
