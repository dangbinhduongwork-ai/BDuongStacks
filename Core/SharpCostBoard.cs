namespace BDuong;

// Session-only measurements. Never mix devices, game contexts or output sizes.
public sealed class SharpCostBoard
{
    public sealed record Context(Device Device,string? Game,GraphicsAdapter Board,string? Requested,
        string Texture,int Viewport,Plan Plan,int Buffer);
    public Context? Last { get; private set; }
    readonly Dictionary<SharpMode,(int Cost,bool Scaled,double Fps,double Loss,double? P99)> costs=new();
    public bool Record(Context context,Options filter,VideoReading first,VideoReading middle,
        VideoReading end,int? microseconds,bool scaled,RenderReport?[]? timing=null)
    {
        if(microseconds is not (>0 and <1000000) || context.Viewport==0 || context.Texture!=middle.Video.Texture ||
            context.Plan.Fps!=middle.Video.Cap || context.Requested!=filter.SharpAdapter ||
            !VideoReading.Comparable(first,middle,end) || SharpModes.Current(filter) is not { } mode ||
            mode==SharpMode.Original || scaled && !filter.SharpUpscale)return false;
        if(Last!=context)costs.Clear();
        Last=context;
        static double Loss(Benchmark b) => 100d*b.Skipped/(b.Samples*b.MeanFps!.Value+b.Skipped);
        var a=first.Video; var b=middle.Video; var c=end.Video;
        double delta=b.MeanFps!.Value-(a.MeanFps!.Value+c.MeanFps!.Value)/2;
        double loss=Loss(b)-(Loss(a)+Loss(c))/2;
        double? p99 = timing is [{ Count: >=100, P99: >0 } x, { Count: >=100, P99: >0 } y, { Count: >=100, P99: >0 } z] &&
            x.P95 > 0 && y.P95 > 0 && z.P95 > 0 && x.P99>=x.P95 && y.P99>=y.P95 && z.P99>=z.P95 &&
            Math.Abs(x.P99-z.P99)<=500000d/context.Plan.Fps
            ? (y.P99-(x.P99+(double)z.P99)/2)/1000 : null;
        costs[mode]=(microseconds.Value,scaled,delta,loss,p99);
        return true;
    }

    public string? Impact(SharpMode? selected)
    {
        if (Last is not { Plan.Fps:>0 } scene || selected is not { } mode ||
            !costs.TryGetValue(mode,out var t)) return null;
        double frame=1000d/scene.Plan.Fps;
        return $"Lọc p95 {t.Cost/1000d:0.000} ms · {t.Cost/(10*frame):0.#}% của {frame:0.##} ms mỗi khung."+
            $"\nBật so với trung bình hai lượt Gốc · {t.Fps:+0.0;-0.0;0} FPS · bỏ {t.Loss:+0.00;-0.00;0} điểm %"+
            (t.P99 is double ms ? $" · khoảng khung p99 {ms:+0.00;-0.00;0} ms" : "")+".";
    }
    // Keep the manual choice. Only compare measured profiles in the
    // current context and leave headroom for decode, compose and present.
    public string? Hint(SharpMode? current)
    {
        if (Last is not { Plan.Fps:>0 } scene || current is not { } mode ||
            !costs.TryGetValue(mode,out var selected) || costs.Count<2) return null;
        double share=(double)selected.Cost*scene.Plan.Fps/10000d;
        if(share<12)return null;
        var best=costs.OrderBy(x=>x.Value.Cost).ThenBy(x=>x.Key).First();
        if((double)best.Value.Cost*scene.Plan.Fps>=180000)
            return "Các mức đã đo đều tốn từ 18% thời gian một khung. Thử Gốc khi khung hình không đều.";
        if(best.Value.Cost>selected.Cost*.8)return null;
        string name=best.Key switch
        {
            SharpMode.Lite=>"Lite", SharpMode.Competitive=>"FPS Competitive",
            SharpMode.Adaptive=>"Thích ứng", _=>"Ultra Sharp"
        };
        return $"Mức đang chọn dùng {share:0.#}% thời gian một khung cho bộ lọc. Thử {name} để giảm khoảng "+
            $"{(selected.Cost-best.Value.Cost)/1000d:0.000} ms lọc p95. Kiểm tra lại FPS và chi tiết hình.";
    }

    public string Label(SharpMode mode) => costs.TryGetValue(mode,out var t)
        ? $"{t.Cost/1000d:0.000} ms{(t.Scaled?" ↑":"")}" : "—";
}
