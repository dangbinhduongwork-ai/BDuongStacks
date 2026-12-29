using BDuong;

static class CameraChecks
{
    // Simulated input time, using exactly 1000 reports/s. No hardware or latency measurement.
    static void Endurance(Layout original)
    {
        var map=Layout.Read(original.Export());
        map.ApplyCfgControls();
        map.PairMouse(true);
        map.Aim=map.Aim with { Camera=CameraMode.Adaptive };
        RunPath(map, 2400, 7200);
        if (original.Items.FirstOrDefault(i => original.CanPairCfgMouse(i.Id)) is not { } pan) return;
        var quick = Layout.Read(original.Export());
        quick.GroupCfgTaps();
        quick.QuickCfgFps(pan.Id, true);
        var saved = new SchemeFile(quick.Export(), "FPS").Read(0).Map;
        if (saved.Export()!=quick.Export() || saved.FireButton!="Mouse2" || saved.Aim.Camera!=CameraMode.Adaptive)
            throw new Exception("Quick CFG round trip");
        var baseline = saved with { Aim = saved.Aim with { UseZone = false, Camera = CameraMode.Classic } };
        foreach (int width in new[]{1920,2340,2400})
        {
            long source=RunPath(baseline,width,180), tuned=RunPath(saved,width,180);
            Console.WriteLine($"PASS · quick CFG {width}x1080 · 180s simulated camera resets {source} -> {tuned}");
        }
        var settings = new Preferences { Options = new() { UseHistory=false } };
        settings.Maps[settings.Selected] = saved;
        var session = new QuickPlay(settings,20d/9).Session;
        ShooterProfile.Apply(settings);
        if(settings.Options.UseHistory || settings.Active.Export()!=session.Active.Export() ||
            settings.Active.Aim!=saved.Aim || settings.Active.Fps.LookHz!=saved.Fps.LookHz ||
            settings.Active.Fps.Feel!=MouseFeel.Custom) throw new Exception("CFG calibration reset");
        Console.WriteLine("PASS · quick and saved CFG match, no history opt-in");
        CheckImportedAxes(saved);
        CheckSplit(saved);
        RunPath(saved,2400,7200);
    }

    // Replay the very same imported map twice: once with a quiet second
    // axis and once with fast reversals. A missing curve must stay neutral.
    static void CheckSplit(Layout saved)
    {
        int comparisons=0, ticks=0;
        double worst=0;
        string before=saved.Export();
        foreach(int width in new[]{1920,2340,2400})
        foreach(int dpi in new[]{800,1600,3200})
        foreach(int rate in new[]{120,240})
        foreach(bool vertical in new[]{false,true})
        foreach(bool first in new[]{false,true})
        {
            var map=saved with {Aim=saved.Aim with { MouseDpi=dpi, SeparateSpeed=true, Boost=.25,
                ResponseX=first ? new(.8,1,1.2) : null, ResponseY=first ? null : new(.8,1,1.2) }};
            double[] Trace(int cross)
            {
                Contact prior=default;
                double distance=0;
                bool moving=false;
                var e=new TouchEngine(map,c=>
                {
                    if (!moving) return;
                    if (c.Action==2)
                    {
                        if(c.Id!=prior.Id) throw new Exception("Mixed camera contact");
                        distance+=vertical?(c.Y-prior.Y)*1080:(c.X-prior.X)*width;
                    }
                    prior=c;
                }) { Aspect=width/1080d };
                e.PreparePlayback();
                foreach(string k in new[]{map.Pad[0],map.Pad[3],"Mouse2","Mouse1"}) e.Key(k,true);
                var held=new FingerView[4];
                if(e.CopyFingers(held)!=3) throw new Exception("Expected stick, ADS and fire before aim");
                var now=new FingerView[4];
                var frames=new LookFrames(rate,1000);
                List<double> trace=[];
                for(int i=0;i<500;i++)
                {
                    if(i is 170 or 330)
                    {
                        e.Key(map.Pad[1],i==170);
                        e.Key(map.Pad[3],i!=170);
                    }
                    int a=dpi/800,b=(i/67%2==0?cross:-cross)*a;
                    frames.AddTimed(vertical?b:a,vertical?a:b,map.Aim,i,dpi,map.Fps.Feel);
                    if(i*rate/1000==(i+1)*rate/1000) continue;
                    moving=true;
                    frames.Flush(e,0,map.Fps.CompactLook);
                    moving=false;
                    if(!e.ScopedCombat || e.Count!=4 || e.CopyFingers(now)!=4 || e.ClippedSweeps!=0 ||
                        held.Take(3).Any(h=>!now.Any(p=>p.Role==h.Role && p.Id==h.Id)))
                        throw new Exception("Interrupted held contact on direction change");
                    ticks++;
                    trace.Add(distance);
                }
                e.Release();
                if(e.Count!=0) throw new Exception("CFG held finger after focus loss");
                return trace.ToArray();
            }
            var direct=Trace(0);
            var diagonal=Trace(8);
            if (direct.Length!=rate/2 || direct[^1]<=0 || direct.Length!=diagonal.Length)
                throw new Exception("Missing split-axis displacement");
            double error=direct.Zip(diagonal,(d,m)=>Math.Abs(m-d)).Max()/direct[^1];
            if (!(error<=.005)) throw new Exception($"Split CFG {dpi} dpi {rate} Hz drift {error:P4}");
            worst=Math.Max(worst,error);
            comparisons++;
        }
        if(saved.Export()!=before) throw new Exception("Split test modified source");
        Console.WriteLine($"PASS · CFG split X/Y · {comparisons} pairs · {ticks} ticks · peak cross-axis drift {worst*100:F4}%");
    }

