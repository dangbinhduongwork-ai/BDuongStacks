using BDuong;
using System.Buffers.Binary;

static class PacketChecks
{
    public static void Run(Action<bool, string> check)
    {
        byte[] packet = new byte[48];
        packet[4] = 48;
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(36), -377);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(40), 139);
        check(RelativePackets.TryRead(packet, out int x, out int y) && x == -377 && y == 139, "signed raw deltas");
        foreach (int offset in new[] { 0, 4, 16, 24 })
        {
            packet[offset]++;
            check(!RelativePackets.TryRead(packet, out _, out _), "reject non-mouse, malformed, background and absolute input");
            packet[offset]--;
        }
        check(!RelativePackets.TryRead(packet[..47], out _, out _), "reject truncated input");
        foreach (int rate in new[]{60,90,120,144,240})
        {
            var cadence = new FrameCadence(rate,720000);
            long now = 100000;
            check(cadence.TryTick(now),"First raw movement is immediate");
            bool unique=true;
            for (int i=1;i<=10000;i++)
            {
                long due=now+cadence.Delay(now);
                now=due+(i%137==0 ? 3*cadence.Interval : i%4);
                unique &= !cadence.TryTick(due-1) && cadence.TryTick(now) &&
                    !cadence.TryTick(now) && cadence.Delay(now)>0 && cadence.Delay(now)<=cadence.Interval;
            }
            check(unique,"Only one dispatch per deadline despite stalls and coincident callbacks");
        }
        var motion361 = new MotionSource();
        packet[8] = 1;
        packet[24] = 1;
        check(!motion361.Read(packet, true, out _, out _), "absolute pointer cannot claim camera");
        packet[24] = 0;
        packet[8] = 2;
        check(motion361.Read(packet, true, out _, out _), "first mouse owns current lock");
        packet[8] = 1;
        check(!motion361.Read(packet, true, out x, out y) && x == 0 && y == 0, "foreign mouse discarded");
        check(motion361.Read(packet, false, out _, out _), "legacy all sources");
        motion361.Reset();
        check(motion361.Read(packet, true, out _, out _), "new lock can switch devices");
        foreach (double aspect in new[] { 16d/9, 19.5/9, 20d/9, 21d/9, 9d/20 })
        {
            var map370 = new Layout { Fps = new() { MatchAspect = true, Feel = MouseFeel.Competitive } };
            var log370 = new List<Contact>();
            var e370 = new TouchEngine(Layout.Read(map370.Export()), log370.Add) { Aspect = aspect };
            var f370 = new LookFrames(120);
            f370.AddTimed(5, 5, map370.Aim, 1, 800, MouseFeel.Competitive);
            f370.Flush(e370);
            double sx = log370[^1].X - log370[0].X, sy = log370[^1].Y - log370[0].Y;
            check(sx > 0 && Math.Abs(sx * aspect - sy) < 1e-10, "diagonal calibration in device pixels");
            var preset370 = MousePreset.From(map370);
            check(preset370.MatchAspect && Calibration.Vertical(preset370, preset370, 3, 4) == .75 &&
                Calibration.Vertical(preset370, preset370, 3, 0) == null, "independent pitch calibration");
            check(new FpsControls().HorizontalFactor(aspect) == 1, "legacy aspect behavior");
        }
        foreach (int sign in new[] { -1, 1 })
        foreach (var mode371 in new[] { MouseFeel.Competitive, MouseFeel.Raw, MouseFeel.Precision, MouseFeel.Adaptive })
        {
            var map371 = new Layout { Fps = new() { Feel = mode371, FireLock = true },
                Aim = new(Left: .64, Right: .72, Top: .25, Bottom: .4, UseZone: true, StartX: .7) };
            var history = new List<Contact>();
            var camera = new TouchEngine(map371, history.Add) { TouchPixels = (2400, 1080) };
            for (int i = 0; i < 1200; i++) camera.Look(sign * 11.37 / 2400, .34 / 1080, accelerated: true);
            int totalX = 0, totalY = 0, priorX = 0, priorY = 0;
            foreach (var c in history)
            {
                int px = Contact.Pixel(c.X, 2400), py = Contact.Pixel(c.Y, 1080);
                if (c.Action == 2) { totalX += px - priorX; totalY += py - priorY; }
                priorX = px; priorY = py;
            }
            check(camera.CameraResets > 40 && Math.Abs(totalX - sign * 13644) <= 1 && Math.Abs(totalY - 408) <= 1,
                "carry subpixel aim through repeated boundary lifts "+mode371);
        }
        // Ten minutes of synthetic time, with real contact lifetimes and no sleeps.
        var long401 = ShooterProfile.Prepare(new Layout());
        int down401 = 0, up401 = 0;
        double? last401 = null;
        bool level401 = true;
        var rows401 = new HashSet<double>();
        var camera401 = new TouchEngine(long401, c =>
        {
            if (c.Action == 0) down401++;
            if (c.Action == 1) up401++;
            if (down401 <= 3 || c.Action == 1) return;
            // A DOWN may settle on a row clear of buttons. The camera must never see it.
            if (c.Action == 0) { last401 = c.Y; rows401.Add(Math.Round(c.Y, 6)); }
            level401 &= Math.Abs(last401!.Value - c.Y) < 1e-10;
        }) { TouchPixels = (2400,1080), Aspect = 20d/9 };
        camera401.PreparePlayback();
        camera401.Key("W", true); camera401.Key("D", true);
        camera401.Key("Mouse2", true); camera401.Key("Mouse1", true);
        for (int i = 0; i < 72000; i++)
        {
            camera401.Look(i % 240 < 120 ? .074 : -.074, 0, 120, true);
            if (camera401.Count != 4 || !camera401.Combat) throw new Exception("sweep lost combat");
        }
        long resets401 = camera401.CameraResets;
        camera401.Release();
        check(level401 && rows401.Count <= 2 && resets401 > 1000 && down401 == up401 && camera401.Count == 0,
            "600 simulated seconds horizontal under paired fire with no Y drift or stale fingers");
        foreach (int poll in new[] { 125, 500, 1000, 2000, 4000, 8000 })
        foreach (int rate in new[] { 60, 90, 120, 144, 240 })
        {
            var frames = new LookFrames(rate, poll);
            var output = new List<Contact>();
            var layout = new Layout { Fps = new() { Feel = MouseFeel.Competitive } };
            var engine = new TouchEngine(layout, output.Add);
            long stamp = 0;
            void Add(int dx, int dy) => frames.AddTimed(dx, dy, layout.Aim, ++stamp, 800, MouseFeel.Competitive);
            Add(14, 0); Add(0, 14); Add(-14, 0); Add(0, -14);
            frames.Flush(engine);
            check(output.Any(p => p.X > output[0].X && p.Y > output[0].Y) &&
                Math.Abs(output[^1].X - output[0].X) < 1e-8 && Math.Abs(output[^1].Y - output[0].Y) < 1e-8, "four-leg micro path");
            output.Clear();
            for (int i = 0; i < poll; i++)
            {
                Add(i % 2 == 0 ? 1 : -1, 0);
                if ((i + 1) * rate / poll != i * rate / poll) frames.Flush(engine);
            }
            frames.Flush(engine);
            Add(8, 0); Add(-8, 0); Add(9, 0); Add(-9, 0);
            frames.Clear();
            int before = output.Count;
            frames.Flush(engine);
            check(output.Count == before && !frames.HasTail && engine.Count == 1 && engine.ClippedSweeps == 0, "bounded synthetic polling and cancellation");
        }
    }
}
