using BDuong;

static class FineAimChecks
{
    public static void Run(Action<bool,string> check)
    {
        static double Stroke(int dpi,int packets,int rate,bool vertical,bool reverse)
        {
            Layout map=new();
            map.Aim=map.Aim with { MouseDpi=dpi };
            map.Fps=map.Fps with { Feel=MouseFeel.Fine };
            double moved=0;
            Contact last=default;
            var engine=new TouchEngine(map,c=>{
                if(c.Action==2 && last.Id==c.Id) moved+=vertical?(c.Y-last.Y)*1080:(c.X-last.X)*1920;
                last=c;
            });
            LookFrames frames=new(rate,1000000);
            for(int j=0;j<(reverse?2:1);j++)
            for(int i=1;i<=packets;i++)
            {
                int delta=(dpi/10*i/packets-dpi/10*(i-1)/packets)*(j==0?1:-1);
                frames.AddTimed(vertical?0:delta,vertical?delta:0,map.Aim,(j*packets+i)*10000L/packets,dpi,MouseFeel.Fine);
                if(i%3==0 || i==packets)frames.Flush(engine,map.Fps.Filter());
            }
            if(frames.HasTail)throw new Exception("Fine adds motion after stop");
            engine.Release();
            return moved;
        }
        foreach(int dpi in new[]{400,800,1600,3200,16000})
        foreach(int count in new[]{1,5,25,80})
        foreach(bool vertical in new[]{false,true})
        foreach(int hz in new[]{120,240})
        {
            double expected=80-.135*800/25.4;
            check(Math.Abs(Stroke(dpi,count,hz,vertical,false)-expected)<1e-7 &&
                  Math.Abs(Stroke(dpi,count,hz,vertical,true))<1e-7,"Fine distance and full reversal across DPI and packet boundaries");
        }
        static double Sweep(int jitter,bool marked,bool vertical,int pause=0)
        {
            var map=new Layout();
            map.Fps=map.Fps with { Feel=MouseFeel.Fine };
            double moved=0;
            Contact last=default;
            var engine=new TouchEngine(map,c=>{
                if(c.Action==2 && last.Id==c.Id) moved+=vertical?(c.Y-last.Y)*1080:(c.X-last.X)*1920;
                last=c;
            });
            var frames=new LookFrames(120,1_000_000);
            for(int i=0;i<=120;i++)
            {
                long t=10_000+i*8000-(i%2)*jitter+(i>=60?pause:0);
                frames.AddTimed(vertical?0:1,vertical?1:0,map.Aim,t,800,MouseFeel.Fine,marked?1:0);
                frames.Flush(engine);
            }
            engine.Release();
            return moved;
        }
        foreach(bool marked in new[]{true,false})
        foreach(bool y in new[]{true,false})
        {
            double steady=Sweep(0,marked,y);
            foreach(int jitter in new[]{830,840,1000,1500,2000})
                check(steady>0 && Math.Abs(steady-Sweep(jitter,marked,y))<1e-7,"125 Hz Fine keeps stroke across jitter");
            check(Sweep(1000,marked,y,20000)<steady-1,"Fine still restarts on a real pause");
        }
        foreach (int width in new[]{960,1280,1600,1920,2560})
        foreach (bool reversed in new[]{true,false})
        {
            var map=ShooterProfile.Prepare(new Layout());
            map.PairMouse(!reversed);
            var packets=new List<Contact>();
            var engine=new TouchEngine(map,packets.Add) { CoalesceLookPixels=true, TouchPixels=(width,720) };
            engine.PreparePlayback();
            foreach(var key in new[]{"W","D","Mouse2","Mouse1"}) engine.Key(key,true);
            int start=packets.Count;
            for(int i=0;i<200;i++) engine.Look((i<100?1d:-1d)/width/32,0,120,true);
            var camera=packets.Skip(start).ToArray();
            check(engine.ScopedCombat && engine.Count==4 && camera.Length is >3 and <25 &&
                camera[0].Action==0 && camera.Skip(1).All(c=>c.Id==camera[0].Id && c.Action==2) &&
                Math.Abs(Contact.Pixel(camera[0].X,width)-Contact.Pixel(camera[^1].X,width))<=1,
                "Subpixel travel is retained while identical camera packets are suppressed");
            engine.Release();
            check(packets.TakeLast(4).All(c=>c.Action==1) && packets.TakeLast(4).Select(c=>c.Id).Distinct().Count()==4,
                "Subpixel coalescing never suppresses releases");
        }
        foreach (int dpi in new[]{400,800,1600,3200,16000})
        foreach (int hz in new[]{125,250,500,1000,2000,4000,8000})
        foreach (int tick in new[]{120,240})
        {
            var map=ShooterProfile.Prepare(new Layout());
            map.Aim=map.Aim with { MouseDpi=dpi };
            map.SensitivityX=1;
            map.Fps=map.Fps with { Feel=MouseFeel.Smooth, RightScale=.5, ScopedFireScale=.8, AdsMs=250, FireMs=100 };
            var trial=AimTrial.Run(map,16d/9,AimPattern.Horizontal,hz,120,tick,25.4,true);
            check(trial.Fingers==4 && Math.Abs(trial.Output[^1].X-map.Aim.ReferenceDpi*.4)<.001,
                "Physical stroke after ADS/fire ramp is independent of DPI, polling and flush rate");
        }
        var layout=new Layout { Aim=new(.6,.4,.66,.6,true,.63,.5) };
        var fine=MousePreset.From(layout) with { Feel=MouseFeel.Fine };
        var high=fine with { Aim=fine.Aim with { MouseDpi=1600 } };
        foreach(int degrees in new[]{90,180,360})
        {
            double cm=degrees/360d*20;
            var fit=Calibration.Turn(fine,fine,cm*1.02,30,false,degrees,cm*.98,cm);
            check(fit!=null && Math.Abs(fit.X-(cm*10-.135)*(360/degrees)/(300-.135))<1e-10 &&
                fit.Y==fine.Y,"Integrate partial Fine stroke only once, median of three");
        }
        check(Calibration.Turn(fine,fine,5,30,false,90,4.5,6)==null &&
            Calibration.Turn(fine,fine,5,30,true,90,null,5)==null &&
            Calibration.Turn(fine,fine,5,30,true,45)==null,"Reject unstable, incomplete and unknown-angle trials");
        double ratio=(2-.135)/(1-.135);
        check(Math.Abs(Calibration.Vertical(fine,high,.1,.1)!.Value-ratio)<1e-9 &&
            Math.Abs(CombatCalibration.Fit(fine,high,AimState.Ads,false,.1,.1,.1,.1)!.Right-ratio)<1e-9,
            "Fine calibration fits the actual short stroke, including changed physical DPI");
        check(Math.Abs(Calibration.Rescale(fine,fine,2,1,true)!.X-(20-.135)/(10-.135))<1e-9,
            "Fine single stroke calibration follows the same integral as playback");
        layout.Fps=layout.Fps with { Feel=MouseFeel.Competitive };
        var active=new TouchEngine(layout,_=>{});
        var fast=new LookFrames(120,1000);
        fast.AddTimed(1800,0,layout.Aim,1,800,MouseFeel.Competitive);
        fast.AddTimed(-5,0,layout.Aim,2,800,MouseFeel.Competitive);
        fast.Flush(active);
        check(active.CameraResets>0 && active.ClippedSweeps==0,"Short correction leaves enough travel for long flick in narrow region");
        // A long flick followed by seven tiny corrections must still fit
        // within 32 MOVE packets. Each short leg only needs one.
        foreach (var vertical in new[] { true, false })
        foreach (var sign in new[] { -1, 1 })
        foreach (int dpi in new[] {400,800,3200})
        {
            var map = new Layout { Aim = new(.6,.4,.66,.5,true,.63,.45) { MouseDpi=dpi } };
            map.Fps = map.Fps with { Feel=MouseFeel.Raw };
            var packets = new List<Contact>();
            var engine = new TouchEngine(map,packets.Add);
            var frame = new LookFrames(120,8000);
            int stamp=0;
            foreach(int delta in new[] {1800,-6,6,-6,6,-6,6,-6})
            {
                int d = sign*delta*dpi/800;
                frame.AddTimed(vertical?0:d,vertical?d:0,map.Aim,++stamp,dpi,MouseFeel.Raw);
            }
            frame.Flush(engine);
            double moved=0;
            for(int i=1;i<packets.Count;i++)
                if (packets[i].Action==2)
                    moved+=vertical?(packets[i].Y-packets[i-1].Y)*1080:(packets[i].X-packets[i-1].X)*1920;
            check(engine.ClippedSweeps==0 && packets.Count(c=>c.Action==2)<=32 &&
                Math.Abs(moved-sign*1794)<1e-6, "Bounded turn batch preserves travel, both signs and axes");
            engine.Release();
        }
        foreach(int rate in new[]{120,240})
        foreach(int polling in new[]{125,500,1000,2000,4000,8000})
        foreach(bool rightFire in new[]{true,false})
        {
            var paired=ShooterProfile.Prepare(new Layout());
            paired.PairMouse(rightFire);
            paired.Fps=paired.Fps with { Feel=MouseFeel.Fine, MatchAspect=true };
            foreach(var pattern in new[]{AimPattern.Micro,AimPattern.Flick,AimPattern.Reversal})
                check(AimTrial.Run(paired,20d/9,pattern,polling,120,rate) is { Fingers:4,Clipped:0 },
                    "Four independent contacts through fine adjustment, reversal and flick");
        }
    }
}
