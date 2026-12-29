using BDuong;

static class WifiCapChecks
{
    public static void Run(Action<bool,string> check)
    {
        var phone = new Phone(34,1080,2400,120,8192,36) { CurrentHz=120 };
        var d = new Device("192.168.7.9:37000","Demo","device");
        foreach (var (mode, edge, rate) in new[]{
            (WifiMode.Light,960,7),(WifiMode.Competitive,1280,9),(WifiMode.CompetitiveHd,1600,11),
            (WifiMode.Balanced,1600,13),(WifiMode.Quality,1920,18)})
        {
            var stored = new Options { WifiMode=mode, Codec="h265", VideoBuffer=16 };
            var o = stored.ForPlay(d);
            var full = Plan.Pick(phone,o);
            var normal = Plan.Pick(phone with {CurrentHz=60},o);
            check(normal.Fps==60 && normal.Size==edge && normal.Mbps==rate && normal.Codec=="h265", "60 Hz mode "+mode);
            var hot = phone with {BatteryC=43};
            var cooled = Plan.Pick(hot,o);
            check(cooled==full.UnderLoad(hot,o,true) && cooled is {Fps:60,Size:<=1280,Mbps:<=9},
                "Hot launch and in-session fallback agree "+mode);
            check(normal.UnderLoad(hot,o,true).Size<=cooled.Size &&
                Plan.Pick(phone with { RamMb=3072 },o)==cooled, "Constrained phone "+mode);
            var trimmed = full with { Size=960, Mbps=6 };
            check(trimmed.UnderLoad(hot,o,true)==(trimmed with { Fps=60 }), "Heat respects recent Wi-Fi cut");
            var previous=full;
            foreach(int fps in new[]{90,60,45,30})
            {
                var plan = Plan.Pick(phone with {CurrentHz=fps},o);
                check(plan.Fps==fps && plan.Size<=previous.Size && plan.Mbps<=previous.Mbps &&
                    plan.Mbps>=5 && plan.Codec=="h265","Monotonic targets "+mode);
                check(plan==Plan.Pick(phone,o with {Learned=fps}) &&
                    plan==Plan.Pick(phone,o with {LimitDisplay=true,MonitorHz=fps}),"All Auto caps use same table");
                if (fps<=60 && WifiPacing.Reduce(plan,o) is {} next)
                    check(next.Size<plan.Size && next.Mbps<=plan.Mbps && next.Fps==fps,"Low-cap recovery keeps FPS");
                previous=plan;
            }
            foreach(int cap in new[]{30,45,60,90,120})
            {
                var manual=(stored with { Fps=cap, Size=1600, Mbps=22 }).ForPlay(d);
                var chosen=Plan.Pick(hot,manual);
                check(!manual.UsesWifiProfile && chosen.Fps==cap && chosen.Size==1600 && chosen.Mbps==22 &&
                    chosen.UnderLoad(hot,manual,true)==chosen, "No change to manual fields");
            }
        }
    }
}
