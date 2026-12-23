namespace BDuong;

// Session-only measurements. Never mix devices, game contexts or output sizes.
public sealed class SharpCostBoard
{
    public sealed record Context(Device Device,string? Game,GraphicsAdapter Board,string? Requested,
        string Texture,int Viewport,Plan Plan,int Buffer);
    public Context? Last { get; private set; }
    readonly Dictionary<SharpMode,(int Cost,bool Scaled)> costs=new();
    public bool Record(Context context,Options filter,VideoReading first,VideoReading middle,
        VideoReading end,int? microseconds,bool scaled)
    {
        if(microseconds is not >0 || context.Viewport==0 || context.Texture!=middle.Video.Texture ||
            context.Plan.Fps!=middle.Video.Cap || context.Requested!=filter.SharpAdapter ||
            !VideoReading.Comparable(first,middle,end) || SharpModes.Current(filter) is not { } mode ||
            mode==SharpMode.Original || scaled && !filter.SharpUpscale)return false;
        if(Last!=context)costs.Clear();
        Last=context;
        costs[mode]=(microseconds.Value,scaled);
        return true;
    }
    public string Label(SharpMode mode) => costs.TryGetValue(mode,out var t)
        ? $"{t.Cost/1000d:0.000} ms{(t.Scaled?" ↑":"")}" : "—";
}
