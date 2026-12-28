using BDuong;

static class FrameGuardChecks
{
    public static void Run(Action<bool,string> check)
    {
        var phone = new Phone(34,1080,2400,120,8192,36);
        var cable = new Device("usb","Test","device");
        var wireless = new Device("192.168.7.9:37000","Test","device");
        WifiSteps(check, wireless);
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

    static void WifiSteps(Action<bool,string> check, Device wireless)
    {
        var prior = new Plan(120,1280,12,"h265",false,true);
        var next = prior with { Size=960, Mbps=10 };
        foreach (var tier in new[]{WifiMode.Competitive, WifiMode.CompetitiveHd})
        foreach (int first in new[]{20,28,31,32,33})
        {
            var settings = new Options { WifiMode=tier }.ForPlay(wireless);
            var pacing = new WifiPacing();
            pacing.Record(new(31,8,38),1);
            int due=Math.Max(first,32)+4;
            for(int i=2;i<=due;i++)
            {
                if(i==32) pacing.Record(new(31,8,38),32);
                bool ready=pacing.Observe(i>=first?new(110,10):new(120,0),120,new(42,43,3),i);
                bool confirming=pacing.Confirming120(prior,settings);
                check(confirming==(i>=due-4 && i<due),"Only fresh samples hold the 120 decision");
                if(ready) check(pacing.Relief(prior,settings)==(i<due?null:next),"Never jump straight to 90 across probe boundary");
                if(i==due) check(ready && !confirming,"Bound confirmation to five samples");
            }
            pacing.Observe(new(120,0),120,new(42,43,3),due+1);
            check(!pacing.Confirming120(prior,settings),"Clean video cannot hold the generic policy");
        }
        foreach (string scenario in new[]{"normal","hd","manual","size","rate","balanced","record","one","stale",
            "burst","late","skip","static","busy","unknown","hot-filter","low","reset","inactive"})
        {
            var mode = scenario switch { "hd"=>WifiMode.CompetitiveHd, "balanced"=>WifiMode.Balanced, _=>WifiMode.Competitive };
            var o = new Options { WifiMode=mode }.ForPlay(wireless);
            o = scenario switch
            {
                "manual"=>o with { Fps=120 }, "size"=>o with { Size=1280 }, "rate"=>o with { Mbps=12 },
                "record"=>o with { Record=true }, "inactive"=>new Options(), _=>o
            };
            var p = new WifiPacing();
            if (scenario!="one") p.Record(new(31,8,38),1);
            p.Record(new(31,8,38),32);
            bool ready = false;
            for (int i=0;i<5;i++)
            {
                Sample frame = scenario switch { "skip" when i==1=>new(120,0), "static"=>new(73,7), _=>new(110,10) };
                double time = scenario switch { "late" when i==2=>34.2,"stale"=>80, _=>33 };
                PcLoad? host = scenario switch { "busy"=>new(95,31,3), "unknown"=>null, _=>new(42,43,3) };
                ready=p.Observe(frame,scenario=="low"?90:120,host,time+i,scenario=="one",scenario=="hot-filter");
                if (scenario=="burst" && i==3) break;
            }
            if (scenario=="reset") p.Reset();
            bool valid = scenario is "normal" or "hd";
            check(valid ? ready && p.Relief(prior,o)==next : p.Relief(prior,o)!=next,
                "Wi-Fi competitive 120 loss · "+scenario);
            if (!valid) continue;
            check(p.Relief(prior with { Mbps=14 },o)==prior && p.Relief(next,o)==next with { Fps=90 },
                "Wi-Fi step down preserves the first bitrate step and ultimate 90 fallback");
            var recovery = new WifiRecovery();
            recovery.Begin(prior,next,false);
            check(recovery.FailedStart(next)==prior && recovery.FailedPlan==next,"Wi-Fi failed 960 start");
            recovery = new();
            recovery.Begin(prior,next,false);
            check(recovery.Higher(next,prior,o,true,true,false,false,false)==null &&
                recovery.Higher(next,prior,o,true,true,false,true,false)==next with { Size=1280 },
                "Only recover image size while idle");
            var raised = next with { Size=1280 };
            recovery.Begin(next,raised,true);
            check(recovery.Higher(raised,prior,o,true,true,false,true,false)==prior &&
                recovery.RejectUnstable(raised,56)==next,"Recover bitrate or roll back a bad step");
        }
    }
}
