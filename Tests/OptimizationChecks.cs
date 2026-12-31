using BDuong;

static class OptimizationChecks
{
    public static void Run(Action<bool,string> check,VideoReading a,RenderReport rt)
    {
        var before=new Options { ProtectSharp=false, WifiAimAuto=true };
        var usb=new Device("demo","phone","device");
        var wifi=usb with { Serial="network:1234" };
        var c=PlayOptimization.Trial(usb,before)!;
        var w=PlayOptimization.Trial(wifi,before)!;
        check(c==before with { SuperSharp=true,ProtectSharp=true,UsbFast=true } &&
            w==before with { SuperSharp=true,ProtectSharp=true,WifiMode=WifiMode.Competitive } &&
            before is { SuperSharp:false, ProtectSharp:false },"Preview must isolate transport and settings");
        foreach(var invalid in new[]{before with { Uhid=true },before with { Record=true },before with { Mapped=false }})
            check(PlayOptimization.Trial(usb,invalid)==null,"Respect other input or recording modes");
        foreach(var manual in new[]{before with { Fps=60 },before with { VideoBuffer=4 },before with { Mbps=10 },
            before with { Size=1280 },before with { Preset=VideoPreset.Light },before with { Codec="av1" }})
            foreach(var d in new[]{usb,wifi})
                check(PlayOptimization.Trial(d,manual)==manual with { SuperSharp=true,ProtectSharp=true },
                    "Preserve explicit fields");
        check(PlayOptimization.Restore(before,w,w with { Audio=false,Glass=42 })==before with { Audio=false,Glass=42 } &&
            PlayOptimization.Restore(before,w,w with { WifiMode=WifiMode.Quality })==null,"Scoped undo and stale field protection");
        var stable=a with { Video=a.Video with { P10Fps=111 } };
        var gun = ShooterProfile.Prepare(new Layout());
        gun.PairMouse(true);
        var trialPlan = new Plan(120,1600,20,"h264",false,true);
        var stamp = DateTimeOffset.UtcNow;
        var network = new WifiExperiment(new string('C',20),stamp,120,WifiMode.Standard,
            new(1600,20,"h264",0),new(1280,16,"h265",4),GameFilter.Native,false,true,null,20, new());
        var alternate = new UsbPlayback(120,20,"h264","h265",1600,null,GameFilter.Native,stamp);
        var wifiPlan = PlayProposal.Describe(true,trialPlan,0,GameFilter.Native,w,gun,network,alternate);
        check(wifiPlan.Stream.Contains("1280 px · H265 · 16 Mbps · đệm 4 ms") &&
            wifiPlan.Tradeoff.Contains("giảm chi tiết") && wifiPlan.Tradeoff.Contains("Đệm tăng") &&
            wifiPlan.Controls.Contains("phải bắn, trái ngắm"),"Summarize Wi-Fi alternative separately from filtered baseline");
        gun.PairMouse(false);
        var usbPlan = PlayProposal.Describe(false,trialPlan,0,GameFilter.Native,c,gun,network,alternate);
        check(usbPlan.Stream.Contains("1600 px · H265 · 20 Mbps · đệm 0 ms") &&
            usbPlan.Controls.Contains("trái bắn, phải ngắm"),"Separate USB trial and left-handed controls");
        var noFire = gun with { Nodes=gun.Nodes.Where(n=>!n.Fire).ToList() };
        check(PlayProposal.Describe(false,trialPlan,0,GameFilter.Native,c,noFire).Controls.Contains("tùy chỉnh"),
            "Never infer a paired role from a missing fire key");
        var originalPlan = PlayProposal.Describe(true,trialPlan,0,GameFilter.Original,w,gun,network,alternate);
        check(originalPlan.Filter.Contains("Gốc") && originalPlan.Stream.Contains("H264 · 20 Mbps"),
            "Ignore a plan measured using a different filter");
        var limitPlan = PlayProposal.Describe(true,trialPlan,0,GameFilter.Native,w,gun,
            limit:new(120,1600,"h264",16,stamp));
        check(limitPlan.Stream.Contains("16 Mbps") && limitPlan.Tradeoff.Contains("7 ngày"),
            "Report an applicable wireless bitrate ceiling");
        var drop=stable with {Video=stable.Video with {P10Fps=109}};
        RenderReport?[] goodTiming = [rt,rt,rt];
        check(PlayOptimization.PreferOriginal([stable,drop,stable],goodTiming,165,120) &&
            !PlayOptimization.PreferOriginal([drop,drop,stable],goodTiming,165,120) &&
            !PlayOptimization.PreferOriginal([stable,drop,stable],goodTiming,90,120) &&
            !PlayOptimization.PreferOriginal([stable,drop,stable],[rt,null,rt],165,120) &&
            !PlayOptimization.PreferOriginal([stable,stable,stable],goodTiming,165,120),
            "Prefer original only for a verified 120 FPS threshold crossing");
        check(PlayOptimization.PreferOriginal([stable,stable,stable],[rt,rt with {P99=16668},rt],165,120) &&
              !PlayOptimization.PreferOriginal([stable,stable,stable],[rt,rt with {P99=16667},rt],165,120),
              "Two budget boundary for the middle trial");
        check(!PlayOptimization.PreferOriginal([stable,drop with { Video=drop.Video with {Texture="other"} },stable],
              goodTiming,165,120),"Never compare mismatched textures");
        var steady = stable with {Video=stable.Video with {MeanFps=118,P10Fps=115,Skipped=3}};
        PlayReview Compare(VideoReading b,RenderReport? middle,int? us=210,bool wifi=false) =>
            PlayReview.Compare([steady,b,steady],[rt,middle,rt],165,120,us,wifi);
        var comparison=Compare(steady,rt);
        check(!comparison.PreferOriginal && comparison.Summary.Contains("Còn dư địa") &&
            comparison.Summary.Contains("p99 dựng 0 ms"),"Three aligned windows clear strict 120 criteria");
        foreach (var weak in new[]{steady with {Video=steady.Video with {P10Fps=111}},
            steady with {Video=steady.Video with {Skipped=9}},
            steady with {Video=steady.Video with {MeanFps=114.9}}})
            check(Compare(weak,rt).PreferOriginal,"Both controls qualify but B loses 120 margin");
        check(!Compare(steady with {Video=steady.Video with {P10Fps=112,Skipped=8}},rt).PreferOriginal &&
            Compare(steady,rt with {LongestRun=3}).PreferOriginal &&
            !Compare(steady,rt with {LongestRun=2}).PreferOriginal,
            "Preserve 120 at the p10 boundary, consider stalls hidden by p99");
        check(!PlayReview.Compare([steady,stable,stable],goodTiming,165,120,100,true).PreferOriginal &&
            !PlayReview.Compare([steady,stable,steady],goodTiming,90,120,100,true).PreferOriginal &&
            !PlayReview.Compare([steady,stable,steady],goodTiming,165,90,100,false).PreferOriginal &&
            !PlayReview.Compare([steady,stable,steady],[rt,rt,rt with {P99=25000}],165,120,100,false).PreferOriginal,
            "Never infer headroom from one control, limited displays or a shifting baseline");
        check(!Compare(stable,null).PreferOriginal && !Compare(stable,rt,null).PreferOriginal &&
            !Compare(stable with {Video=stable.Video with {Texture="mismatch"}},rt).PreferOriginal &&
            !Compare(stable,rt with {P99=0}).PreferOriginal && !Compare(stable,rt with {P95=13000}).PreferOriginal &&
            !PlayReview.Compare([],[],165,120,300,true).PreferOriginal,"Incomplete readings are inconclusive");
        var airLoss=stable with { Video=stable.Video with {Transport=new(31,5,30),Skipped=15} };
        string Advice(bool wifi,int us,VideoReading v)=>PlayReview.Compare([v,v,v],goodTiming,165,120,us,wifi).Summary;
        check(Advice(true,100,airLoss).Contains("Wi-Fi") && !Advice(false,100,airLoss).Contains("Wi-Fi") &&
            Advice(true,820,airLoss).Contains("Lite") &&
            Advice(true,820,airLoss with {Video=airLoss.Video with {Pc=new(82,45,1)}}).Contains("Tải PC cao"),
            "Separate PC, shader budget and Wi-Fi symptoms");
        var score=PlayOptimization.Snapshot(stable,rt,250,c,240,"Wi-Fi");
        check(score.Contains("3% thời gian khung") && score.Contains("240 Hz") && score.Contains("p10 111") &&
            !PlayOptimization.Snapshot(stable,null,250,c,240,"USB").Contains("p10"),"Measured cost share and cap summary");
        check(!PlayOptimization.Assess(stable with {Video=stable.Video with {P10Fps=109}},rt,233,165,120).StartsWith("Đạt") &&
            PlayOptimization.Assess(stable with {Video=stable.Video with {P10Fps=110}},rt,233,165,120).StartsWith("Đạt"),
            "Require p10 of at least 110 for 120 target");
        check(PlayOptimization.UnsteadyTail(rt,rt with {P99=24000},rt,120) &&
            !PlayOptimization.UnsteadyTail(rt,rt with {P99=24000},rt with {P99=22000},120) &&
            !PlayOptimization.UnsteadyTail(rt,null,rt,120),"Compare tail to both bookends");
        check(PlayOptimization.Assess(stable,rt,233,165,120).StartsWith("Đạt") &&
            !PlayOptimization.Assess(stable,rt,233,60,120).StartsWith("Đạt") &&
            !PlayOptimization.Assess(stable,rt,233,0,120).StartsWith("Đạt") &&
            !PlayOptimization.Assess(stable,rt,233,144,0).StartsWith("Đạt") &&
            !PlayOptimization.Assess(a,rt,233,165,120).StartsWith("Đạt") &&
            !PlayOptimization.Assess(stable,rt with {P99=17000},233,165,120).StartsWith("Đạt") &&
            !PlayOptimization.Assess(stable,null,null,165,120).StartsWith("Đạt"),"Require real playback and matching 120 target");
        var setup=ShooterProfile.Prepare(new Layout());
        var phone=new Phone(33,2400,1080,120,8000,33);
        var plan=new Plan(120,1600,20,"h264",false,true);
        var now=DateTimeOffset.UtcNow;
        var net=new string('B',20);
        PlayReference? Reference(Device target,Layout mouse,string? key,string gpu="A") =>
            PlayReference.Capture("demo.game",target,key,phone,new string(gpu[0],49),mouse,c with { MonitorHz=165 },
                1920<<16|1080,plan,true,[stable,stable,stable],rt,235,now);
        var basis=Reference(usb,setup,null)!;
        var air=Reference(wifi,setup,net)!;
        check(basis.Valid && air.Valid && basis.Key!=air.Key && Reference(wifi,setup,null)==null &&
            Reference(wifi,setup,new string('C',20))!.Key!=air.Key && Reference(usb,setup,null,"B")!.Key!=basis.Key,
            "Match game benchmark to adapter, cable or network");
        check(Reference(usb,setup with {Fps=setup.Fps with {LookHz=240}},null)!.Key!=basis.Key &&
            Reference(usb,setup with {Aim=setup.Aim with {MouseDpi=3200}},null)!.Key!=basis.Key,
            "Mouse rate and DPI invalidate previous benchmark");
        var references=air.Save(basis.Save(null));
        check(basis.Compare(references).Contains("p10") && basis.Save(references).Length==2 &&
            (basis with {At=now.AddDays(8)}).Compare(references).Contains("Chưa") &&
            (basis with {At=now.AddSeconds(-1)}).Compare(references).Contains("Chưa"),"Reject stale and future comparisons");
        var grade=new SharpLook(20,default){ References=[..references,basis with {Key="invalid"}] };
        var copy=System.Text.Json.JsonSerializer.Deserialize<SharpLook>(System.Text.Json.JsonSerializer.Serialize(grade));
        check(copy.Limited().References!.SequenceEqual(references),"Bounded per-game baseline persistence");
        var time=new Latency(130,1,2){ P99=3 };
        PlayRun item=new(Guid.NewGuid(),now,phone,165,plan,"1600x720",60,new(59,117,114,1,1,0),34,5,null)
            { Continuous=true, Mouse=new(time,time,time,120,1,0,240){Setup=MouseSetup.From(setup),PacketHz=1000,DispatchHz=120} };
        PlayEvidenceChecks.Run(check,setup,item,now);
        string Read(PlayRun row)=>PlayOptimization.MouseReport(setup,phone,plan,165,"1600x720",[row],now);
        check(Read(item).Contains("120 Hz · X") && Read(item).Contains("240 Hz · X") &&
            !PlayOptimization.MouseReport(setup,phone,plan,165,item.Texture,[item],now,new PlayerMode(true,4))
                .Contains("USB đã chơi"),"Virtual X/Y comparisons independent of an unmatched player");
        check(Read(item).Contains("USB đã chơi") && Read(item).Contains("Mô phỏng") && Read(item).Contains("Đảo chéo với 4 điểm chạm"),"Separate history from simulation");
        foreach(var stale in new[]{item with {MonitorHz=60},item with {Texture="1280x576"},item with {Ended=now.AddDays(-31)},
            item with {Ended=now.AddMinutes(1)},item with {Video=plan with {Mbps=14}},item with {Mouse=null},
            item with {Video=plan with {Hardware=false}}})
            check(!Read(stale).Contains("USB đã chơi"),"No stale mouse latency");
    }
}
