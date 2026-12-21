namespace BDuong;

// A transport-specific ceiling, never a reason to raise bitrate, FPS or resolution.
public sealed record GameLink(int Cap, int Size, string Codec, int Mbps, DateTimeOffset At)
{
    public bool Valid => Cap is 90 or 120 && Size is 1280 or 1600 or 1920 &&
        Codec is "h264" or "h265" or "av1" && Mbps is >=14 and <=20;

    public Plan Limit(Options settings, Plan plan, DateTimeOffset now) =>
        Valid && At <= now && now-At <= TimeSpan.FromDays(7) && WifiGuide.Eligible(settings) &&
        settings.SuperSharp && settings.UseOverlay && plan.Fps == Cap && plan.Size == Size &&
        plan.Codec == Codec && plan.Mbps > Mbps ? plan with { Mbps = Mbps } : plan;

    static bool Strained(VideoReading reading)
    {
        var v = reading.Video;
        return reading.Usable && v.Transport is { ValidProbe:true } echo &&
            (echo.P95 >= 20 || echo.P95-echo.Median >= 10) &&
            v.Skipped >= .02*(v.Skipped + v.MeanFps*v.Samples) &&
            v.Pc is not ({ Cpu: >=80 } or { Gpu: >=90 });
    }

    public static GameLink? Candidate(Options settings, Plan plan, IReadOnlyList<VideoReading> rows, DateTimeOffset now)
    {
        if (rows.Count!=3 || !WifiGuide.Eligible(settings) || !settings.UseOverlay ||
            !VideoReading.Comparable(rows[0],rows[1],rows[2]) || rows.Any(r=>!Strained(r) ||
            r.Video.Environment?.RequestedMbps!=plan.Mbps || r.Video.Codec!=plan.Codec || r.Video.Cap!=plan.Fps) ||
            WifiPacing.Reduce(plan,settings,true) is not { } lighter || lighter.Mbps>=plan.Mbps ||
            lighter.Fps!=plan.Fps || lighter.Size!=plan.Size) return null;
        var link = new GameLink(plan.Fps,plan.Size,plan.Codec,lighter.Mbps,now);
        return link.Valid ? link : null;
    }

    public bool Improves(VideoReading baseline, VideoReading other, RenderReport? before, RenderReport? after)
    {
        var a = baseline.Video;
        var b = other.Video;
        if (!Valid || !Strained(baseline) || !other.Usable || a.Environment == null ||
            b.Environment != (a.Environment with { RequestedMbps=Mbps }) || a.Environment.RequestedMbps<=Mbps ||
            baseline.Trial != other.Trial || a.Model!=b.Model || a.Texture!=b.Texture || a.Decoder!=b.Decoder ||
            a.Cap!=Cap || b.Cap!=Cap || a.Codec!=Codec || Math.Abs(a.Samples-b.Samples)>2 ||
            before is not { Count:>=60 } x || after is not { Count:>=60 } y ||
            y.P95>x.P95*1.05 || y.P99>x.P99*1.10 || b.Pc is { Cpu:>=80 } or { Gpu:>=90 }) return false;
        static double Dropped(Benchmark v) => v.Skipped/(v.Skipped+v.MeanFps!.Value*v.Samples);
        return b.MeanFps>=a.MeanFps-1 && b.P10Fps>=a.P10Fps-1 && b.Transport!.P95<=a.Transport!.P95+2 &&
            Dropped(b)<=Dropped(a)-.01 && (b.P10Fps>=a.P10Fps+3 || b.Transport.P95<=a.Transport.P95-3);
    }
}
