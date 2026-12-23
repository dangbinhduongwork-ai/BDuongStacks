namespace BDuong;

// One opt-in, reversible per-game adjustment. Never combine two untested changes.
public sealed record UsbPlayback(int Cap, int Mbps, string Source, string Codec, int Size,
    string? Adapter, GameFilter Mode, DateTimeOffset At)
{
    public string? MeasuredGpu { get; init; }
    public bool Valid => MeasuredGpu is null or { Length:49 } && Cap is 90 or 120 && Mbps is 20 or 24 && Source is "h264" or "h265" &&
        Codec is "h264" or "h265" && Enum.IsDefined(Mode) && Adapter is not { Length:>256 } &&
        (Codec==Source ? Size==1280 : Size==1600);

    public static bool Eligible(Device d, Options o, Plan plan) => o.FastCable(d) && o.SuperSharp &&
        o is { Size:0, Mbps:0, Codec:"h264" or "h265", Fps:0 or 90 or 120 } &&
        plan is { Size:1600, Hardware:true, Fps:90 or 120, Mbps:20 or 24 } && plan.Codec==o.Codec;

    public Plan Apply(Device d, Options o, Plan p, GameFilter? mode, DateTimeOffset now) =>
        Valid && Eligible(d,o,p) && p.Codec==Source && p.Fps==Cap && p.Mbps==Mbps && o.SharpAdapter==Adapter &&
        Mode==mode && At<=now && now-At<=TimeSpan.FromDays(7) ? p with { Codec=Codec, Size=Size } : p;

    public static IEnumerable<UsbPlayback> Alternatives(Plan p, Options o, GameFilter mode,
        string[] encoders, VideoReading reference, RenderReport? render, DateTimeOffset now)
    {
        if (!reference.Usable || render is not { Count:>=100 } frame ||
            reference.Video.Decoder!="d3d11va" || reference.Video.Cap!=p.Fps ||
            reference.Video.Environment?.RequestedMbps!=p.Mbps || reference.Trial!=new VideoTrial(p.Codec,true,0)) yield break;
        string other=p.Codec=="h264" ? "h265" : "h264";
        var candidate=new UsbPlayback(p.Fps,p.Mbps,p.Codec,other,p.Size,o.SharpAdapter,mode,now);
        if (!candidate.Valid) yield break;
        if (encoders.Contains(other)) yield return candidate;
        if (reference.Video.P10Fps<p.Fps*.94 || frame.P99>1_500_000d/p.Fps)
            yield return candidate with { Codec=p.Codec, Size=1280 };
    }

    static bool Texture(string text, int requested, out double aspect)
    {
        aspect=0;
        var fields=text.Split('x');
        if (fields.Length!=2 || !int.TryParse(fields[0],out int w) || !int.TryParse(fields[1],out int h) ||
            Math.Min(w,h)<120 || Math.Abs((long)Math.Max(w,h)-requested)>16) return false;
        aspect=w/(double)h;
        return true;
    }

    public bool Improves(VideoReading before, VideoReading test, VideoReading repeat,
        RenderReport? first, RenderReport? current, RenderReport? last)
    {
        if (!Valid || !VideoReading.Comparable(before,repeat,repeat) || !test.Usable ||
            before.Trial!=new VideoTrial(Source,true,0) || test.Trial!=new VideoTrial(Codec,true,0) ||
            first is not { Count:>=100 } x || current is not { Count:>=100 } y || last is not { Count:>=100 } z ||
            Math.Abs(x.P95-z.P95)>150000d/Cap || Math.Abs(x.P99-z.P99)>300000d/Cap) return false;
        var b=test.Video;
        if (!Texture(before.Video.Texture,1600,out double aspect) || !Texture(b.Texture,Size,out double actual) ||
            Math.Abs(aspect/actual-1)>.025 || b.Cap!=Cap || b.Environment?.RequestedMbps!=Mbps ||
            b.Decoder!="d3d11va" || b.Pc is { Cpu:>=80 } or { Gpu:>=90 }) return false;
        static double Loss(Benchmark v) => v.Skipped/(v.Skipped+v.MeanFps!.Value*v.Samples);
        bool Beats(Benchmark a, RenderReport r) =>
            a.Model==b.Model && a.Environment==b.Environment && a.Cap==Cap && a.Decoder==b.Decoder &&
            Math.Abs(a.Samples-b.Samples)<=2 && b.Transport!.P95<=a.Transport!.P95+1 &&
            b.MeanFps>=a.MeanFps-1 && b.P10Fps>=a.P10Fps && Loss(b)<=Loss(a)+.001 &&
            y.P95<=r.P95+250 && y.P99<=r.P99+500 && y.Submit95<=r.Submit95+150 && y.LongestRun<=r.LongestRun &&
            (b.P10Fps>=a.P10Fps+4 || y.P99<=r.P99*.85 && r.P99-y.P99>=1200 ||
             Size==1600 && y.Submit95<=r.Submit95-500);
        return Beats(before.Video,x) && Beats(repeat.Video,z);
    }
}
