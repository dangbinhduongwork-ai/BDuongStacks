using BDuong;

static class BurstAimChecks
{
    public static void Run(Action<bool, string> check)
    {
        var map=new Layout { SensitivityX=1.30,SensitivityY=1.14,
            Aim=new Aim(Boost:.25) {Camera=CameraMode.Adaptive} };
        map.PairMouse(true);
        CheckShort(map,check);
        CheckCrossAxis(map,check);
        CheckEdges(map,check);
        CheckResume(map,check);
        CheckFlicks(map,check);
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
        CheckResume(copy,(ok,message)=>{if(!ok) throw new Exception(message);});
        Console.WriteLine("PASS · CFG resumed X/Y, 4 contacts, tagged and untagged drains after idle");
        CheckFlicks(copy,(ok,message)=>{if(!ok) throw new Exception(message);});
        CheckShort(copy,(ok,message)=>{if(!ok) throw new Exception(message);});
        CheckCrossAxis(copy,(ok,message)=>{if(!ok) throw new Exception(message);});
        Console.WriteLine("PASS · CFG 32 reports with ±1 drift or 4-count steps, 125-8000 Hz, held WASD/fire/ADS");
        Console.WriteLine("PASS · CFG 32 constant and varying reports, grouped and ungrouped 125-8000 Hz, X/Y within 1 px");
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

    static void CheckResume(Layout source,Action<bool,string> check)
    {
        var map=Layout.Read(source.Export());
        foreach(var feel in new[]{MouseFeel.Custom,MouseFeel.Precision,MouseFeel.Adaptive,MouseFeel.Fine})
        foreach(int hz in new[]{125,500,1000,2000,8000})
        foreach(bool y in new[]{false,true})
        foreach(bool marked in new[]{true,false})
        {
            map.Fps=map.Fps with { Feel=feel };
            int Run(int pause,int group)
            {
                var frames=new LookFrames(120,1_000_000);
                int distance=0,next=1;
                Contact prior=default;
                int Pixel(Contact c)=>y ? Contact.Pixel(c.Y,1080) : Contact.Pixel(c.X,1920);
                bool active=false;
                var engine=new TouchEngine(map,c=>
                {
                    if(!active)return;
                    if(c.Action==2)
                    {
                        if(c.Id!=prior.Id) throw new InvalidOperationException("Camera id changed");
                        distance+=Pixel(c)-Pixel(prior);
                    }
                    prior=c;
                }) { CoalesceLookPixels=true,TouchPixels=(1920,1080) };
                engine.PreparePlayback();
                foreach(string k in new[]{map.Pad[0],map.Pad[3],"Mouse2","Mouse1"}) engine.Key(k,true);
                active=true;
                void Tick(long t)
                {
                    while(t*120>=next*1_000_000L){frames.Flush(engine,map.Fps.Filter());next++;}
                }
                void Send(long t,int batch)=>frames.AddTimed(y?0:4,y?4:0,map.Aim,10000+t,map.Aim.MouseDpi,feel,marked?batch:0);
                for(int i=0;i<24;i++)
                {
                    long t=i*1_000_000L/hz;
                    Tick(t); Send(t,1);
                }
                long start=23_000_000L/hz+pause*1000;
                Tick(start);
                distance=0;
                for(int i=0;i<16;i+=group)
                {
                    long t=start+(i+group-1)*1_000_000L/hz;
                    Tick(t);
                    for(int j=0;j<group;j++) Send(t+j,j==0?group:-1);
                }
                frames.Flush(engine);
                if(frames.HasTail) frames.Flush(engine);
                if(!engine.ScopedCombat || engine.Count!=4 || engine.ClippedSweeps!=0)
                    throw new InvalidOperationException("Lost combat during pause");
                active=false;
                foreach(string k in new[]{"Mouse1","Mouse2",map.Pad[3],map.Pad[0]}) engine.Key(k,false);
                engine.Release();
                if(engine.Count!=0) throw new InvalidOperationException("Stuck after resume");
                return distance;
            }
            foreach(int n in new[]{8,16})
            {
                int boundary=(int)(16000d/120-(n-1)*1000d/hz);
                int expiry=1000-(n-1)*1000/hz;
                foreach(int pause in new[]{20,80,118,119,Math.Max(20,boundary),Math.Max(20,boundary+1),501,
                    expiry-1,expiry,expiry+1,1000,1001,2000,5000}.Distinct())
                {
                    int regular=Run(pause,1), grouped=Run(pause,n);
                    check(regular>0 && Math.Abs(grouped-regular)<=1,
                        $"Resume {feel} {hz}Hz Y={y} tagged={marked} {pause}ms n={n} {regular} vs {grouped}");
                }
            }
        }
    }

    static void CheckCrossAxis(Layout map,Action<bool,string> check)
    {
        foreach (var feel in new[]{MouseFeel.Precision,MouseFeel.Adaptive,MouseFeel.Custom,MouseFeel.Fine})
        foreach (int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach (bool y in new[]{false,true})
        foreach (int pattern in new[]{1,2,3,4})
        {
            double even=Travel(feel,hz,120,y,0,map,[1],32,pattern:pattern);
            foreach (bool known in new[]{false,true})
            foreach (int[] groups in new int[][]{ [8],[1,7,2,6] })
            {
                double burst=Travel(feel,hz,120,y,1,map,groups,32,known,pattern:pattern);
                check(even>0 && Math.Abs(burst-even)<=1,
                    $"Burst axes {feel} {hz} Hz Y={y} pattern={pattern} marked={known} group={groups[0]} {even} vs {burst}");
            }
        }
    }

    static void CheckEdges(Layout map,Action<bool,string> check)
    {
        // Prime the estimator with a burst for which no interval is known.
        // Reversing an axis, changing DPI, a button edge or an idle interval
        // must not carry a correction from that burst into the next swipe.
        double After(bool prime,int edge)
        {
            var m=Layout.Read(map.Export());
            m.Fps=m.Fps with {Feel=MouseFeel.Precision};
            Contact last=default;
            var engine=new TouchEngine(m,c=>last=c);
            engine.PreparePlayback();
            foreach(string key in new[]{m.Pad[0],m.Pad[3],"Mouse2","Mouse1"}) engine.Key(key,true);
            var f=new LookFrames(120,1000000);
            for (int i=0;i<(prime?8:1);i++)
                f.AddTimed(1+i%2,0,m.Aim,10000,800,m.Fps.Feel,i==0 ? 8 : -1);
            f.Flush(engine);
            if (edge==0) f.EndGainAdjustment();
            double start=last.X;
            for(int i=0;i<8;i++)
                f.AddTimed(edge==1?-1:1,0,m.Aim,edge==2?220000:11000,edge==3?1600:800,m.Fps.Feel,i==0?8:-1);
            f.Flush(engine);
            double result=last.X-start;
            engine.Release();
            return result;
        }
        foreach(int edge in new[]{0,1,2,3})
        {
            double basis=After(false,edge);
            check(Math.Abs(basis)>0 && Math.Abs(After(true,edge)-basis)<1e-9,"No deferred aim across edge "+edge);
        }
    }

    static void CheckFlicks(Layout map,Action<bool,string> check)
    {
        foreach (var feel in new[]{MouseFeel.Custom,MouseFeel.Precision,MouseFeel.Adaptive})
        foreach (bool vertical in new[]{false,true})
        foreach (bool marked in new[]{false,true})
        foreach (int size in new[]{8,16,32})
        {
            double last=0;
            foreach (int delta in new[]{4,7,8,9,10})
            {
                double even=Travel(feel,1000,120,vertical,0,map,[1],32,marked,step:delta);
                double drain=Travel(feel,1000,120,vertical,1,map,[size],32,marked,step:delta);
                check(drain>last && Math.Abs(drain-even)<=1,
                    $"Flick {feel} Y={vertical} batch={size} tagged={marked} delta={delta} {even} vs {drain}");
                last=drain;
            }
        }
    }

    static void CheckShort(Layout map,Action<bool,string> check)
    {
        foreach(var feel in new[]{MouseFeel.Precision,MouseFeel.Adaptive,MouseFeel.Custom,MouseFeel.Raw,MouseFeel.Competitive})
        foreach(int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach(bool vertical in new[]{false,true})
        foreach(bool mixed in new[]{false,true})
        {
            double even=Travel(feel,hz,120,vertical,0,map,[1],32,mixed:mixed);
            foreach(int gap in new[]{0,1,49,50,51,80})
            foreach(bool known in new[]{false,true})
            {
                double burst=Travel(feel,hz,120,vertical,gap,map,[8],32,known,mixed);
                check(even>0 && Math.Abs(burst-even)<=1,
                    $"Short {feel} {hz} Hz Y={vertical} gap={gap} explicit={known} mixed={mixed} {even} vs {burst}");
            }
        }
    }

    static double Travel(MouseFeel feel, int hz, int rate, bool vertical, int gap, Layout? source=null, int[]? groups=null,
        int count=2000,bool known=false,bool mixed=false,int pattern=0,int step=0)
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
        if (step!=0)
        {
            engine.TouchPixels=(1920,1080);
            engine.CoalesceLookPixels=true;
        }
        engine.PreparePlayback();
        foreach (string key in new[] {map.Pad[0],map.Pad[3],"Mouse2","Mouse1"}) engine.Key(key,true);
        moving = true;
        var frames = new LookFrames(rate,1000000);
        int end=0, group=0, start=0, nextTick=1;
        for (int i=0;i<count;i++)
        {
            if(i==end)
            {
                start=i;
                end=Math.Min(count,i+(groups==null ? 8 : groups[group++%groups.Length]));
                if (count==32) while ((end-1)*rate>=nextTick*hz) { frames.Flush(engine,map.Fps.Filter()); nextTick++; }
            }
            long t = 10000L+(end-1)*(1000000/hz)+(count==32 ? i-start : i-end+1)*gap;
            int batch=known ? i==start ? end-start : -1 : 0;
            int delta=step!=0 ? step : pattern switch { 1=>4, 2=>1+i%4, _=>mixed || pattern>0 ? 1+i%2 : 1 };
            int drift=pattern switch { 3=>i%3==0?1:0, 4=>i%2==0?-1:1, _=>0 };
            frames.AddTimed(vertical?drift:delta,vertical?delta:drift,map.Aim,t,map.Aim.MouseDpi,feel,batch);
            if (count!=32 && i*rate/hz != (i+1)*rate/hz) frames.Flush(engine,map.Fps.Filter());
        }
        frames.Flush(engine);
        if (!engine.ScopedCombat || engine.Count!=4) throw new InvalidOperationException("Lost scoped combat");
        engine.Release();
        if (engine.Count!=0 || engine.ClippedSweeps!=0) throw new InvalidOperationException("Burst release or clipping");
        return distance;
    }
}
