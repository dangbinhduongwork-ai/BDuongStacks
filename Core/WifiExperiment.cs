namespace BDuong;

public sealed record WifiVideo(int Size, int Mbps, string Codec, int Buffer)
{
    public static WifiVideo From(Plan p,Options o) => new(p.Size,p.Mbps,p.Codec,VideoPolicy.Buffer(o));
    public bool Valid => Size is 960 or 1280 or 1600 or 1920 && Mbps is >=10 and <=30 &&
        Codec is "h264" or "h265" && Buffer is 0 or 4 or 8;
    public string Label => $"{Codec.ToUpperInvariant()} · {Size} px · {Mbps} Mbps · đệm {Buffer} ms";
}

// Only the network fingerprint is persisted. Never transplant a result to
// a different source plan, game, adapter or sharpening configuration.
public sealed record WifiExperiment(string Key, DateTimeOffset At, int Cap, WifiMode Profile,
    WifiVideo Source, WifiVideo Selected, GameFilter Filter, bool Lite, bool Clean, string? Adapter,
    int Strength, SharpColor Grade, bool RequestedUpscale=true)
{
    public static bool Known(string? key) => key is { Length:20 } && key.All(char.IsAsciiHexDigit);
    public string? MeasuredGpu { get; init; }
    public bool Valid => MeasuredGpu is null or { Length:49 } && Known(Key) && Cap is 90 or 120 && Enum.IsDefined(Profile) && Enum.IsDefined(Filter) &&
        Source is { Valid:true } && Selected is { Valid:true } && Selected.Size<=Source.Size &&
        Selected.Mbps<=Source.Mbps && Adapter is not { Length:>256 } && Strength is >=1 and <=100 &&
        (Filter!=GameFilter.Upscale || RequestedUpscale && !Lite) && Grade==Grade.Limited();
    public bool Fresh(DateTimeOffset now) => Valid && At<=now && now-At<=TimeSpan.FromDays(7);
    public static bool Eligible(Options o,Plan p) => o.SuperSharp && o.UseOverlay && WifiGuide.Eligible(o) &&
        p is { Fps:90 or 120, Hardware:true } && WifiVideo.From(p,o).Valid &&
        (o.UsesWifiProfile || o.VideoBuffer==0);

    public bool Matches(string? key,Options o,Plan p,DateTimeOffset now) =>
        Fresh(now) && key==Key && Eligible(o,p) && p.Fps==Cap && Profile==o.WifiMode &&
        Source==WifiVideo.From(p,o) && o.SharpAdapter==Adapter && o.SharpLite==Lite &&
        o.CleanEdges==Clean && o.SharpUpscale==RequestedUpscale &&
        o.SharpLevel==Strength && o.ColorGrade.Limited()==Grade;
    public static WifiExperiment[] Save(WifiExperiment[]? history,WifiExperiment fresh) =>
        [fresh,..(history??[]).Where(x=>x!=null && x.Key!=fresh.Key && x.Fresh(fresh.At)).Take(3)];

    public static IEnumerable<WifiVideo> Candidates(WifiVideo v,string[] advertised)
    {
        if(!v.Valid) yield break;
        string other=v.Codec=="h264"?"h265":"h264";
        if(advertised.Contains(other)) yield return v with { Codec=other };
        if(v.Mbps>12) yield return v with { Mbps=Math.Max(12,v.Mbps*3/4) };
        foreach(int size in new[]{1600,1280})
            if(size<v.Size) yield return v with { Size=size, Mbps=Math.Min(v.Mbps,size==1280?14:20) };
        if(v.Size==1280 && v.Mbps>=10) yield return v with { Size=960, Mbps=10 };
        foreach(int ms in new[]{0,4,8}) if(ms!=v.Buffer) yield return v with { Buffer=ms };
    }
}

public sealed record WifiTrial(WifiVideo Setting,VideoReading Reading,RenderReport Frames,int? Shader)
{
    public bool Reliable(int cap,GameFilter filter)
    {
        var v=Reading.Video;
        if(!Setting.Valid || !Reading.Usable || Reading.Trial!=new VideoTrial(Setting.Codec,true,Setting.Buffer) ||
            v.Cap!=cap || v.Environment?.RequestedMbps!=Setting.Mbps || v.Decoder!="d3d11va" ||
            v.Pc is { Cpu:>=80 } or { Gpu:>=90 } || Frames is not { Count:>=100,P95:>0,P99:>0,Submit95:>0 } ||
            Frames.P99<Frames.P95 || (filter!=GameFilter.Original && Shader is not >0)) return false;
        var fields=v.Texture.Split('x');
        return fields.Length==2 && int.TryParse(fields[0],out int w) && int.TryParse(fields[1],out int h) &&
            Math.Min(w,h)>=120 && Math.Abs(Math.Max(w,h)-Setting.Size)<=16;
    }

    static double Loss(Benchmark v) => v.Skipped/(v.Skipped+v.MeanFps!.Value*v.Samples);
    static double Aspect(string texture)
    {
        var parts=texture.Split('x');
        return int.Parse(parts[0])/(double)int.Parse(parts[1]);
    }
    bool Beats(WifiTrial reference)
    {
        var a=reference.Reading.Video;
        var b=Reading.Video;
        var x=reference.Frames;
        int extra=Setting.Buffer-reference.Setting.Buffer;
        if(a.Model!=b.Model || Math.Abs(Aspect(a.Texture)/Aspect(b.Texture)-1)>.025 ||
            a.Environment!=(b.Environment! with { RequestedMbps=a.Environment!.RequestedMbps }) ||
            Math.Abs(a.Samples-b.Samples)>2 || b.MeanFps<a.MeanFps-1 || b.P10Fps<a.P10Fps ||
            Loss(b)>Loss(a)+.001 || b.Transport!.P95>a.Transport!.P95+1 ||
            Frames.P95>x.P95+300 || Frames.P99>x.P99+400 || Frames.Submit95>x.Submit95+200 ||
            Frames.LongestRun>x.LongestRun || Shader>reference.Shader+150 || Shader*1d*b.Cap>=180000)
            return false;
        if(extra>0) return Frames.P99+extra*1000+1000<=x.P99 && b.P10Fps>=a.P10Fps+3;
        return extra<0 || b.P10Fps>=a.P10Fps+3 || Frames.P99<=x.P99*.85 && x.P99-Frames.P99>=1200 ||
            b.Transport.P95<=a.Transport.P95-3 && Loss(b)<=Loss(a)-.005;
    }

    public static bool Stable(WifiTrial first,WifiTrial last,int cap,GameFilter mode) =>
        first.Setting==last.Setting && first.Reliable(cap,mode) && last.Reliable(cap,mode) &&
        VideoReading.Comparable(first.Reading,last.Reading,last.Reading) &&
        Math.Abs(first.Frames.P99-last.Frames.P99)<=350000d/cap &&
        Math.Abs(first.Frames.P95-last.Frames.P95)<=180000d/cap;

    public static WifiTrial? Best(WifiTrial first,WifiTrial last,IEnumerable<WifiTrial> trials,
        int cap,GameFilter mode)
    {
        if(!Stable(first,last,cap,mode)) return null;
        return trials.Where(t=>t.Reliable(cap,mode) && t.Setting.Size<=first.Setting.Size &&
                t.Setting.Mbps<=first.Setting.Mbps && t.Beats(first) && t.Beats(last))
            .OrderBy(t=>t.Setting.Buffer).ThenByDescending(t=>t.Reading.Video.P10Fps)
            .ThenBy(t=>t.Frames.P99).ThenByDescending(t=>t.Setting.Size).FirstOrDefault();
    }
}