    // With constant absolute counts per packet, speed and Custom gain after
    // the first packet have a closed form. Compare with emitted integer pixels
    // on EVERY tick so that errors in opposite directions cannot cancel out.
    static void CheckImportedAxes(Layout map)
    {
        double worst=0;
        int runs=0, ticks=0;
        foreach(int width in new[]{1920,2340,2400})
        foreach(int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach(int rate in new[]{120,240})
        {
            int outX=0,outY=0;
            Contact prior=default;
            bool moving=false;
            var engine=new TouchEngine(map,c=>
            {
                if (!moving) return;
                if (c.Action==2)
                {
                    if (prior.Id!=c.Id) throw new Exception("Interrupted CFG stroke");
                    outX+=Contact.Pixel(c.X,width)-Contact.Pixel(prior.X,width);
                    outY+=Contact.Pixel(c.Y,1080)-Contact.Pixel(prior.Y,1080);
                }
                prior=c;
            }) { Aspect=width/1080d, TouchPixels=(width,1080), CoalesceLookPixels=true };
            engine.PreparePlayback();
            foreach(string k in new[]{map.Pad[0],map.Pad[3],"Mouse2","Mouse1"}) engine.Key(k,true);
            moving=true;
            var frames=new LookFrames(rate,hz);
            int count=Math.Max(1,2000/hz), dpi=engine.EffectiveDpi;
            double scale=map.Aim.ReferenceDpi/(double)dpi;
            double gain=map.Aim.Gain(2d*count*hz*scale/120);
            double x=0,y=0;
            var axes=engine.AimAxes();
            for(int i=1;i<=hz*2;i++)
            {
                int dx=(i*9/hz%2==0?2:-2)*count,dy=(i*7/hz%2==0?-1:1)*count;
                frames.AddTimed(dx,dy,map.Aim,i,dpi,map.Fps.Feel);
                double factor=scale*(i==1?1:gain);
                x+=dx*factor*axes.X*width/1920;
                y+=dy*factor*axes.Y;
                if(i*rate/hz==(i-1)*rate/hz)continue;
                frames.Flush(engine,0,map.Fps.CompactLook);
                ticks++;
                worst=Math.Max(worst,Math.Max(Math.Abs(x-outX),Math.Abs(y-outY)));
                if(!(worst<=1.01) || !engine.ScopedCombat || engine.Count!=4 || engine.ClippedSweeps!=0)
                    throw new Exception($"CFG displacement · {width} px · {hz}/{rate} Hz · {i} · {x:F3}/{y:F3} vs {outX}/{outY}");
            }
            moving=false;
            engine.Release();
            runs++;
        }
        Console.WriteLine($"PASS · CFG Custom XY · {runs} runs · {ticks} ticks · worst wire error {worst:F4} px per axis");
    }

    static long RunPath(Layout map, int width, int seconds)
    {
        var active=new HashSet<long>();
        long edges=0;
        var e=new TouchEngine(map,c=>
        {
            if(c.Action==0 ? !active.Add(c.Id) : c.Action==1 ? !active.Remove(c.Id) : !active.Contains(c.Id))
                throw new Exception("Contact lifetime during long replay");
            if(c.Action!=2) edges++;
        }){ Aspect=width/1080d,TouchPixels=(width,1080),CoalesceLookPixels=true };
        e.PreparePlayback();
        var frames=new LookFrames(120,1000);
        for(int second=0;second<seconds;second++)
        {
            e.Key(map.Pad[0],true);e.Key(map.Pad[3],true);
            e.Key("Mouse2",true);e.Key("Mouse1",true);
            var held=active.ToArray();
            if (held.Length != 3) throw new Exception("Missing stick or mouse points");
            for(int t=0;t<1000;t++)
            {
                int stamp=second*1000+t;
                frames.AddTimed((stamp/113%2==0?1:-1)*(t%127==0?100:2),
                    stamp/61%2==0?1:-1,map.Aim,stamp,800,MouseFeel.Custom);
                if(t%250==0)
                {
                    e.Key(map.Pad[1],t%500==0);
                    e.Key(map.Pad[3],t%500!=0);
                }
                if((t+1)*120/1000!=t*120/1000)
                {
                    e.Advance(1000d/120);
                    frames.Flush(e);
                    if(!e.ScopedCombat || active.Count!=4 || !active.Contains(held[0]) ||
                        !active.Contains(held[1]) || !active.Contains(held[2])) throw new Exception("Lost or replaced held finger");
                }
            }
            e.Release();frames.Clear();
            if(e.Moving || active.Count!=0 || e.Count!=0) throw new Exception("Endurance cleanup");
        }
        if (seconds==7200)
            Console.WriteLine($"PASS · simulated 7200 s, 7200000 input reports, 864000 frames, {edges} edges, {e.ClippedSweeps} clipped");
        if (e.ClippedSweeps != 0) throw new Exception("Clipped movement in endurance test");
        return e.CameraResets;
    }

    public static void Replay(Layout original)
    {
        Endurance(original);
        foreach(var mode in new[]{CameraMode.Classic,CameraMode.Competitive,CameraMode.Adaptive})
        {
            var layout=Layout.Read(original.Export());
            layout.ApplyCfgControls();
            layout.Aim=layout.Aim with { Camera=mode };
            layout.PairMouse(true);
            var active=new HashSet<long>();
            var engine=new TouchEngine(layout,c=>
            {
                if(c.Action==0 ? !active.Add(c.Id) : c.Action==1 ? !active.Remove(c.Id) : !active.Contains(c.Id))
                    throw new Exception("Invalid CFG contact lifetime");
            }) { TouchPixels=(2400,1080), Aspect=20d/9, CoalesceLookPixels=true };
            engine.PreparePlayback();
            var raw=new LookFrames(120,1000);
            int cycles=mode==CameraMode.Adaptive ? 80000 : 10000;
            for(int i=0;i<cycles;i++)
            {
                engine.Key(layout.Pad[0],true);engine.Key(layout.Pad[3],true);
                engine.Advance(layout.Fps.ActivationMs + layout.Fps.StartSwipeMs + 1);
                string first = i%4<2 ? "Mouse2" : "Mouse1";
                engine.Key(first,true);engine.Key(first=="Mouse2"?"Mouse1":"Mouse2",true);
                var held=active.ToArray();
                long tick=i*16;
                raw.AddTimed(620,-420,layout.Aim,tick);raw.AddTimed(-160,560,layout.Aim,tick+2);
                raw.Flush(engine);
                engine.Key(layout.Pad[1],true);engine.Key(layout.Pad[3],false);
                if(!engine.ScopedCombat || active.Count!=4) throw new Exception("Lost four-point CFG combat");
                if(held.Length!=3 || !held.All(active.Contains)) throw new Exception("Replaced held CFG contact");
                if(i%3!=0)
                {
                    string lift=i%2==0?"Mouse1":"Mouse2";
                    engine.Key(lift,false);
                    if(active.Count!=3) throw new Exception("Extra release during CFG combat");
                    engine.Key(lift,true);
                    if(active.Count!=4 || !engine.ScopedCombat) throw new Exception("Missed quick repress");
                }
                engine.Release();raw.Clear();
                if(active.Count!=0 || engine.Count!=0 || raw.HasTail) throw new Exception("Stuck CFG contact");
            }
            Console.WriteLine($"PASS · {mode} {cycles} four-contact cycles · {engine.CameraResets} resets · {engine.ClippedSweeps} clipped");
        }
    }
    static void ReversalTravel(Action<bool,string> check)
    {
        foreach (int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach (int rate in new[]{120,240})
        foreach (int sign in new[]{-1,1})
        {
            var map=ShooterProfile.Prepare(new Layout());
            map.Aim=map.Aim.Balanced() with { Camera=CameraMode.Adaptive };
            map.Fps=map.Fps with { Feel=MouseFeel.Raw };
            var frames=new LookFrames(rate,hz);
            var emitted=new List<Contact>();
            var e=new TouchEngine(map,emitted.Add) { Aspect=20d/9, TouchPixels=(2400,1080), CoalesceLookPixels=true };
            e.PreparePlayback();
            foreach (var key in new[]{"W","D","Mouse2","Mouse1"}) e.Key(key,true);
            long[] held=emitted.Select(p=>p.Id).ToArray();
            emitted.Clear();
            int ix=0,iy=0,ox=0,oy=0;
            Contact prior=default;
            bool safe=true;
            for(int i=1;i<=hz*3;i++)
            {
                double t=i/(double)hz;
                int x=(int)Math.Round(sign*(254*Math.Sin(Math.Tau*4*t)+145*t));
                int y=(int)Math.Round(191*Math.Sin(Math.Tau*5*t));
                frames.AddTimed(x-ix,y-iy,map.Aim,i,800,map.Fps.Feel);
                ix=x;iy=y;
                if(i*rate/hz==(i-1)*rate/hz) continue;
                frames.Flush(e);
                foreach(var p in emitted)
                {
                    safe &= !held.Contains(p.Id) && e.CameraArea.Contains(p.X,p.Y);
                    if(p.Action==2)
                    {
                        safe &= p.Id==prior.Id;
                        ox+=Contact.Pixel(p.X,2400)-Contact.Pixel(prior.X,2400);
                        oy+=Contact.Pixel(p.Y,1080)-Contact.Pixel(prior.Y,1080);
                    }
                    prior=p;
                }
                emitted.Clear();
                safe &= Math.Abs(ox-x*1.25)<=1.01 && Math.Abs(oy-y)<=1.01 && e.Count==4;
            }
            check(safe && e.CameraResets>0 && e.ClippedSweeps==0,$"Independent XY travel at every tick {hz}/{rate}/{sign}");
            e.Release();
        }
    }

    public static void Run(Action<bool,string> check)
    {
        ReversalTravel(check);
        var probe = new Layout();
        var low = probe.Trial(125);
        probe.Aim = probe.Aim with { MouseDpi=3200 };
        check(low.SequenceEqual(probe.Trial(8000)), "Timed sweep keeps physical distance across DPI and polling");
        var csv = new InputHealth(null,null,null,120,1,0,1) { CameraResets=37 };
        check(csv.Csv(null,null,null,null).Split(',')[Array.IndexOf(InputHealth.Header.Split(','),"camera_resets")]=="37",
            "Camera reset counter exported in matching column");
        foreach(bool right in new[]{true,false})
        {
            var map=ShooterProfile.Prepare(new Layout());
            map.PairMouse(right);
            map.Shortcuts=new("F8","V",true);
            map.Nodes.Add(new("G",.7,.25,"Free"));
            map=Layout.Read(map.Export());
            check(map.ShouldSuspend("V") && !map.ShouldSuspend("LeftCtrl") && map.Blocked("F8") &&
                !map.ToggleAdsFor(map.FireButton) && map.ToggleAdsFor(right?"Mouse1":"Mouse2"), "ADS role and suspend hotkeys");
            check(!new AimKeys("W","V").Valid(map) && !new AimKeys("G","V").Valid(map) &&
                !new AimKeys("K","K").Valid(map),"No direction, duplicate or tap used for toggles");
            var trail=new List<Contact>();
            var engine=new TouchEngine(map,trail.Add);
            engine.PreparePlayback();
            check(map.Uses("F8") && map.Uses("V") && engine.Uses("F8") && engine.Uses("V"),
                "Editor and cached bindings reserve aim shortcuts");
            try { map.SetLayerKey(1,"F8"); throw new Exception("Camera key stolen by layer"); }
            catch (InvalidDataException) { }
            engine.Key("W",true);engine.Key("Mouse1",true);engine.Key("Mouse2",true);
            engine.Look(.01,.02);
            engine.Key("G",true);
            engine.Look(.14,-.01);
            check(engine.Count==4 && !engine.Looking && trail[^1].Action==2 && trail[^1].X>.7,"Locked free look keeps three fingers");
            engine.Key("G",false);engine.Look(.01,.02);
            check(engine.ScopedCombat && engine.Count==4,"Restored camera after free look");
            engine.Release();
        }
        foreach (var mode in new[]{CameraMode.Classic,CameraMode.Competitive,CameraMode.Adaptive})
        foreach (int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach (int rate in new[]{120,240})
        {
            var m = ShooterProfile.Prepare(new Layout());
            m.Aim = m.Aim with { Camera=mode, MouseDpi=1600, ReferenceDpi=800 };
            m.Fps = m.Fps with { Feel=MouseFeel.Custom };
            var packets = new List<Contact>();
            var e = new TouchEngine(m,packets.Add){TouchPixels=(2400,1080),CoalesceLookPixels=true, Aspect=20d/9};
            e.PreparePlayback();
            foreach (var key in new[]{"W","D","Mouse2","Mouse1"}) e.Key(key,true);
            long[] fingers = packets.Where(p=>p.Action==0).Select(p=>p.Id).ToArray();
            packets.Clear();
            var clock = new LookFrames(rate, hz);
            int count = 0;
            // A chain of one-count corrections and flicks in one second.
            for(int i=0;i<hz;i++)
            {
                int dx = i%13==0 ? 160 : 1;
                count+=dx;
                clock.AddTimed(dx,1,m.Aim,i,1600,MouseFeel.Custom);
                if((i+1)*rate/hz!=i*rate/hz) clock.Flush(e);
            }
            clock.Flush(e);
            var last = new Contact();
            int x=0,y=0;
            bool valid=true;
            foreach (var p in packets)
            {
                valid &= !fingers.Contains(p.Id) && e.CameraArea.Contains(p.X,p.Y);
                if (p.Action==2)
                {
                    x+=Contact.Pixel(p.X,2400)-Contact.Pixel(last.X,2400);
                    y+=Contact.Pixel(p.Y,1080)-Contact.Pixel(last.Y,1080);
                }
                last=p;
            }
            var axes=e.AimAxes();
            check(valid && e.Count==4 && fingers.Length==3 && e.ClippedSweeps==0,"Camera relaunch preserves held contacts");
            check(Math.Abs(x-count*.5*axes.X*2400/1920)<=1.01 && Math.Abs(y-hz*.5*axes.Y)<=1.01,
                $"Pixel travel {mode} {hz}/{rate} counts {x},{y}");
            packets.Clear();
            clock.AddTimed(64,0,m.Aim,hz+1);clock.AddTimed(-64,0,m.Aim,hz+2);
            clock.Flush(e);
            check(packets.Count(c=>c.Action==2)>=2 && !clock.HasTail,"Custom curve keeps flick reversal without drift");
            e.Release();
            check(e.Count==0,"Release after relaunch");
        }
    }
}
