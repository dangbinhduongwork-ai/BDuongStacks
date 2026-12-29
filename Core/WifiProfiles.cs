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

    // Aim for a lighter stream at lower Auto caps. Only reduce the active
    // demand on thermal fallback, even if congestion already trimmed the link.
    static Plan LowRate(Plan plan, WifiMode mode, bool limited)
    {
        (int width, int rate) = (mode, plan.Fps) switch
        {
            (WifiMode.Light, 60) => (960, 7),
            (WifiMode.Light, _) => (960, 5),
            (WifiMode.Competitive, 60) => (1280, 9),
            (WifiMode.Competitive, 45) => (960, 7),
            (WifiMode.Competitive, _) => (960, 5),
            (WifiMode.CompetitiveHd, 60) => (1600, 11),
            (WifiMode.CompetitiveHd, 45) => (1280, 8),
            (WifiMode.CompetitiveHd, _) => (1280, 6),
            (WifiMode.Balanced, 60) => (1600, 13),
            (WifiMode.Balanced, 45) => (1280, 9),
            (WifiMode.Balanced, _) => (1280, 7),
            (WifiMode.Quality, 60) => (1920, 18),
            (WifiMode.Quality, 45) => (1600, 10),
            (WifiMode.Quality, _) => (1600, 9),
            _ => (plan.Size, plan.Mbps)
        };
        if (limited) { width = Math.Min(width, 1280); rate = Math.Min(rate, 9); }
        return plan with { Size = Math.Min(plan.Size, width), Mbps = Math.Min(plan.Mbps, rate) };
    }

    internal static Plan Cool(Plan current, Options o) =>
        LowRate(current with { Fps = Math.Min(current.Fps, 60) }, o.WifiMode, true);

    public static Plan Start(Plan plan, Options o, bool limited = false)
    {
        if (!o.UsesWifiProfile ||
            o is not { Size:0, Mbps:0, Record:false, Suggestion:null }) return plan;
        if (plan.Fps is 30 or 45 or 60 && o.Fps == 0) return LowRate(plan, o.WifiMode, limited);
        if (plan.Fps is not (90 or 120)) return plan;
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
        if (p.Fps<=60)
        {
            if (p.Size>1280) return p with { Size=1280, Mbps=Math.Min(p.Mbps,9) };
            if (p.Size>960) return p with { Size=960, Mbps=Math.Min(p.Mbps,7) };
            return null;
        }
        if (p.Size>1600) return p with { Size=1600, Mbps=Math.Min(p.Mbps,20) };
        if (p.Size>1280) return p with { Size=1280, Mbps=Math.Min(p.Mbps,14) };
        if (p.Fps==120 && p.Mbps>12) return p with { Mbps=12 };
        if (p.Fps>90) return p with { Fps=90, Mbps=Math.Min(p.Mbps,10) };
        if (p.Fps>60) return p with { Fps=60, Size=Math.Min(p.Size,960), Mbps=Math.Min(p.Mbps,8) };
        return null;
    }
}
