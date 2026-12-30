using BDuong;

static class BurstAimChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (var feel in new[] { MouseFeel.Raw, MouseFeel.Competitive, MouseFeel.Precision,
                                      MouseFeel.Adaptive, MouseFeel.Custom })
        foreach (int hz in new[] { 125, 500, 1000, 4000, 8000 })
        foreach (int rate in new[] { 60, 90, 120, 240 })
        foreach (bool y in new[] { false, true })
        {
            double baseline = Travel(feel, hz, rate, y, 1000000 / hz);
            foreach (var pattern in new int[][] { [1,7], [2,6], [1,1,2,4], [4,12], [1,15], [16,16,1,2,4,1] })
            {
                double mixed = Travel(feel,hz,rate,y,1,groups:pattern);
                check(Math.Abs(mixed / baseline - 1) <= .01,
                    $"Variable groups {string.Join(',',pattern)} {feel} {hz} Hz, {rate} Hz Y={y} {mixed} vs {baseline}");
            }
            foreach (int gap in new[] { 0, 1 })
            {
                double burst = Travel(feel, hz, rate, y, gap);
                double tolerance = feel is MouseFeel.Raw or MouseFeel.Competitive ? 1e-9 : .01;
                check(baseline > 0 && Math.Abs(burst / baseline - 1) <= tolerance,
                    $"Eight reports {feel} {hz} Hz, {rate} Hz Y={y} gap={gap} {burst} vs {baseline}");
            }
        }
    }

    public static void Replay(Layout source)
    {
        var copy = Layout.Read(source.Export());
        var pan = copy.Items.FirstOrDefault(i=>copy.CanPairCfgMouse(i.Id));
        if (pan==null) return;
        copy.GroupCfgTaps();
        copy.QuickCfgFps(pan.Id,true);
        foreach (var feel in new[] { MouseFeel.Raw, MouseFeel.Competitive, MouseFeel.Precision,
                                      MouseFeel.Adaptive, MouseFeel.Custom })
        foreach (bool y in new[] {false,true})
        {
            double even=Travel(feel,1000,120,y,1000,copy);
            foreach (var pattern in new int[][] { [8], [1,7], [1,15], [16,16,1,2,4,1] })
            {
                double burst=Travel(feel,1000,120,y,1,copy,pattern);
                if (even<=0 || burst<=0 || (feel is MouseFeel.Raw or MouseFeel.Competitive) && even!=burst)
                    throw new Exception("Invalid CFG burst replay");
                Console.WriteLine($"CFG 1920x1080 · 1000 Hz · 120 Hz · {feel} {(y?"Y":"X")} [{string.Join(',',pattern)}] {even} → {burst} px · {(burst/even-1)*100:F2}%");
            }
        }
    }

    static double Travel(MouseFeel feel, int hz, int rate, bool vertical, int gap, Layout? source=null, int[]? groups=null)
    {
        var map = source==null ? new Layout() : Layout.Read(source.Export());
        if (source==null)
        {
            map.PairMouse(true);
            map.Aim = map.Aim with { Camera=CameraMode.Adaptive, SeparateSpeed=true,
                ResponseX=new(.8,1,1.2), ResponseY=new(.85,1,1.1) };
        }
        int Pixel(Contact c) => vertical ? Contact.Pixel(c.Y,1080) : Contact.Pixel(c.X,1920);
        map.Fps = map.Fps with { Feel=feel };
        double distance = 0;
        Contact prior = default;
        bool moving = false;
        var engine = new TouchEngine(map, c =>
        {
            if (!moving) return;
            if (c.Action==2)
            {
                if (prior.Id!=c.Id) throw new InvalidOperationException("Lost aim finger");
                distance += source!=null ? Pixel(c)-Pixel(prior) : vertical ? c.Y-prior.Y : c.X-prior.X;
            }
            prior = c;
        });
        engine.PreparePlayback();
        foreach (string key in new[] {map.Pad[0],map.Pad[3],"Mouse2","Mouse1"}) engine.Key(key,true);
        moving = true;
        var frames = new LookFrames(rate,1000000);
        int end=0, group=0;
        for (int i=0;i<2000;i++)
        {
            if(i==end) end=Math.Min(2000,i+(groups==null ? 8 : groups[group++%groups.Length]));
            long t = 10000L+(end-1)*(1000000/hz)-(end-1-i)*gap;
            frames.AddTimed(vertical?0:1,vertical?1:0,map.Aim,t,map.Aim.MouseDpi,feel);
            if (i*rate/hz != (i+1)*rate/hz) frames.Flush(engine,map.Fps.Filter());
        }
        frames.Flush(engine);
        if (!engine.ScopedCombat || engine.Count!=4) throw new InvalidOperationException("Lost scoped combat");
        engine.Release();
        return distance;
    }
}
