using BDuong;

static class FrameGuardChecks
{
    public static void Run(Action<bool,string> check)
    {
        var phone = new Phone(34,1080,2400,120,8192,36);
        var cable = new Device("usb","Test","device");
        var wireless = new Device("192.168.7.9:37000","Test","device");
        var fast = new Options { UsbFast=true }.ForPlay(cable);
        var plan = new Plan(120,1280,18,"h265",false,true);
        foreach (string scenario in new[]{"cpu","gpu","return","idle","busy","group","first","last","clean","unknown",
            "flight","cool","stale","queue","small","invalid","early","reset","heat","heavy","limit","wifi","emulator",
            "fast-start","manual","record","pin","native","rate","original","cap","background","bad-clock","excluded"})
        {
            var guard = new CableFrameGuard();
            Plan? result = null;
            Plan? Tick(int i)
            {
                var device = scenario switch { "wifi"=>wireless, "emulator"=>new("emulator-5554","Test","device"), _=>cable };
                var options = scenario switch
                {
                    "manual"=>fast with { Fps=120 }, "record"=>fast with { Record=true },
                    "pin"=>fast with { Size=1280 }, "native"=>fast with { Size=-1 },
                    "rate"=>fast with { Mbps=14 }, "original"=>new Options(), _=>fast
                };
                var current = scenario switch { "fast-start"=>Plan.Pick(phone,fast), "limit"=>plan with { Size=960 }, "cap"=>plan with { Fps=90 }, _=>plan };
                var host = scenario switch { "unknown"=>(PcLoad?)null, "cool"=>new(70,60,1),
                    "invalid"=>new(99,98,0), "gpu"=>new(30,94,1), _=>new(85,null,1) };
                bool drop = scenario switch { "group"=>i%12>=7, "first"=>i>=12, "last"=>i<12,
                    "clean"=>i!=23, _=>true };
                Sample frame = scenario switch { "flight"=>new(10,1), "small"=>new(118,2),
                    "heavy"=>new(110,10), _=>drop ? new(116,4) : new(120,0) };
                double time = scenario switch { "stale" when i==11=>50, "queue" when i==10=>19.1,
                    "bad-clock" when i==10=>double.NaN, "early"=>0, _=>10 };
                if (scenario=="reset" && i==10) guard.ResetWindow();
                return guard.Observe(device,scenario=="heat" ? phone with { BatteryC=44 } : phone,options,current,
                    frame,host,time+i,scenario=="excluded" && i==14,scenario is not ("busy" or "background") &&
                    (scenario!="idle" || i>=23));
            }
            for (int i=0;i<24;i++) result ??= Tick(i);
            bool valid = scenario is "cpu" or "gpu" or "return" or "idle" or "group";
            if (scenario=="fast-start")
            {
                check(result==Plan.Pick(phone,fast) with { Size=1280, Mbps=19 },"USB Fast Auto preserves 120 from 1600");
                continue;
            }
            check(valid ? result==plan with { Size=960, Mbps=13 } : result==null,"USB 120 mild loss · "+scenario);
            if (result==null) continue;
            check(guard.CompleteStart(result,scenario=="return")==(scenario=="return" ? plan : null) &&
                guard.CompleteStart(result,true)==null,"USB recovery matches the actual candidate once");
            guard.ResetWindow();
            check(Enumerable.Range(30,50).All(i=>Tick(i)==null),"Only one mild adjustment per USB session");
        }
    }
}
