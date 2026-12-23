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
            { Mouse=new(time,time,time,120,1,0,240){Setup=MouseSetup.From(setup),PacketHz=1000,DispatchHz=120} };
        string Read(PlayRun row)=>PlayOptimization.MouseReport(setup,phone,plan,165,"1600x720",[row],now);
        check(Read(item).Contains("USB đã chơi") && Read(item).Contains("Mô phỏng"),"Separate history from simulation");
        foreach(var stale in new[]{item with {MonitorHz=60},item with {Texture="1280x576"},item with {Ended=now.AddDays(-31)},
            item with {Ended=now.AddMinutes(1)},item with {Video=plan with {Mbps=14}},item with {Mouse=null},
            item with {Video=plan with {Hardware=false}}})
            check(!Read(stale).Contains("USB đã chơi"),"No stale mouse latency");
    }
}
