using BDuong;

static class VideoComparisonChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Plan plan = new(120, 1600, 20, "h264", false, true);
        var trials = VideoTrial.Sequence(plan, ["h264", "h265"]);
        var motionStudy = new SharpPlayComparison();
        var environment=new PlayConditions("fixture",120,144,1,36);
        for (int i=0;i<=120;i++)
            motionStudy.Add(new(i==80?0:60,0),i,120,"1280x720",1,"gpu",3,context:environment);
        check(motionStudy.Progress.Contains("Đủ mẫu"),"Keep one stall and allow 60 FPS on a 120 Hz cap");
        for (int i=121;i<=241;i++)
            motionStudy.Add(new(60,0),i,120,"1280x720",1,"gpu",1,context:environment);
        check(motionStudy.Complete && motionStudy.Describe().Contains("59") &&
            motionStudy.Progress.Contains("Đã so"),"Isolated stall counts toward the mean");
        motionStudy.Clear();
        for (int i=1;i<=12;i++)
            motionStudy.Add(new(i>9?0:60,0),i,120,"1280x720",1,"gpu",3);
        check(motionStudy.Progress.Contains("Chờ"),"Three quiet samples invalidate the windows");
        foreach(double interval in new[]{.01,.49,.8,.95,1.0,1.05,1.1,1.51,1.95})
        {
            var pair=new SharpPlayComparison();
            for(int i=0;i<=120;i++) pair.Add(new(120,0),i,120,"1600x720",1,"gpu",3);
            for(int i=0;i<=120;i++) pair.Add(new(110,0),121+i*interval,120,"1600x720",1,"gpu",1);
            check(pair.Complete==(interval is >=.95 and <=1.05), $"Timed live GPU pair {interval}");
            if (pair.Complete) check(pair.Describe().Contains("giây"),"Show duration of both live GPU trials");
        }
        var grade=new FilterState("gpu","decoder",1,1,40,false,false,true,0,0,0,0);
        foreach (var other in new[]{environment with { Match="another" },environment with { Match=null },
            environment with { Monitor=2 },environment with { DisplayHz=60 },environment with { AndroidHz=0 },
            environment with { AndroidHz=90 },environment with { Temp=0 },environment with { Temp=40 },
            environment with { Temp=double.NaN },environment with { Temp=43 },default})
        {
            var invalid=new SharpPlayComparison();
            for(int i=0;i<242;i++)
                invalid.Add(new(120,0),i,120,"1600x720",1,"gpu",i<=120?3:1,context:i==170?other:environment);
            check(invalid.Complete && !invalid.Comparable && invalid.Describe().Contains("Chỉ xem") &&
                  !invalid.Describe().Contains("→"),"Unmatched or missing context keeps only individual readings");
        }
        foreach (int high in new[]{37,38})
        {
            var range=new SharpPlayComparison();
            for(int i=0;i<242;i++)
                range.Add(new(119,0),i,120,"1600x720",1,"gpu",i<=120?3:1,
                    context:environment with { Temp=i==35 ? 34 : i==205 ? high : 36 });
            check(range.Comparable==(high==37),"Compare temperature range of both entire windows");
        }
        foreach(var changed in new[]{grade with { Strength=45 }, grade with { Lite=true },
            grade with { Grade1=1 },grade with { Decoder="other" },grade with { Split=50 }})
        {
            var pair=new SharpPlayComparison();
            for(int i=0;i<=120;i++) pair.Add(new(118,0),i,120,"1600x720",1,"gpu",3,
                grade with {Strength=0,Status=3});
            for(int i=121;i<=241;i++) pair.Add(new(115,0),i,120,"1600x720",1,"gpu",1,i<240 ? grade : changed);
            check(!pair.Complete && pair.Describe().Contains("Gốc 0/120"),"Reject mixed live filter or decoder");
        }
        foreach(int start in new[]{1,2,3})
        {
            int end = start==3 ? 2 : 3;
            var study = new SharpPlayComparison();
            void Capture(int i,int mode,string gpu="gpu-a") =>
                study.Add(new(mode==3?119:116,mode==3?0:1),i,120,"1280x720",123,gpu,mode,context:environment);
            for(int i=1;i<=121;i++)Capture(i,start);
            for(int i=122;i<=241;i++)Capture(i,end);
            check(!study.Complete,"Mixed first second does not count");
            Capture(242,end);
            check(study.Complete && study.Describe().Contains("119 → 116"),"Live original / filtered 120-sample pair");
            string snapshot = study.Describe();
            Capture(243,start);
            check(study.Describe()==snapshot,"Complete comparison freezes without a rolling bias");
            study.Clear();
            for(int i=1;i<=121;i++)Capture(i,start);
            for(int i=122;i<=242;i++)Capture(i,end,"gpu-b");
            check(!study.Complete && study.Describe().Contains(" 0/120"),"Never compare different GPUs");
            study.Add(new(90,0),243,90,"1280x720",123,"gpu-b",start);
            check(study.Describe().Contains("Gốc 0/120 · bật lọc 0/120"),"Do not compare across frame caps");
            Capture(244,start,"gpu-b"); Capture(245,start,"gpu-b");
            Capture(250,start,"gpu-b");
            check(study.Describe().Contains("Gốc 0/120 · bật lọc 0/120"),"Discard stale gameplay after a gap");
        }
        check(trials.Length == 7 && trials[0] == trials[^1] && trials[1].Codec == "h265" &&
            trials[2].Hardware == false && trials.Skip(3).Select(t => t.Buffer).SequenceEqual([4,8,16,0]), "Video sequence");
        check(VideoTrial.Sequence(plan, []).Length == 6, "Do not guess encoder availability");
        var v = new Benchmark("Device", "1600x720", "h264", 120, 15, 14, 116, 9, new(31, 2, 6), true)
            { Decoder = "d3d11va", P10Fps = 95, Environment = new(33,120,35,20) };
        var a = new VideoReading(trials[0], v, null);
        var rt = new RenderReport(360,8800,11000,1000,1);
        var cadence = new SharpCadence();
        void Second(int submit,int count=6)
        {
            // 6 x 14 ms + 115 x 8 ms = 1004 ms.
            for(int i=0;i<121;i++) cadence.Add(i<count?14000:8000,submit);
        }
        Second(500); Second(500);
        check(!cadence.Pressure,"Late network frames do not implicate the GPU");
        Second(2200);
        check(!cadence.Pressure,"One local burst is insufficient");
        Second(2200);
        check(cadence.Pressure,"Two independent busy intervals");
        foreach(var scenario in new[]{"scale","native","cheap","lite","manual","90","short","no-pressure"})
        {
            var budget99 = new SharpBudget();
            SharpAction action=SharpAction.Keep;
            int status=scenario=="native"?1:2;
            for(int n=1;n<=(scenario=="short"?19:20);n++)
                action=budget99.Check(n,scenario=="cheap"?300:1250,n*.08,scenario=="90"?90:120,
                    false,status,scenario!="manual",adaptive:true,lite:scenario=="lite",
                    lateSubmissions:scenario!="no-pressure" && cadence.Pressure);
            check(action==(scenario switch { "scale"=>SharpAction.NativeSize, "native"=>SharpAction.Lite, _=>SharpAction.Keep }),
                "Local stalls need valid matching GPU timings · "+scenario);
        }
        Second(1500);
        check(!cadence.Pressure,"Clear local stalls on a stable interval");
        Second(2200); Second(2200);
        cadence.Add(140000,4000);
        check(!cadence.Pressure,"Large frame gap interrupts GPU cadence evidence");
        for(int i=0;i<120;i++)cadence.Add(17000,3200);
        check(!cadence.Pressure,"60 Hz source cannot trigger the 120 Hz cadence guard");
        void MildSecond(int stalls, int submit=2200)
        {
            // 3 x 14 ms + 120 x 8 ms = 1002 ms. Count only local stalls.
            for (int i=0;i<123;i++) cadence.Add(i<3?14000:8000,i<stalls?submit:500);
        }
        cadence.Reset();
        MildSecond(3); MildSecond(3);
        check(!cadence.Pressure,"Two mild intervals are insufficient");
        MildSecond(3);
        check(cadence.Pressure,"Three independent mild local intervals");
        MildSecond(2);
        check(!cadence.Pressure,"Two mild stalls clear pressure");
        foreach (string cause in new[]{"fast","network","gap","reset"})
        {
            cadence.Reset();
            MildSecond(3); MildSecond(3);
            if (cause=="gap") cadence.Add(120000,4000);
            if (cause=="reset") cadence.Reset();
            if (cause=="network") MildSecond(3,500);
            if (cause=="fast") MildSecond(3,1999);
            MildSecond(3);
            check(!cadence.Pressure,"Interrupt local evidence · "+cause);
        }
        var board=new SharpCostBoard();
        var scene=new SharpCostBoard.Context(new("usb","Test","device"),"demo.game",new("GPU","hw","id"),null,
            v.Texture,1920<<16|1080,plan,0);
        var lite=SharpModes.Select(new(),SharpMode.Lite);
        var ultra=SharpModes.Select(new(),SharpMode.Ultra);
        var manual=ultra with {SharpStrength=47};
        check(board.Record(scene,manual,a,a,a,220,true) && board.ManualImpact(manual)?.Contains("Tùy chỉnh")==true &&
            board.ManualImpact(manual with {SharpStrength=48})==null && board.Label(SharpMode.Ultra)=="—",
            "Manual GPU sample isolated by grade and settings");
        check(board.Record(scene,lite,a,a with { Video=v with { MeanFps=113 } },a,110,false) &&
            board.Record(scene,ultra,a,a,a,1300,true) && board.Hint(SharpMode.Ultra)==null,
            "Cheap shader with worse playback is not recommended");
        board=new SharpCostBoard();
        check(board.Record(scene,ultra,a,a with { Video=v with { MeanFps=113 } },a,1000,true,
            [rt,rt with { P99=14000 },rt]) && board.Impact(SharpMode.Ultra) is { } impact &&
            impact.Contains("-3") && impact.Contains("12%") && impact.Contains("p99 +3") &&
            board.Impact(SharpMode.Lite)==null && board.Impact(SharpMode.Original)==null,
            "Show measured FPS delta, cost and p99 only for the matching preset");
        check(board.Record(scene,ultra,a,a,a,1000,true,[rt,null,rt]) &&
            board.Impact(SharpMode.Ultra)?.Contains("p99")==false,"Never infer p99 without all three trials");
        check(board.Record(scene,lite,a,a,a,90,false) && board.Record(scene,ultra,a,a,a,360,true) &&
            board.Label(SharpMode.Ultra).Contains("↑") && board.Label(SharpMode.Lite)!="—","Per-mode GPU samples");
        check(!board.Record(scene,lite,a,a,a,null,false) && !board.Record(scene,lite,a,a,a,90,true) &&
            !board.Record(scene,ultra,a,a,a with { Video=v with { Cap=90 } },60,false),"Reject stale or unsupported GPU cost");
        foreach(var other in new[]{scene with {Viewport=1},scene with {Game="demo.b"},scene with {Board=new("GPU","hw","id2")}})
        {
            check(board.Record(other,ultra,a,a,a,42,false) && board.Label(SharpMode.Lite)=="—","Isolate GPU cost context");
            board.Record(scene,lite,a,a,a,90,false);
        }
        check(board.Hint(SharpMode.Ultra)==null && board.Hint(SharpMode.Lite)==null,"No unmeasured GPU hints");
        check(board.Record(scene,ultra,a,a,a,1250,true) &&
            board.Hint(SharpMode.Ultra)?.Contains("Lite")==true &&
            board.Hint(SharpMode.Original)==null && board.Hint(null)==null && board.Hint(SharpMode.Lite)==null,
            "Only measured GPU savings are shown for the current mode");
        check(board.Record(scene,lite,a,a,a,1190,false) && board.Hint(SharpMode.Ultra)==null,
            "Reject minor differences");
        check(board.Record(scene,ultra,a,a,a,2000,true) && board.Record(scene,lite,a,a,a,1700,false) &&
            board.Hint(SharpMode.Ultra)?.Contains("Gốc")==true,"High cost across measured filters");
        CableChecks.Run(check,a,rt);
        WifiExperimentChecks.Run(check,a,rt);
        OptimizationChecks.Run(check,a,rt);
        check(!ScaleRecovery.CanRetry(1,2) && ScaleRecovery.CanRetry(2,2) && ScaleRecovery.CanRetry(0,2) &&
            ScaleRecovery.CanRetry(1,0),"Do not re-enable costly scaling across two confirmed different GPUs");
        foreach(int level in new[]{0,1,18,20,50,100})
        {
            var levels = Enumerable.Range(0,7).Select(i=>ScaleRecovery.Strength(level, i*.12)).ToArray();
            check(levels.SequenceEqual(levels.Order()) && levels[0] >= (level==0?0:1) && levels[4]==level && levels[6]==level,
                "Gentle upscale retry finishes at requested level, never powers on a disabled filter");
        }
        var cache = new SharpBudget();
        for(int i=1;i<=20;i++) cache.Check(i,100,i*.12,120,false,2,true);
        check(cache.Percentile()==100 && cache.Percentile()==100,"Repeated p95 lookup");
        cache.Check(21,700,2.52,120,false,2,true);
        cache.Check(22,700,2.64,120,false,2,true);
        check(cache.Percentile()==700,"Two new costly samples invalidate p95 cache");
        cache.Reset();
        check(cache.Percentile()==null,"Clear cached p95 after reset");
        var recovery = new ScaleRecovery();
        foreach(var scenario in new[]{"bursts","single","fast","native","manual","gap","resize","no loss","rare"})
        {
            var budget22=new SharpBudget();
            SharpAction decision=SharpAction.Keep;
            for(int i=1;i<=40;i++)
            {
                bool skips=i>=20 && i<=25 || i>=36 && scenario!="single";
                int cost=scenario!="fast" && i%(scenario=="rare"?10:2)==0?1200:220;
                decision=budget22.Check(i,cost,i*.1+(scenario=="gap" && i>30?1:0),120,skips && scenario!="no loss",
                    scenario=="native"?1:2,scenario!="manual",scenario=="resize" && i>30?2:1,true);
                if(decision!=SharpAction.Keep)break;
            }
            check(decision==(scenario=="bursts"?SharpAction.NativeSize:SharpAction.Keep),
                "Recover budget only across independent high-cost upscale bursts · "+scenario);
        }
        foreach(var scenario in new[]{"spikes","two","off","resize","lite","slow","cheap","idle","rare","reset","stale","delayed"})
        {
            var sourceGuard=new SharpBudget();
            SharpAction action=SharpAction.Keep;
            for(int i=1;i<=128;i++)
            {
                if(i==50 && scenario=="reset")sourceGuard.Reset();
                bool spike=(i is 20 or 40 || i==60 && scenario is not ("two" or "delayed") || i==120 && scenario=="delayed");
                int us=i%(scenario=="rare"?4:2)==0?(scenario=="cheap"?1450:1700):310;
                action=sourceGuard.Check(scenario=="stale" && i>=60?59:i,us,i*.1,scenario=="slow"?90:120,
                    spike && scenario!="idle",1,scenario!="off",i>40 && scenario=="resize"?1:2,true,scenario=="lite");
                if(action!=SharpAction.Keep)break;
            }
            check(action==(scenario=="spikes"?SharpAction.Lite:SharpAction.Keep),"Three source filtering stalls · "+scenario);
        }
        bool CanRetry(int n, bool idle=true, int cost=200) => recovery.Ready(n*.2,n,120,cost,rt,true,idle);
        check(!Enumerable.Range(1,105).Any(i=>CanRetry(i,false)) && !CanRetry(106,true,900),
            "Never upscale mid-fight or with an expensive shader");
        check(!Enumerable.Range(107,99).Any(i=>CanRetry(i)) && CanRetry(208) &&
            !Enumerable.Range(209,160).Any(i=>CanRetry(i)),"Single retry after sustained recovery");
        var stalled = new ScaleRecovery();
        var lag = new RenderIntervals();
        for (int i=1;i<=512;i++) lag.Add(i<=3?17000:8333,500);
        var hidden=lag.Read(120);
        check(hidden is { P99:8333, LongestRun:3 } &&
            !Enumerable.Range(1,201).Any(i=>stalled.Ready(i*.2,i,120,100,hidden,true,true)),
            "Avoid retrying upscale during short stalls hidden by the p99");
        var noisy = new ScaleRecovery();
        check(!Enumerable.Range(1,200).Any(i=>noisy.Ready(i*.2,i,120,100,rt with { P99=22000 },true,true)),
            "Frame time spikes block quality recovery");
        var wireless = new Options { SuperSharp=true }.ForTransport(new Device("10.0.0.3:12345","test","device"));
        var at = DateTimeOffset.UtcNow;
        var heavy = a with { Video = v with { Transport=new(31,10,30), Skipped=55 } };
        var cleanLink = a with { Video = v with { Transport=new(31,10,24), Skipped=4,
            Environment=v.Environment! with { RequestedMbps=15 } } };
        var limit = GameLink.Candidate(wireless,plan,[heavy,heavy,heavy],at);
        check(limit is { Mbps:15 } && limit.Improves(heavy,cleanLink,rt,rt) &&
            limit.Limit(wireless,plan,at)==plan with { Mbps=15 },"Measured per-game Wi-Fi relief");
        check(limit != null && !limit.Improves(heavy,cleanLink,rt,rt with { P99=29000 }) &&
            !limit.Improves(heavy,cleanLink with { Video=cleanLink.Video with { Skipped=56 } },rt,rt) &&
            !limit.Improves(heavy,cleanLink with { Video=cleanLink.Video with { Decoder="software" } },rt,rt),
            "Prevent relief based on worse frame pacing, lost frames or decoder changes");
        foreach (var item in new[] { wireless with { Size=1600 }, wireless with { Mbps=20 },
            wireless.ForTransport(null), wireless with { SuperSharp=false }, wireless with { Record=true } })
            check(limit!.Limit(item,plan,at)==plan,"Respect USB, disabled filter, manual video and recordings");
        check(limit!.Limit(wireless,plan,at.AddDays(8))==plan && limit.Limit(wireless,plan,at.AddMinutes(-1))==plan &&
            limit.Limit(wireless,plan with { Size=1280 },at).Mbps==20 &&
            limit.Limit(wireless,plan with { Mbps=10 },at).Mbps==10,"Expire or reject stale or higher caps");
        check(GameLink.Candidate(wireless,plan,[heavy,a,heavy],at)==null &&
            GameLink.Candidate(wireless.ForTransport(null),plan,[heavy,heavy,heavy],at)==null,
            "No extra trial on USB or after one spike");
        check(VideoReading.CompareAdapters([a,a,a],[rt,rt,rt],[500,110,490])==1 &&
            VideoReading.CompareAdapters([a,a,a],[rt,rt with { P99=16000 },rt],[500,110,490])==0,
            "Prefer cheaper adapter only without pacing regression");
        check(VideoReading.CompareAdapters([a,a,a],[rt,rt,rt],[500,110,1100])==null &&
            VideoReading.CompareAdapters([a,a,a],[rt,null,rt],[500,110,490])==null,
            "Reject adapter ranking after drift or missing frame samples");
        GameFilter? Proposed(VideoReading sample,int? cost=300) => VideoReading.Recommend(a,sample,a,cost,true,rt,rt,rt);
        check(Proposed(a)==GameFilter.Upscale && Proposed(a,1100)==GameFilter.Native && Proposed(a,1600)==GameFilter.Original,
            "Cost tiers for 120 FPS");
        check(Proposed(a with { Video = v with { MeanFps = 110 } })==GameFilter.Original &&
            Proposed(a with { Video = v with { P10Fps = 90 } })==GameFilter.Original,"FPS or p10 loss");
        check(Proposed(a,null)==null && Proposed(a with { Video = v with { Transport=new(31,2,19) } })==null &&
            VideoReading.Recommend(a,a,a,200,true,rt,rt,rt with { P95=20000 })==null,"Refuse stale or incomparable trials");
        var links = new Preferences { Options = new() { SuperSharp=true } };
        links.GameLooks["demo.app"] = SharpLook.Presets[2].Look.WithMode(true,GameFilter.Original).WithMode(false,GameFilter.Native);
        check(links.LookFor("demo.app") is { SuperSharp:true,SharpUpscale:false } &&
            !links.LookFor("demo.app",true).SuperSharp && links.LookFor("other.app",true)==links.Options, "Separate USB, Wi-Fi and game");
        links.Options = links.Options with { SuperSharp=false };
        check(!links.LookFor("demo.app").SuperSharp && links.GameLooks["demo.app"].WithMode(true,(GameFilter)12).Limited().Wifi==null,
            "Global off and malformed recommendation");
        check(VideoReading.SharpResult(a, a, a).StartsWith("So với"), "Sharp same stream");
        check(VideoReading.SharpResult(a, a with { Video = v with { MeanFps = 110 } }, a).Contains("Nên thử tắt"), "Sharp regression");
        check(VideoReading.SharpResult(a, a, a with { Video = v with { MeanFps = 90 } }).StartsWith("Chưa"), "Reject unstable references");
        check(VideoReading.SharpResult(a, a with { Video = v with { Transport = new(31, 2, 45) } }, a).StartsWith("Chưa"), "Reject Wi-Fi drift");
        check(VideoReading.SharpResult(a, a with { Trial = trials[3] }, a).StartsWith("Chưa"), "Never mix buffers");
        var guard = new SharpGuard();
        foreach (string change in new[] {"Lite","adaptive","protect","restart"})
        {
            var transition = new SharpBudget();
            for (int n=1;n<=25;n++) transition.Check(n,900,n*.1,120,false,1,true,10,true);
            check(transition.Percentile()==900,"Warm up GPU before " + change);
            transition.Check(change=="restart"?1:26,100,2.6,120,false,1,change!="protect",10,change!="adaptive",change=="Lite");
            check(transition.Percentile()==null,"Discard GPU history after " + change);
        }
        var budget = new SharpBudget();
        var burst = new SharpBudget();
        foreach(var (state,isLite,us,wanted) in new[]{
            (2,false,850,SharpAction.NativeSize),(1,false,1230,SharpAction.Lite),(1,true,1520,SharpAction.Pause),
            (2,false,275,SharpAction.Keep),(1,true,400,SharpAction.Keep)})
        {
            var budget74=new SharpBudget();
            var result=Enumerable.Range(1,32).Select(n=>budget74.Check(n,us,n*.12,120,false,state,true,100,true,isLite))
                .FirstOrDefault(action=>action!=SharpAction.Keep);
            check(result==wanted,"Adaptive 120 Hz GPU ladder "+wanted);
            check(Enumerable.Range(33,50).All(n=>budget74.Check(n,2400,n*.12,120,false,state,false,100,true,isLite)==SharpAction.Keep),
                "Respect disabled GPU protection");
        }
        check(Enumerable.Range(1,24).Count(i=>burst.Check(i,i%4==0?200:1600,i*.12,120,false,2,true)
            ==SharpAction.NativeSize)==1, "Adaptive scale release tolerates brief shader dips");
        check(Enumerable.Range(25,96).All(i=>burst.Check(i,200,i*.12,120,true,2,true)==SharpAction.Keep),
            "Never blame Wi-Fi drops on inexpensive shaders");
        var results = Enumerable.Range(1,14).Select(i => budget.Check(i,1950,i*.14,120,false,2,true)).ToArray();
        check(results.Count(x=>x==SharpAction.NativeSize)==1 && !results.Contains(SharpAction.Pause),"Drop scale first");
        check(Enumerable.Range(15,14).Count(i=>budget.Check(i,1950,i*.14,120,false,1,true)==SharpAction.Pause)==1,
            "Return to original after sustained shader pressure");
        check(!Enumerable.Range(29,60).Any(i=>budget.Check(i,2100,i*.14,120,true,1,false)!=SharpAction.Keep),
            "Manual guard off");
        check(budget.Percentile()==2100 && SharpBudget.Guide(budget.Percentile(),120).Contains("hình gốc"),"High cost guidance");
        budget.Check(89,2100,12.46,120,false,1,true,123);
        check(budget.Percentile()==null,"Discard stale shader history on resize even without mode change");
        for (int i=90;i<=110;i++) budget.Check(i,100,i*.14,120,false,1,true,123);
        check(budget.Percentile()==100,"New viewport warms up independently");
        budget.Check(111,200,15.54,90,false,1,true,123);
        check(budget.Percentile()==null,"Never carry costs across frame budgets");
        for (int i=112;i<=140;i++) budget.Check(i,100,i*.14,120,false,1,true);
        budget.Check(88,2100,25,120,false,1,true);
        check(budget.Percentile()==null && SharpBudget.Guide(null,120).Contains("Chưa đủ"),"Discard stale costs");
        check(SharpBudget.Guide(200,120).Contains("thấp") && SharpBudget.Guide(1200,120).Contains("khung bỏ"),"Cost tiers");
        check(new Options().ProtectSharp && !new Options().SuperSharp, "Guard defaults do not activate the filter");
        var clean = new Options { Hardware = false, Integrated = false, VideoBuffer = 16, Fps = 120, Wireless = true };
        var custom = clean with { SuperSharp = true, SharpStrength = 79, ColorGrade = new(20,10,2,3,4,5),
            ProtectSharp = false, SharpUpscale = false };
        check(custom.ResetSharp() == clean && custom.ResetSharp().ForSharpPlayback() == clean, "Reset only GPU preferences");
        var gpu0 = new GraphicsAdapter("Integrated",new string('1',32),new string('A',16));
        var gpu1 = new GraphicsAdapter("Discrete",new string('2',32),new string('B',16));
        var rebooted = gpu1 with { Luid = new string('C',16) };
        check(GraphicsAdapter.Resolve([gpu1,gpu0],gpu1.Key)==gpu1 && GraphicsAdapter.Resolve([gpu0,rebooted],gpu1.Key)==rebooted,"GPU reorder and reboot");
        check(GraphicsAdapter.Resolve([gpu0],gpu1.Key)==null && GraphicsAdapter.Resolve([gpu0],null)==null &&
            GraphicsAdapter.Resolve([gpu0],"malformed")==null,"GPU removal and automatic mode");
        check(GraphicsAdapter.Resolve([rebooted,gpu1 with { Luid = new string('D',16) }],gpu1.Key)==null,"Ambiguous GPU fallback");
        check(!Enumerable.Range(1, 50).Any(i => guard.Observe(i, 300, i * .15, 120, true)), "Network alone never disables sharpening");
        check(!Enumerable.Range(1, 30).Any(i => guard.Observe(51, 2500, 8 + i * .2, 120, false)), "Ignore stale GPU sample");
        check(!Enumerable.Range(52, 12).Any(i => guard.Observe(i, 2500, 15 + i * 1.1, 120, false)), "Ignore separated spikes");
        check(!Enumerable.Range(64, 14).Any(i => guard.Observe(i, 1800, 96 + i * .2, 60, false)), "Respect 60 FPS budget");
        check(Enumerable.Range(78, 12).Count(i => guard.Observe(i, 1800, 96 + i * .2, 120, false)) == 1, "Sustained GPU cost at 120");
        guard.Reset();
        check(Enumerable.Range(90, 12).Count(i => guard.Observe(i, 1000, 96 + i * .2, 120, true)) == 1, "Earlier protection during skips");
        var stable = new VideoReading(trials[3], v with { P10Fps = 106 }, null);
        var cpu = new VideoReading(trials[2], v with { P10Fps = 104, Decoder = "software" }, null);
        check(VideoReading.Suggest([a, stable, a]) == stable.Trial, "clear gain over both references");
        check(VideoReading.Suggest([a, stable, cpu, a]) == cpu.Trial, "prefer no buffer");
        check(VideoReading.Suggest([a, stable with { Trial = trials[5] }, a]) == null, "16 ms needs larger benefit");
        check(VideoReading.Suggest([a, cpu with { Video = cpu.Video with { Decoder = v.Decoder } }, a]) == null, "same decoder fallback");
        foreach (var wrong in new[] { v with { Texture = "720x1600" }, v with { Transport = new(31,2,17) },
            v with { MeanFps = 10 }, v with { Skipped = 100 }, v with { P10Fps = 113 }, v with { Samples = 4 },
            v with { Environment = new(33,120,35,18) }, v with { Decoder = null } })
            check(VideoReading.Suggest([a, stable, a with { Video = wrong }]) == null, "incomparable reference");
        var pulse = new WindowCadence(new(470,16,17), 58, 2, 8);
        var first = a with { Window = pulse };
        check(VideoReading.Suggest([first, stable with { Window = pulse with { LongGaps = 12 } }, first]) == null, "Windows gaps worsened");
    }
}
