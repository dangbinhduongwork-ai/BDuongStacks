namespace BDuong;

public enum WifiMode { Standard, Competitive, Balanced, Quality, CompetitiveHd, Light }

public static class WifiProfiles
{
    public static bool UseWifiMode(this Options o, Device? d) =>
        d is { Online:true, Wireless:true } && o.WifiMode is >=WifiMode.Competitive and <=WifiMode.Light &&
        o.UseOverlay && WifiGuide.Eligible(o.ForTransport(d));

    public static Options ProjectWifi(this Options o) => o with
    {
        WifiActive=true, Integrated=true, Hardware=true, Competition=true,
        VideoBuffer=o.WifiMode switch { WifiMode.Quality=>8, WifiMode.Balanced=>4, _=>0 }
    };

    public static Plan Start(Plan plan, Options o)
    {
        if (!o.Wireless || !o.WifiActive || plan.Fps is not (90 or 120) ||
            o is not { Size:0, Mbps:0, Record:false, Suggestion:null }) return plan;
        bool high=plan.Fps==120;
        return o.WifiMode switch
        {
            WifiMode.Light=>plan with { Size=960,Mbps=10 },
            WifiMode.Competitive=>plan with { Size=1280,Mbps=high?14:12 },
            WifiMode.CompetitiveHd=>plan with { Size=1600,Mbps=high?18:14 },
            WifiMode.Balanced=>plan with { Size=1600,Mbps=high?20:16 },
            WifiMode.Quality=>plan with { Size=1920,Mbps=high?26:22 },
            _=>plan
        };
    }

    // Lower transport demand first. Fixed 120 changes only the bitrate.
    public static Plan? Lighter(Plan p, Options o, bool allowFixed)
    {
        if (!o.WifiActive || !WifiGuide.Eligible(o)) return null;
        if (o.WifiMode==WifiMode.Light && p is { Size:960, Fps:120, Mbps:>8 } &&
            (o.Fps==0 || allowFixed)) return p with { Mbps=8 };
        if (o.Fps==120) return allowFixed && p.Mbps>12
            ? p with { Mbps=p.Mbps switch { >20=>20, >14=>14, _=>12 } } : null;
        if (p.Size>1600) return p with { Size=1600, Mbps=Math.Min(p.Mbps,20) };
        if (p.Size>1280) return p with { Size=1280, Mbps=Math.Min(p.Mbps,14) };
        if (p.Fps==120 && p.Mbps>12) return p with { Mbps=12 };
        if (p.Fps>90) return p with { Fps=90, Mbps=Math.Min(p.Mbps,10) };
        if (p.Fps>60) return p with { Fps=60, Size=Math.Min(p.Size,960), Mbps=Math.Min(p.Mbps,8) };
        return null;
    }
}
