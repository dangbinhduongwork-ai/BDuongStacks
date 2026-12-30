using BDuong;

static class ConnectionChecks
{
    internal static void Run(Action<bool, string> check)
    {
        const string id = @"USB\VID_04E8&PID_1234&MI_03";
        const string compatible = @"USB\Class_ff&SubClass_42&Prot_01";
        var empty = new UsbEvidence();
        LinkIssue Identify(UsbEvidence evidence) => ConnectionPolicy.Diagnose(null, evidence, false);
        var media = empty.Include(id, "USB\\MS_COMP_MTP", "WPD", "WUDFWpdMtp", 28);
        check(Identify(media) == LinkIssue.MediaOnly && media.Brand == PhoneBrand.Samsung, "MTP error alone does not prove missing ADB driver");
        check(Identify(empty.Include(id, "printer", "USB", "WinUSB", 28)) == LinkIssue.NoUsb, "unrelated USB error ignored");
        check(Identify(empty.Include(@"USB\VID_05AC", "MTP", "WPD", "", 0)) == LinkIssue.NoUsb, "ignore Apple WPD");
        check(Identify(UsbEvidence.Unknown) == LinkIssue.UsbUnknown, "inventory failure distinct from absent phone");
        foreach (var (code, issue) in new[] { (0, LinkIssue.UsbNoAdb), (28, LinkIssue.DriverMissing),
            (22, LinkIssue.DriverDisabled), (10, LinkIssue.DriverFault) })
            check(Identify(media.Include(id, "first\0" + compatible, "", "", code)) == issue, "ADB class and problem " + code);
        check(media.Include(@"USB\VID_2717", compatible, "", "", 0).Brand == PhoneBrand.Generic, "avoid guessing across brands");
        foreach (var brand in Enum.GetValues<PhoneBrand>())
            check(ConnectionPolicy.BrandSteps(brand).Contains("7 lần"), "brand steps " + brand);

        var usb = new Device("sensitive-id", "private name", "device");
        var wifi = new Device("10.0.0.5:5555", "private name", "device");
        var pacing = new WifiPacing();
        var slow = new Latency(31, 5, 24);
        pacing.Record(slow, 4);
        for (int i = 5; i <= 34; i++)
            check(!pacing.Observe(new(100, 10), 120, null, i), "one Wi-Fi spike cannot reduce the plan");
        check(pacing.Confirming(34, null) && !pacing.Confirming(45, null) && !pacing.Confirming(34, new(90, 30, 1)),
            "allow second probe without hiding sustained host pressure");
        pacing.Record(slow, 36);
        check(pacing.Persistent(36) && !pacing.Observe(new(120, 0), 120, null, 36), "high jitter without drops");
        for (int i = 37; i <= 41; i++)
            check(!pacing.Observe(new(100, 10), 120, new(85, 10, 1), i), "host pressure independent");
        for (int i = 42; i <= 46; i++)
            check(pacing.Observe(new(100, 10), 120, null, i) == (i == 46), "fresh wireless pressure and sustained drops");
        check(!pacing.Persistent(82) && !pacing.Observe(new(90, 30), 120, null, 82), "no stale decisions");
        pacing.Record(new(12, 1, 100), 85);
        check(pacing.Last == null, "incomplete echo discarded");
        var defaults = new Options().ForTransport(wifi);
        var burstPlan=new Plan(120,1600,20,"h264",true,true);
        TailStats?[] stages=new TailStats?[Enum.GetValues<InputPath>().Length];
        var live=new SessionStats(stages);
        check(SessionStats.FourTouches(new SessionStats([new(100,1,2,3)]),120)=="",
            "Ignore earlier session layouts without scoped stage data");
        stages[(int)InputPath.ScopedMotion]=new(29,11,12,14);
        check(SessionStats.FourTouches(live,120)=="" && SessionStats.FourTouches(null,120)=="","No premature four-finger report");
        stages[(int)InputPath.ScopedMotion]=new(110,11,12,14);
        stages[(int)InputPath.ScopedQueue]=new(60,1,null,2);
        check(SessionStats.FourTouches(live,120).Contains("vượt một nhịp") &&
            SessionStats.FourTouches(live,120).Contains("ghi —") && !SessionStats.FourTouches(live,60).Contains("vượt"),
            "Compare PC total to actual period without summing percentiles");
        stages[(int)InputPath.ScopedMotion]=new(220,4,18,22);
        stages[(int)InputPath.ScopedWrite]=new(200,.1,4,7);
        check(SessionStats.FourTouches(live,120).Contains("thời gian ghi") &&
            SessionStats.FourTouches(live,120).Contains("chờ —"),"No p95 fallback for missing stage tail");
        stages[(int)InputPath.ScopedQueue]=new(200,.2,5,7);
        check(SessionStats.FourTouches(live,120).Contains("p99 vượt hai nhịp") &&
            SessionStats.FourTouches(live,120).Contains("hàng đợi PC") &&
            !SessionStats.FourTouches(live,60).Contains("p99 vượt"),"Rare aim stalls behind a good p95");
        foreach(string kind in new[]{"ok","late","first","idle","gap","probe","hot","gpu","90","unknown","recovered"})
        {
            var mild=new WifiPacing();
            if(kind!="probe") mild.Record(slow,1);
            mild.Record(slow,33);
            for(int i=0;i<16;i++)
            {
                bool lost=i%2==1 && (kind!="first" || i<8) && (kind!="late" || i>=8) && (kind!="recovered" || i!=15);
                Sample sample=kind=="idle" && i==7 ? new(1,0) : lost?new(117,3):new(120,0);
                bool pressure=mild.Observe(sample,kind=="90"?90:120,
                    kind=="unknown"?null:new(kind=="hot"?90:20,30,2),
                    34+i+(kind=="gap" && i>=8?4:0),false,kind=="gpu");
                check(pressure==(kind=="ok" && i==15) && mild.Intermittent==pressure,
                    "Separated mild loss in two windows · "+kind);
            }
            if(kind=="ok")
            {
                check(mild.Relief(burstPlan,defaults)==burstPlan with {Mbps=18},"Repeated mild dips change bitrate only");
                check(!mild.Observe(new(120,0),120,new(20,20,2),50) && !mild.Intermittent,
                    "No deferred action after a clean frame");
            }
        }
        foreach(string variant in new[]{"ok","one","gap","clock","host","unknown","idle","clean","stale","cap"})
        {
            var mildWatch=new WifiPacing();
            if(variant!="one")mildWatch.Record(slow,1);
            mildWatch.Record(slow,33);
            for(int i=0;i<12;i++)
            {
                int cap=variant=="cap"?90:120;
                Sample frame=i==7 && variant=="idle"?new(2,1):i==9 && variant=="clean"?new(120,0):new(117,3);
                double at=variant=="clock" && i==3?31:34+i+(variant=="gap" && i>4?5:variant=="stale"?42:0);
                bool hit=mildWatch.Observe(frame,cap,variant=="unknown"?null:new(variant=="host"?90:30,15,1),at);
                check(hit==(variant=="ok" && i==11),"Transient Wi-Fi loss must not change the stream "+variant);
            }
            if(variant!="ok")continue;
            check(mildWatch.Sustained && mildWatch.Relief(burstPlan,defaults)==burstPlan with {Mbps=18} &&
                mildWatch.Relief(burstPlan,defaults with {Size=1600})==null &&
                mildWatch.Relief(burstPlan,defaults.ForTransport(usb))==null,"Gentle Auto bitrate step only");
            mildWatch.Observe(new(120,0),120,new(30,20,1),46);
            check(!mildWatch.Sustained,"No stale change after recovery");
        }
        foreach(var veto in new[]{"none","host","idle","gap","expired","one","recovered"})
        {
            var bursts=new WifiPacing();
            if(veto!="one")bursts.Record(slow,1);
            bursts.Record(slow,33);
            bool action=false;
            for(int i=0;i<10;i++)
            {
                Sample f=i%3==1 || (i==9 && veto=="recovered") ? new(120,0) : new(107,10);
                if(veto=="idle" && i==4) f=new(3,1);
                action=bursts.Observe(f,120,veto=="host" && i==4?new(82,40,1):null,
                    34+i+(veto=="expired"?50:veto=="gap" && i>=4?3:0));
                if(i<9 && action) throw new Exception("short burst history");
            }
            check(action==(veto=="none") && bursts.Recurring==action,"Intermittent loss guard "+veto);
            if(!action)continue;
            check(bursts.Relief(burstPlan,defaults)==burstPlan with { Mbps=16 } &&
                bursts.Relief(burstPlan,defaults with { Mbps=20 })==null &&
                bursts.Relief(burstPlan,defaults.ForTransport(usb))==null &&
                bursts.Relief(burstPlan with { Mbps=14 },defaults)==null,"Only Auto bitrate on recurring loss");
            bursts.Reset();
            check(!bursts.Recurring,"No stale bursts across rotations");
        }
        var full = Enumerable.Repeat(new Sample(115, 1), 60).ToArray();
        static long[] Marks(double seconds) => Enumerable.Range(0,61)
            .Select(i=>1+(long)(i*seconds*System.Diagnostics.Stopwatch.Frequency)).ToArray();
        var marks = Marks(1);
        var stats = LinkComparison.Video(full, 34, 36,marks);
        foreach (double gap in new[] { .1, .8, 1.2, 2, 6 })
            check(LinkComparison.Video(full,34,36,Marks(gap))==null,"Reject wrong duration "+gap);
        var distorted=Marks(1);
        distorted[25]=distorted[24];
        check(!LinkComparison.TimedWindow(distorted),"Reject bunched logs even if total length matches");
        check(LinkComparison.Video(Enumerable.Repeat(new Sample(0,120),60).ToArray(),34,36,marks)==null &&
            LinkComparison.Video([..full[..47],..Enumerable.Repeat(new Sample(19,101),13)],34,36,marks)==null &&
            LinkComparison.Video([..full[..48],..Enumerable.Repeat(new Sample(19,101),12)],34,36,marks)!=null,
            "Only rendered frames count towards the 48 moving seconds");
        check(stats is { P10Fps: 115, DeltaC: 2 } && LinkComparison.Video(full[..59], 35, 36,marks) == null &&
            LinkComparison.Video(Enumerable.Repeat(new Sample(1, 0), 60).ToArray(), 35, 36,marks) == null, "60 moving samples only");
        check(LinkComparison.Fresh(slow, 45) == slow && LinkComparison.Fresh(slow, 46) == null &&
            LinkComparison.Fresh(slow with { Count = 3 }, 1) == null, "fresh echo for comparison");
        var usbTest = new LinkComparison("comparison", false, new(120, 1600, 20, "h264", true, true), "1600x720",
            new(true, 8), "software", "SDL", 144, stats!, 35, new(31, 3, 4), MouseSetup.From(new Layout()),
            new(100, 7, 10, 12), new(15, 20, 2), 120) { AndroidHz=120, Monitor=1, Captured=DateTimeOffset.UtcNow };
        var wifiTest = usbTest with { Wireless = true, Temp = 37, Echo = slow, Scoped = new(31, 8, null, 11) };
        string summary = LinkComparison.Compare(usbTest, wifiTest);
        var filter = new FilterState("gpu","decoder",1,720,60,false,true,true,1,2,3,0);
        var withGpu = usbTest with { Monitor=1, Filter=filter, Mode=usbTest.Mode with { Sharp=true } };
        var other = withGpu with { Wireless=true };
        check(LinkComparison.Compare(withGpu,other).Contains("B trừ A"), "Same monitor and filter");
        var sameOutput = withGpu with { Filter=filter with {NativeSize=false} };
        check(!LinkComparison.Compare(withGpu,sameOutput).Contains("B trừ A") &&
            LinkComparison.Compare(withGpu,sameOutput with { Wireless=true }).Contains("B trừ A") &&
            LinkComparison.Compare(withGpu,withGpu with { Filter=filter with {NativeSize=false,Status=2} }).Contains("B trừ A"),
            "Distinguish actual scaling from a no-op native-size preference");
        foreach (bool wireless in new[] { true,false })
        {
            var native = withGpu with { Wireless=wireless, Filter=filter with { Strength=0,Status=3 } };
            var lite = withGpu with { Wireless=wireless, Filter=filter with { Lite=true } };
            check(LinkComparison.Compare(native,lite).Contains("Bộ lọc GPU · B trừ A") &&
                LinkComparison.Compare(native,lite).Contains("p99") &&
                !LinkComparison.Compare(native,lite with { Filter=filter with { Viewport=1080 } }).Contains("B trừ A") &&
                !LinkComparison.Compare(native,lite with { Filter=filter with { Adapter="different" } }).Contains("B trừ A"),
                "Same transport accepts a controlled filter change and rejects a device or viewport change");
        }
        var headroom = new StreamHealth(30,108,100,1,.8,0);
        RecoveryChecks.Run(check);
        check(headroom.RoomToRaise(120,null,null) && !headroom.RoomToRaise(120,new(30,1,5),null) &&
            !headroom.RoomToRaise(120,null,new(30,1,3)) && !(headroom with { P10=107 }).RoomToRaise(120,null,null) &&
            !(headroom with { LongestBurst=2 }).RoomToRaise(120,null,null) &&
            !(headroom with { Loss=1 }).RoomToRaise(120,null,null),"Check p10, loss bursts and input before a recovery");
        foreach (var modified in new[] { other with { Monitor=2 },other with { Filter=filter with { Lite=true } },
                     other with { Filter=filter with { Grade2=4 } },other with { Filter=filter with { Strength=20 } },
                     other with { Filter=filter with { Adapter="other" } },other with { Filter=null } })
            check(!LinkComparison.Compare(withGpu, modified).Contains("B trừ A"), "Check effective filter and monitor");
        check(!(filter with { Status=3 }).Ready && !(filter with { Split=50 }).Ready &&
            (filter with { Status=3, Strength=0 }).Ready,"Exclude split and transition states");
        check(LinkComparison.Compare(wifiTest with { Captured=usbTest.Captured.AddMinutes(20) },usbTest).Contains("B trừ A"),
            "A/B works in reverse order at twenty minutes");
        foreach (var invalid in new[]{ usbTest, wifiTest with { AndroidHz=0 }, wifiTest with { AndroidHz=90 },
            wifiTest with { Temp=0 }, wifiTest with { Temp=double.NaN }, wifiTest with { LowestTemp=31 },
            wifiTest with { HighestTemp=39 }, wifiTest with { Monitor=0 },
            wifiTest with { Captured=default }, wifiTest with { Captured=usbTest.Captured.AddSeconds(-1201) } })
            check(!LinkComparison.Compare(usbTest,invalid).Contains("B trừ A"),"No cross-link claim with incompatible evidence");
        check(summary.Contains("ADB") && summary.Contains("lia 4 ngón") && !usbTest.Summary().Contains("comparison"),
            "manual A/B contains transport and combat readings only");
        foreach (var mismatched in new[] { wifiTest with { Match = "other" }, wifiTest with { Temp = 40 },
            wifiTest with { DisplayHz = 60 }, wifiTest with { Plan = wifiTest.Plan with { Mbps = 30 } },
            wifiTest with { Mode = new(false, 0) }, wifiTest with { Renderer = "d3d" }, wifiTest with { Decoder = "hw" } })
            check(!LinkComparison.Compare(usbTest, mismatched).Contains("B trừ A"), "no comparison across devices, apps, plans or heat");
        check(!LinkComparison.Compare(usbTest, wifiTest with { Setup = null }).Contains("lia 4 ngón") &&
            !LinkComparison.Compare(usbTest, wifiTest with { Rate = 90 }).Contains("lia 4 ngón") &&
            !LinkComparison.Compare(usbTest, wifiTest with { Scoped = new(29, 8, null, 11) }).Contains("lia 4 ngón"), "guard combat deltas");
        check(LatencyAdvice.Evaluate(null, null, null, null, null, null, new(25, 90, 70, 2, 4, 0), 36, false, true).Code == "wifi",
            "wireless advice after two poor probes and dropped frames");
        var high = new Plan(120, 1600, 20, "h265", true, true);
        var fixed120 = defaults with { Fps = 120, Size = 1600 };
        var now = DateTimeOffset.UtcNow;
        var panel = new Phone(34, 1080, 2400, 120, 8192, 35);
        var quick = new Latency(31, 2, 3);
        var watch = new WifiWatch();
        var stale = new WifiWatch();
        var queued = new Latency(64,1,4);
        var stressedStream=new StreamHealth(14,90,60,4,8,0);
        check(!WifiSignals.Header(new(31,4,10),46,400).Contains("RTT") &&
            WifiSignals.Header(new(31,4,10),4,null).Contains("RTT"),"Expire RTT on header");
        check(WifiSignals.Explain(stressedStream,120,44,null,true,true,2000).StartsWith("Pin") &&
            WifiSignals.Explain(stressedStream,120,33,null,true,true,2000).Contains("shader") &&
            WifiSignals.Explain(stressedStream,120,33,new(90,20,1),true,true,40).Contains("PC") &&
            WifiSignals.Explain(stressedStream,120,33,null,false,true,null).Contains("bitrate"),
            "Heat and host pressure outrank transport suspicion");
        check(!Enumerable.Range(1,6).Any(i=>stale.Add(new(64,.1,.3),queued,new(100,10),null,i)),
            "New fast writes cannot keep stale queue pressure alive");
        check(Enumerable.Range(7,3).Count(i=>stale.Add(null,queued with {},new(100,10),null,i))==1,
            "Three distinct congested queue windows coincide with lost frames");
        check(!watch.Add(quick, null, new(100, 9), null, 1) &&
            !watch.Add(quick, null, new(100, 9), null, 2) &&
            !watch.Add(quick with { }, null, new(100, 9), null, 3) &&
            !watch.Add(quick with { }, null, new(100, 9), null, 4) &&
            watch.Add(quick with { }, null, new(100, 9), null, 5) &&
            !watch.Add(quick with { }, null, new(100, 9), new(82, 30, 1), 6), "passive warning needs fresh writes plus loss without PC pressure");
        var history = WifiGuide.Remember(null, "one", high, now);
        check(WifiGuide.Choose(quick, quick, history, "one", now) == 0 &&
            WifiGuide.Choose(quick, quick, history, "other", now) == 1 &&
            WifiGuide.Choose(quick, quick, history, "one", now.AddDays(15)) == 1 &&
            WifiGuide.Choose(quick, null, history, "one", now) == null, "warmup needs a stable matching phone and network");
        foreach (var (level, fps, size, mbps) in new[] { (0,120,1920,26), (1,120,1600,20), (2,120,1280,14), (3,90,1280,10), (4,60,960,7) })
        {
            var guided = WifiGuide.Start(high, defaults, level, panel);
            check(guided == high with { Fps = fps, Size = size, Mbps = mbps }, "warmup tier " + level);
            check(WifiGuide.Start(high, defaults with { Fps = 120 }, level, panel) ==
                high with { Mbps = Math.Clamp(mbps, 14, 20) }, "warmup fixed cap " + level);
            check(WifiGuide.Start(high, fixed120, level, panel) == high, "manual size is not a warmup candidate");
        }
        var boost = new WifiRecovery();
        var reduced = high with { Mbps = 14 };
        var firstStep = reduced with { Mbps = 16 };
        Plan? Upgrade(Plan p) => boost.Higher(p,high,defaults,true,true,false,true,false);
        check(Upgrade(reduced) == firstStep, "120 FPS recovery changes only 2 Mbps");
        for (int veto=0; veto<5; veto++)
            check(boost.Higher(reduced,high,defaults,veto!=0,veto!=1,veto==2,veto!=3,veto==4)==null,
                "Require sustained recovery, two clean probes, spare PC and idle input");
        check(boost.Higher(reduced,high,defaults.ForTransport(usb),true,true,false,true,false)==null &&
            boost.Higher(reduced,high,fixed120,true,true,false,true,false)==null, "USB and manual controls stay untouched");
        boost.Begin(reduced,firstStep,true);
        check(boost.RejectUnstable(high,50)==null && boost.RejectUnstable(firstStep,91)==null,
            "Do not revert another plan or a mature trial");
        var secondStep = firstStep with { Mbps = 18 };
        check(Upgrade(firstStep)==secondStep,"Permit another bitrate-only step");
        boost.Begin(firstStep,secondStep,true);
        check(Upgrade(secondStep)==null && boost.RejectUnstable(secondStep,15)==firstStep &&
              boost.FailedStart(secondStep)==null && Upgrade(firstStep)==null, "One rollback, no quality ping-pong");
        boost = new WifiRecovery();
        boost.Begin(high,reduced,false);
        check(boost.FailedStart(reduced)==high && boost.FailedPlan==reduced && boost.FailedStart(reduced)==null,
            "A failed downgrade returns to the working plan once");
        check(WifiRecovery.FilterBusy(1500,120) && !WifiRecovery.FilterBusy(1499,120) &&
            !WifiRecovery.FilterBusy(null,120), "Exclude filter pressure at the diagnostic threshold");
        var poor = new Latency(31, 20, 51);
        var loaded = new WifiPacing();
        loaded.Record(poor,5); loaded.Record(poor,36);
        for(int t=37;t<50;t++)
            check(!loaded.Observe(new(110,10),120,null,t,true,true), "Busy shader cannot contribute to transport streak");
        var fast = new WifiPacing();
        fast.Record(poor,10);
        for (int second=11;second<=15;second++)
            check(fast.Observe(new(95,10),120,null,second,true)==(second==15),"Require five lost samples before fast relief");
        check(!fast.Observe(new(95,10),120,null,16,false) && fast.Observe(new(95,10),120,null,17,true) &&
            !fast.Observe(new(120,0),120,null,18,true),"Cancel early relief after congestion clears");
        for(int second=31;second<=36;second++)
            check(!fast.Observe(new(95,10),120,null,second,true),"Never use stale Wi-Fi evidence");
        check(WifiPacing.Reduce(high with { Size=1920,Mbps=14 },defaults)==(high with { Size=1600,Mbps=14 }),
            "Try intermediate resolution before 1280 on a 120 FPS network plan");
        check(WifiGuide.Choose(quick, poor, history, "one", now) == 4 &&
            WifiGuide.Start(high, defaults.ForTransport(usb), 4, panel) == high &&
            WifiGuide.Start(high, defaults, 0, panel with { BatteryC = 42 }) == high, "avoid aggressive link when hot or slow");
        for (int i = 0; i < 10; i++) history = WifiGuide.Remember(history, i.ToString(), high, now);
        check(history.Length == 4 && history[0].Key == "9", "four recent networks only");
        var low = high with { Size = 1280, Fps = 90, Mbps = 10 };
        check(WifiGuide.StepUp(low, high, defaults) == low with { Fps = 120 } &&
            WifiGuide.StepUp(high, high, defaults) == null, "one quality axis per recovery");
        pacing.Record(quick, 90); pacing.Record(quick, 125);
        check(pacing.ReadyToRecover(130) && !pacing.ReadyToRecover(167), "recovery needs fresh low jitter probes");
        check(WifiPacing.Reduce(high, fixed120, true) == high with { Mbps = 15 } &&
            WifiPacing.Reduce(high with { Mbps = 14 }, fixed120, true) == null, "fixed 120 retains cap and texture");
        foreach (var manual in new[] { fixed120 with { Record = true }, fixed120 with { Mbps = 30 },
            fixed120.ForTransport(usb), fixed120 with { Fps = 90 } })
            check(WifiPacing.Reduce(high, manual, true) == null, "fixed 120 opt-in guards");
        check(WifiPacing.Silent(4, true, true, false) && !WifiPacing.Silent(20, false, true, false) &&
            !WifiPacing.Silent(5, true, true, true) && !WifiPacing.Silent(3.99, true, true, false), "diagnose only sustained active interruptions");
        var tier = high;
        foreach (var (rate, size, fps) in new[] { (15,1600,120), (14,1600,120), (12,1280,120), (10,1280,90), (8,960,60) })
        {
            tier = WifiPacing.Reduce(tier, defaults)!;
            check(tier == (high with { Mbps = rate, Size = size, Fps = fps }), "Wi-Fi tier " + rate);
        }
        check(WifiPacing.Reduce(tier, defaults) == null, "no identical Wi-Fi restart");
        foreach (var choice in new[] { defaults.ForTransport(usb), defaults with { Record = true }, defaults with { Fps = 120 },
            defaults with { Mbps = 8 }, defaults with { Size = -1 }, defaults with { Preset = VideoPreset.Light } })
            check(WifiPacing.Reduce(high, choice) == null, "respect manual and recording settings");
        var emu = new Device("emulator-5554", "test", "device");
        var denied = usb with { State = "unauthorized" };
        var offline = usb with { State = "offline" };
        var mdns = new Device("adb-xxx._adb-tls-connect._tcp", "private name", "device");
        var hosts = WifiService.Parse("""
            List of discovered mdns services
            adb-xxx    _adb-tls-connect._tcp.    10.0.0.5:5555
            adb-xxx    _adb-tls-connect._tcp     10.0.0.5:5555
            adb-abc    _adb-tls-pairing._tcp     10.0.0.5:45678
            adb-other  _adb-tls-connect._tcp     10.0.0.50:37891
            adb-abc    _adb-tls-connect._tcp     8.8.8.8:38002
            adb-abc    _adb._tcp                  10.0.0.5:5555
            malformed  _adb-tls-connect._tcp     10.0.0.5:+123
            """);
        var partner = WifiService.Partner(hosts, "10.0.0.5:45678");
        check(WifiService.Remembered(hosts, Profiles.Key("adb-xxx")) == partner &&
            WifiService.Remembered(hosts, Profiles.Key("adb-abc")) == null &&
            WifiService.Remembered([.. hosts, new("adb-xxx", "10.0.1.1:40001", false)], Profiles.Key("adb-xxx")) == null,
            "only a single matching TLS service can be remembered");
        check(hosts.Length == 3 && hosts[0].Pairing && partner?.Endpoint == wifi.Serial, "filter and match private TLS services");
        check(WifiService.Partner([.. hosts, new("adb-second", "10.0.0.5:34567", false)], "10.0.0.5:45678") == null,
            "no automatic selection for ambiguous mDNS");
        check(WifiService.Online([usb, mdns, emu], wifi.Serial, partner) == mdns &&
            WifiService.Online([mdns, wifi], wifi.Serial, partner) == wifi &&
            WifiService.Online([usb, mdns], "10.0.0.50:37891", partner) == null &&
            WifiService.Online([wifi with { State = "offline" }], wifi.Serial, null) == null, "only the selected online Wi-Fi device");
        check(WifiService.ValidCode("001234") && !WifiService.ValidCode("12345") && !WifiService.ValidCode("12345 ") &&
            !WifiService.ValidCode("１２３４５６") && !WifiService.ValidCode("1234567"), "six ASCII digits including leading zero");
        check(wifi.Wireless && mdns.Wireless && !usb.Wireless && !emu.Wireless &&
            (mdns with { State = "unauthorized" }).Hint.Contains("Wi-Fi"), "Wi-Fi hints are independent of USB");
        check(ConnectionPolicy.Select([emu, wifi, usb], null, emu) == usb, "USB outranks virtual and network rows");
        check(ConnectionPolicy.Select([emu, denied], null, emu) == denied, "show real phone permission before emulator");
        check(ConnectionPolicy.Select([wifi, usb], wifi.Serial, usb) == wifi, "manual choice wins");
        check(ConnectionPolicy.Select([usb], wifi.Serial, wifi) == usb, "unplug removes stale selection");
        check(ConnectionPolicy.Select([mdns, usb], null, mdns) == usb, "mDNS is not USB");
        check(ConnectionPolicy.Diagnose(denied, media, false) == LinkIssue.Permission, "permission is not driver failure");
        check(ConnectionPolicy.Diagnose(offline, media, false) == LinkIssue.Offline, "offline priority");
        check(ConnectionPolicy.Diagnose(usb, media, true) == LinkIssue.Ready, "ready wins");
        check(ConnectionPolicy.Diagnose(usb with { State = "recovery" }, media, false) == LinkIssue.WrongMode, "special boot");
        var retry = new ConnectionRetry();
        check(!retry.Reconnect([offline], 0, false) && retry.Reconnect([offline], 4000, false), "only persistent offline");
        check(!retry.Reconnect([offline], 4200, true) && retry.Reconnect([offline], 64000, true), "rate limit reconnect");
        foreach (var target in new[] { wifi, emu, mdns, usb with { Serial = "????" } })
            check(!new ConnectionRetry().Reconnect([target with { State = "offline" }], 0, true), "skip unsafe serial");
        check(!retry.Reconnect([denied], 180000, true) && !retry.Reconnect([offline, usb], 180000, true), "never reconnect unauthorized or multiple");
        check(retry.Failed(50) == 4 && !retry.CanProbe(4049) && retry.CanProbe(4050), "probe backoff");
        check(retry.Failed(5000) == 8 && retry.Failed(15000) == 16 && retry.Failed(35000) == 32 && retry.Failed(80000) == 32, "bounded backoff");
        retry.ResetProbe();
        check(retry.CanProbe(80001) && retry.Failed(80001) == 4, "new session resets retry");
        foreach (var issue in Enum.GetValues<LinkIssue>())
        {
            var text = ConnectionReport.Create(issue, media, [usb, wifi], wifi, true).Export(new(0, 21, 2));
            check(text.Contains(issue.ToString()) && !text.Contains(wifi.Serial) && !text.Contains(usb.Model)
                && !text.Contains(usb.Serial) && !text.Contains(id), "redacted " + issue);
        }
    }
}
