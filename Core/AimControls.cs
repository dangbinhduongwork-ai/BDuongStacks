using System.Text.Json.Serialization;
namespace BDuong;

public sealed record AimKeys(string Toggle = "", string Suspend = "", bool ToggleAds = false)
{
    public static readonly string[] Choices = ["F8","F9","F10","F12","LeftShift","RightShift",
        .. Enumerable.Range('A',26).Select(c=>((char)c).ToString())];
    public bool Assigned(string key) => key.Length>0 && (key==Toggle || key==Suspend);
    public bool Free(Layout map,string key) => Choices.Contains(key) && !map.UsesControl(key) &&
        !map.Nodes.Exists(n=>n.Key==key);
    public bool Valid(Layout map) =>
        (Toggle=="" || Toggle!=Suspend && Free(map,Toggle)) &&
        (Suspend=="" || Free(map,Suspend));
}

public partial record Layout
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public AimKeys? Shortcuts { get; set; }
    public bool ShouldSuspend(string key) => Aim.Suspend && (Shortcuts?.Suspend is {Length:>0} custom
        ? key==custom : key is "LeftCtrl" or "RightCtrl" && !Uses(key));

    public bool ToggleAdsFor(string key) => Shortcuts?.ToggleAds == true && Fps.PairedMouse &&
        key is "Mouse1" or "Mouse2" && key!=FireButton &&
        Nodes.Any(n=>n.Key==key && n.Layer==0 && HeldPoint(n) && !n.Together && !n.Fire) &&
        !Nodes.Any(n=>n.Key==key && n.Layer!=0 && !n.Disabled);
}

public sealed partial class TouchEngine
{
    // Use the independent Free-look contact when the pointer is locked. Never
    // forward the same raw sample to both camera and free look.
    Binding? freeLook;
    bool RouteFree(double dx,double dy)
    {
        if(freeLook is not { } node || !active.TryGetValue(node.Key,out var p)) return false;
        double x=p.X-node.X+dx, y=p.Y-node.Y+dy;
        double length=Math.Sqrt(x*x*Aspect*Aspect+y*y);
        double gain=length>node.Distance ? node.Distance/length : 1;
        Move(node.Key,node.X+x*gain,node.Y+y*gain);
        return true;
    }
}
