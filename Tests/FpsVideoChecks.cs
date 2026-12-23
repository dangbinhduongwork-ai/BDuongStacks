using BDuong;

static class FpsVideoChecks
{
    public static void Run(Action<bool, string> check, Phone phone, TuneReport report)
    {
        var auto = new Options { Preset = VideoPreset.Ultra, VideoBuffer = 16 };
        var wireless = new Device("192.168.7.9:37000", "Test", "device");
        var normal = new Options();
        var network = normal.ForTransport(wireless);
        var manualGrade=normal with { SharpStrength=67, SharpAdapter="keep", SharpLite=true,VideoBuffer=8, Fps=120,
            WifiMode=WifiMode.Balanced,ColorGrade=new(10,5,0,2,0,2),SuperSharp=true };
        foreach(var mode21 in Enum.GetValues<SharpMode>())
        {
            var selected=SharpModes.Select(manualGrade,mode21);
            check(SharpModes.Current(selected)==mode21 && selected.SharpAdapter=="keep" && selected.VideoBuffer==8 &&
                selected.WifiMode==WifiMode.Balanced && selected.Fps==120,"GPU quick choice preserves non-filter settings");
            check(mode21==SharpMode.Original?selected==manualGrade with { SuperSharp=false } :
                selected.SuperSharp && selected.SharpLite==(mode21==SharpMode.Lite) && selected.ProtectSharp &&
                selected.SharpUpscale==(mode21 is SharpMode.Adaptive or SharpMode.Ultra) &&
                selected.CleanEdges==(mode21!=SharpMode.Competitive),"Original preserves advanced grade, protection on for presets");
        }
        check(SharpModes.Current(manualGrade)==null,"Never label manual Lite as a quick preset");
        var cable = new Device("usb","Test","device");
        foreach (var (mode73,size,rate,delay) in new[]{
            (WifiMode.Light,960,10,0),(WifiMode.CompetitiveHd,1600,18,0),(WifiMode.Competitive,1280,14,0),(WifiMode.Balanced,1600,20,4),(WifiMode.Quality,1920,26,8)})
        {
            var saved=normal with { WifiMode=mode73, VideoBuffer=16 };
            var projected=saved.ForPlay(wireless);
            var initial=Plan.Pick(phone,projected);
            check(initial.Size==size && initial.Mbps==rate && initial.Fps==120 && VideoPolicy.Buffer(projected)==delay &&
                saved.VideoBuffer==16 && saved.ForPlay(cable)==saved && saved.ForPlay(null)==saved,
                "Wi-Fi tier and buffer isolated from USB");
            foreach(var manual in new[]{saved with {Record=true},saved with {Size=1600},saved with {Mbps=22},
                saved with {Uhid=true},saved with {Fps=90},saved with {Preset=VideoPreset.Light}})
                check(!manual.ForPlay(wireless).UsesWifiProfile,"No override of manual transport");
            var tested=WifiGuide.Start(initial,projected,0,phone);
            var congested=new WifiPacing();
            congested.Record(new(31,5,25),1);
            congested.Record(new(31,5,25),32);
            for(int i=0;i<5;i++)congested.Observe(new(110,10),120,new(45,60,1),33+i);
            check(congested.Relief(initial,projected)==initial with { Mbps=size==1920?20:size==1600?16:size==960?8:12 },
                "First Wi-Fi step preserves resolution and FPS");
            check(tested.Size<=size && tested.Mbps<=rate,"Warmup cannot promote above selected mode");
            var plan73=initial;
            int steps=0;
            while(WifiPacing.Reduce(plan73,projected) is { } lighter)
            {
                check(lighter.Size<=plan73.Size && lighter.Mbps<=plan73.Mbps &&
                    (lighter.Fps==120 || plan73.Mbps<=12),"Keep 120 through 1280/12");
                if(++steps>5) throw new Exception("Wi-Fi downgrade loop");
                plan73=lighter;
            }
            check(plan73.Fps==60 && plan73.Size==960,"Minimum automatic tier");
            check(WifiPacing.Reduce(initial,projected with { Fps=120 },true) is { Fps:120 } fixedTier &&
                fixedTier.Size==size && fixedTier.Mbps<rate,"Fixed 120 respects resolution");
        }
        var fast = normal with { UsbFast=true, VideoBuffer=16, Hardware=false, Integrated=false };
        check(fast.ForPlay(cable) is { Hardware:true, Integrated:true, VideoBuffer:0, Competition:true } &&
            Plan.Pick(phone,fast.ForPlay(cable)) is { Size:1600, Fps:120, Mbps:24 } &&
            !fast.Hardware && fast.VideoBuffer==16,"USB fast mode is scoped to playback");
        check(fast.ForPlay(wireless)==fast.ForTransport(wireless) && fast.ForPlay(null)==fast &&
            fast.ForPlay(cable with { State="offline" })==fast, "No USB fast overrides off cable");
        var fixedVideo = fast with { Codec="h265", Size=1920, Mbps=31, Fps=90 };
        check(Plan.Pick(phone,fixedVideo.ForPlay(cable)) is { Size:1920, Codec:"h265", Mbps:31, Fps:90 },
            "USB fast preserves codec and explicit video settings");
        foreach(var skip in new[]{fast with { Record=true }, fast with { Uhid=true },
            fast with { FpsGame=false }, fast with { Preset=VideoPreset.Balanced }})
            check(skip.ForPlay(cable)==skip,"No USB overrides during recording, UHID or explicit profile");
        var stream = Plan.Pick(phone, network);
        check(stream is { Fps: 120, Size: 1600, Mbps: 20 } &&
            Plan.Pick(phone with { Hz = 90 }, network) is { Fps: 90, Mbps: 16 } &&
            Plan.Pick(phone, network.ForTransport(wireless with { Serial = "usb" })).Mbps == 30 &&
            Plan.Pick(phone, normal).Mbps == 30, "Wi-Fi transport keeps FPS and does not change USB");
        check(stream.UnderLoad(phone, network, false) is { Fps: 120, Size: 1280, Mbps: <= 20 } &&
            stream.UnderLoad(phone, network, true).Fps == 60, "network plan keeps adaptive and thermal limits");
        foreach (var keep in new[] { normal with { Mbps = 48 }, normal with { Size = -1 }, normal with { Size = 1920 },
            normal with { Record = true }, normal with { Preset = VideoPreset.FpsQuality }, normal with { FpsGame = false } })
            check(Plan.Pick(phone, keep.ForTransport(wireless)) == Plan.Pick(phone, keep), "preserve explicit settings on Wi-Fi");
        foreach (int cap in new[] { 0, 30, 45, 60, 120, 240 })
        foreach (int size in new[] { -1, 0, 960, 1280, 1920 })
        foreach (int bitrate in new[] { 0, 3, 10, 50 })
        {
            var o = new Options { Fps = cap, Size = size, Mbps = bitrate, Codec = "h265" };
            var original = Plan.Pick(phone, o);
            var retry = original.StartupFallback();
            check(retry == new Plan(Math.Min(60, original.Fps), original.Size == 960 ? 960 : 1280,
                Math.Min(10, original.Mbps), "h264", false, false) && retry.StartupFallback() == retry,
                "decoder fallback respects active video caps");
        }
        var light = new Options { Size = 960, Fps = 30, Mbps = 3 };
        var args = Plan.Pick(phone, light).StartupFallback().Arguments("test", light, null);
        check(new[] { "--max-fps=30", "--max-size=960", "--video-bit-rate=3M", "--video-codec=h264",
            "--hwdec=disabled", "--no-audio" }.All(args.Contains), "low-bandwidth retry reaches scrcpy");
        check(Plan.Pick(phone with { Hz = 45 }, auto).Fps == 45 &&
            Plan.Pick(phone with { Hz = 50 }, auto).Fps == 45 &&
            Plan.Pick(phone with { Hz = 50 }, auto with { LimitDisplay = true, MonitorHz = 30 }).Fps == 30 &&
            Plan.Pick(phone with { Hz = 50 }, auto with { Fps = 60 }).Fps == 60, "45 Hz Auto tier and explicit overrides");
        foreach (var (style, fps, size, mb) in new[] {
            (VideoPreset.Ultra, 120, 960, 12), (VideoPreset.FpsPerformance, 120, 1600, 24),
            (VideoPreset.FpsBalanced, 90, 1600, 20), (VideoPreset.FpsQuality, 120, 1920, 35) })
        {
            var options = auto with { Preset = style };
            var plan = Plan.Pick(phone, options);
            check(plan.Fps == fps && plan.Size == size && plan.Mbps == mb, "FPS presets");
            check(Plan.Pick(phone with { BatteryC = 45 }, options).Fps <= 60, "thermal guard");
            var down = plan.UnderLoad(phone, options, false);
            check(down.Size < plan.Size && down.Fps == plan.Fps || size == 960 && down.Fps < plan.Fps,
                "resolution before cap");
            check(down.Recover(phone, options).Size <= down.Size, "do not raise both dimensions and cap");
        }
        check(VideoPolicy.Buffer(auto) == 0 && Plan.Pick(phone, auto with { Fps = 60 }).Mbps == 8, "zero added delay");
        var profile = new TuningProfile(report, TuneMode.Auto, UseCodec: true);
        check(profile.Apply(phone, new() { Mbps = 77 }).Codec == "h264", "codec stays tied to tested bitrate");
        var alternate = report.Alternatives.Single(c => c.Video != null);
        check(!report.Comparable(alternate with { Video = alternate.Video! with { Seconds = 100 } }), "comparable trial duration");
        string? Run(bool busy = true, bool gaps = false, bool probing = false, double interval = 1)
        {
            var policy = new MonitorPolicy();
            string? reason = null;
            for (int i = 0; i < 20; i++)
            {
                var sample = gaps && i == 12 ? new Sample(1, 0) : i % 5 >= 3 ? new Sample(96, 24) : new Sample(120, 0);
                reason = policy.Observe(sample, 33, TimeSpan.FromSeconds(30 + i * interval), 120, probing, true, new(25, busy ? 92 : 20, 1));
            }
            return reason;
        }
        check(Run() != null && Run(busy: false) == null && Run(gaps: true) == null && Run(probing: true) == null,
            "only act on sustained motion with recurring PC overload");
        check(Run(interval: .01) == null, "batched intermittent drops cannot stand in for sustained PC load");
        foreach (var (rendered, skipped, count) in new[] { (80, 40, 8), (112, 8, 12) })
        {
            var monitor = new MonitorPolicy();
            string? Read(double seconds) => monitor.Observe(new(rendered, skipped), 35,
                TimeSpan.FromSeconds(seconds), 120, lowDelay: true, load: new(90, 30, 1));
            for (int i = 0; i < 30; i++)
                check(Read(60 + i * .01) == null, "queued FPS reports must not trigger a downgrade");
            for (int i = 1; i < count - 1; i++)
                check(Read(60.29 + i) == null, "fresh overload window after queued reports");
            check(Read(60.29 + count - 1) != null, "sustained overload still triggers after backlog");
        }
    }
}
