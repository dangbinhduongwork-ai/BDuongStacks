using BDuong;

static class WirelessCombat
{
    internal static void Run(Action<bool,string> check)
    {
        var alternating=new WifiPacing();
        var spare=new PcLoad(32,36,2);
        alternating.Record(new(31,6,39),1);
        alternating.Record(new(31,6,39),32);
        for(int i=0;i<20;i++)
        {
            int drops=i%3==0 ? 3 : 2;
            check(alternating.Observe(new(120-drops,drops),120,spare,33+i)==(i==19),"Mixed loss across two windows");
        }
        for(int i=0;i<12;i++)
        {
            alternating.Observe(new(117,0),120,spare,53+i);
            check(alternating.CleanRecovery(120)==(i==11),"Recover only after sustained clean motion");
        }
        alternating.Observe(new(119,1),120,spare,65);
        check(!alternating.CleanRecovery(120) && alternating.CleanRecovery(90),"No 120 Hz upgrade on fresh drop");
        for(int i=0;i<12;i++) alternating.Observe(new(120,0),120,spare,66+i,writePressure:i==5);
        check(!alternating.CleanRecovery(120),"Do not refill bitrate under input pressure");
        var quiet = new WifiProbeSchedule();
        var auto = new Options { FpsGame=true, Fps=120 }.ForTransport(new Device("10.0.0.5:5555","Sample","device"));
        var hd = new Plan(120,1600,20,"h264",true,true);
        foreach (string scenario in new[] {"loss","clean","once","gpu","cpu","gap","90","stale","missing","unknownGpu","one-frame"})
        {
            var watch = new WifiPacing();
            watch.Record(new(31,5,39),1);
            if (scenario!="once") watch.Record(new(31,6,40),32);
            for(int i=0; i<20; i++)
            {
                int skipped = scenario=="clean" || i%10<2 ? 0 : scenario=="one-frame" ? 1 : 2;
                var load=new PcLoad(scenario=="cpu"?85:30,scenario=="unknownGpu"?null:35,4);
                bool pressure=watch.Observe(new(120-skipped,skipped), scenario=="90"?90:120,
                    scenario=="missing"?null:load, 33+i+(scenario=="gap" && i>12 ? 4 : scenario=="stale" ? 30 : 0),
                    filterBusy:scenario=="gpu");
                check(pressure==(i==19 && scenario=="loss"), "Two-frame Wi-Fi guard · "+scenario);
            }
            if (watch.SmallLoss)
            {
                check(watch.Relief(hd,auto)==hd with { Mbps=19 } &&
                    watch.Relief(hd,auto with { Mbps=20 })==null && watch.Relief(hd with { Mbps=14 },auto)==null,
                    "Small loss reduces only Auto bitrate by one Mbps with a floor");
                check(!watch.Observe(new(120,0),120,new(22,33,3),53) && !watch.SmallLoss,"Fresh frames clear the request");
            }
        }
        check(!quiet.CanStart(0, false, 11, 41) && !quiet.CanStart(100, true, 11, 42) &&
            !quiet.CanStart(3099, true, 11, 42) && quiet.CanStart(3100, true, 11, 42),
            "F1 at rest needs one three-second interval after the last active tick");
        check(!quiet.CanStart(3101, true, 11, 43) && !quiet.CanStart(6100, true, 11, 43) &&
            quiet.CanStart(6101, true, 11, 43), "Subpixel motion without socket traffic restarts the interval");
        var schedule = new WifiProbeSchedule();
        check(!schedule.CanStart(0, true, 0) && !schedule.CanStart(3000, true, 1) &&
              !schedule.CanStart(5999, true, 1) && schedule.CanStart(6000, true, 1),
              "A tap between polls restarts Wi-Fi quiet time");
        schedule.Begin();
        check(!schedule.CanStart(6050, false, 1) && !schedule.CanStart(12000, true, 2), "No overlapping probe");
        schedule.Finish(12000, true);
        check(!schedule.CanStart(17000, true, 2) && !schedule.CanStart(41999, true, 2) &&
              schedule.CanStart(42000, true, 2), "Cancellation cannot trigger a five-second Wi-Fi retry");
        schedule.Begin();
        schedule.Finish(44000, false);
        check(!schedule.CanStart(45000, true, 2) && !schedule.CanStart(73999, false, 2) &&
              !schedule.CanStart(74000, true, 2) && schedule.CanStart(77000, true, 2) &&
              schedule is { Starts: 2, Interrupted: 1 }, "Refocus requires a new quiet window");
        var key=MouseSetup.From(ShooterProfile.Prepare(new Layout()));
        var trial=new WifiAim();
        var clear=new Latency(150,.15,.4){ P99=.7 };
        InputHealth Report(int hz,int block,double p95) =>
            new(clear,clear,new Latency(150,2,p95){P99=p95+1},hz,1,0,120*block)
            { Setup=key,PacketHz=1000,DispatchHz=hz,ScopedWindow=new(120,1,p95){P99=p95+1},ScopedSamples=120*block };
        Sample video=new(119,0);
        var samples=new TimingWindow();
        for(int i=0;i<400;i++) samples.Observe(i);
        samples.Observe(double.NaN);
        check(samples.Snapshot(out long total)?.Count==256 && total==400 &&
            samples.Snapshot(out long repeat)!=null && repeat==400,"Bound scoped history while counting new samples");
        samples.Reset();
        check(samples.Snapshot(out total)==null && total==0,"Reset samples across mouse rates");
        var duplicate=new WifiAim();
        duplicate.Select(key,120,120);
        var one=Report(120,1,8);
        for(int n=1;n<=8;n++) duplicate.Observe(one with { Frames=n*120 },video,34,clear,false);
        check(duplicate.Select(key,120,120)==120,"Never promote based on a cached latency snapshot");
        check(trial.Select(key,120,120)==120,"Begin wireless observation at baseline");
        for(int n=1;n<=2;n++) trial.Observe(Report(120,n,8),video,35,clear,false);
        check(trial.Select(key,120,120)==120,"Two windows cannot promote the mouse");
        trial.Observe(Report(120,3,8),video,35,clear,false);
        check(trial.Select(key,120,120)==240,"Promote after three active windows on relock");
        for(int n=1;n<=3;n++) check(!trial.Observe(Report(240,n,4),video,35,clear,false),"Retain faster stable path");
        check(trial.Select(key,120,120)==240 && trial.Observe(Report(240,4,4),video,35,clear,true) &&
            trial.Select(key,120,120)==120,"Veto accelerated path when congested");
        for(int n=1;n<=5;n++) trial.Observe(Report(120,n,7),video,33,clear,false);
        check(trial.Select(key,120,120)==120 && trial.Select(key,90,90)==90,"Rejected path stays inert");
        foreach(var blocked in new[]{0,1,2,3,4,5})
        {
            trial.Reset();
            trial.Select(key,120,120);
            for(int i=1;i<=4;i++) trial.Observe(Report(120,i,8) with {PacketHz=blocked==0?125:1000},
                blocked==1?new(107,9):video,blocked==2?42:35,blocked==3?null:clear,blocked==4);
            check(trial.Select(blocked==5 ? key with { Dpi=3200 } : key,120,120)==120,
                "No 240 Hz on missing evidence, heat, low packet rate, pressure or setup change");
        }
        foreach(var bad in new[]{0,1,2,3,4,5,6,7})
        {
            trial.Reset();
            trial.Select(key,120,120);
            for(int n=1;n<=3;n++)
            {
                var report=Report(120,n,8);
                trial.Observe(bad switch {
                    0=>report with {ScopedWindow=null}, 1=>report with {ScopedSamples=101},
                    2=>report with {ScopedWindow=new(105,1,7){P99=5}}, _=>report },
                    bad==3 ? new Sample(118,1) : video,35,clear,false);
            }
            if(bad==4) trial.Observe(Report(120,3,8),video,35,clear,true);
            if(bad>=5)
            {
                check(trial.Select(key,120,120)==240,"Start bounded Wi-Fi trial");
                for(int n=1;n<=3;n++) trial.Observe(Report(240,n,4) with {ScopedWindow=bad switch {
                    5=>null,6=>new(101,1,7){P99=9.1},_=>new(101,1,8.1){P99=9} }},video,35,clear,false);
            }
            check(trial.Select(key,120,120)==120,"No stale scoped, elevated p95/p99, dropped frames or pressure at relock");
        }
        foreach (bool fresh in new[] { false, true })
        foreach (bool tailOnly in new[] { false, true })
        {
            trial.Reset();
            trial.Select(key,120,120);
            for (int n=1;n<=3;n++) trial.Observe(Report(120,n,6),video,35,clear,false);
            check(trial.Select(key,120,120)==240,"Wi-Fi trial for ordinary motion");
            for (int n=1;n<=3;n++) trial.Observe(Report(240,n,3),video,35,clear,false);
            for (int n=4;n<=33;n++)
                check(!trial.Observe(Report(240,n,3) with { ScopedSamples=360, ScopedWindow=null },
                    video,35,clear,false),"Stable unscoped motion keeps the approved rate");
            check(trial.Select(key,120,120)==240,"No rejection just because ADS stopped");
            var slow=Report(240,34,3) with { ScopedSamples=fresh ? 480 : 360,
                RawToWrite=new(150,2,tailOnly ? 3 : 5.6){ P99=tailOnly ? 8 : 7 } };
            check(trial.Observe(slow,video,35,clear,false) && trial.Select(key,120,120)==120,
                "Regressed p95 or p99 vetoes 240 Hz at relock even without new scoped samples");
        }
        var delays=new[]{2d,4,4.2,6,8,12,16.7,24,33,50,80,100};
        Contact[] grid=[new(1,2,.6,.5),new(1,2,.6002,.5),new(1,2,.602,.5),
            new(1,2,.6021,.5),new(1,2,.6,.5)];
        var sampleGrid=grid.ToArray();
        check(MovePressure.UniqueWifi(sampleGrid,1000,500)==3 && sampleGrid[0]==grid[0] &&
            sampleGrid[1]==grid[2] && sampleGrid[2]==grid[4],"Remove duplicate phone pixels, retain reversal");
        foreach(var edge in new[]{new Contact(1,1,.6,.5),new(1,0,.6,.5),new(2,2,.6,.5)})
        {
            var mixed=grid.ToArray();
            mixed[3]=edge;
            check(MovePressure.UniqueWifi(mixed,1000,500)==mixed.Length && mixed[1]==grid[1] && mixed[3]==edge,
                "Never simplify a mixed Wi-Fi packet");
        }
        check(MovePressure.UniqueWifi(grid,12000,6000)==5,"The Android touch grid determines equivalence");
        Contact[] lastPixel = [grid[0],grid[2],grid[3]];
        check(MovePressure.UniqueWifi(lastPixel,1000,500)==2 && lastPixel[0]==grid[0] && lastPixel[1]==grid[3],
            "Keep the last timestamped endpoint when a trailing run repeats a pixel");
        Contact[] allSame = [grid[0],grid[1],grid[1],grid[1]];
        check(MovePressure.UniqueWifi(allSame,1000,500)==2 && allSame[0]==grid[0] && allSame[1]==grid[1],
            "A whole run at one pixel still preserves its two boundaries");
        var moves=new Contact[13];
        for(int i=0;i<432000;i++)
        {
            double age=delays[i%delays.Length];
            for(int j=0;j<13;j++) moves[j]=new(7,2,.6+(j<=6?j:12-j)*.001,.22);
            if(MovePressure.CanJoin(moves,1,0,age,true)!=(age>=1000d/240) ||
                MovePressure.CanJoin(moves,1,2,age,true)) throw new Exception("Unsafe shot boundary");
            int n=age>=8 ? MovePressure.Reduce(moves,12,age,2400,1080,true) : MovePressure.ScopedWifi(moves,1,age,true);
            if(moves[n-1].X!=.6 || !moves.AsSpan(0,n).Contains(new Contact(7,2,.6+6*.001,.22)))
                throw new Exception("Missing final point or reversal");
            moves[1]=new(7,1,.6,.22);
            if(MovePressure.CanJoin(moves,1,0,age,true)) throw new Exception("Release was joined");
        }
        check(true,"432000 simulated Wi-Fi motion groups across 2 to 100 ms backlog");
    }
}
