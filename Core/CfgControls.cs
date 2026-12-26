using System.Text.Json;
using System.Text.Json.Serialization;

namespace BDuong;

// Configuration values are data. Never evaluate a CFG expression or use its Tweaks number as executable flags.
public sealed record PanSource(string Toggle, string Suspend, bool Accelerate, int ActivationMs,
    long Tweaks, string FreeKey, double? FreeX, double? FreeY)
{
    public bool Valid() => Toggle is { Length: <= 18 } && Suspend is { Length: <= 18 } && FreeKey is { Length: <= 18 } &&
        new[] { Toggle, Suspend, FreeKey }.All(k => k.All(char.IsAsciiLetterOrDigit)) &&
        FreeX is null or >= 0 and <= 1 && FreeY is null or >= 0 and <= 1 && ActivationMs is >= 0 and <= 1000;
}
public sealed record StickSource(string First, string Second, double Radius1, double Radius2,
    int Speed, int ActivationSpeed, int ActivationMs)
{
    public bool Valid() => First is { Length: <= 18 } && Second is { Length: <= 18 } &&
        First.All(char.IsAsciiLetterOrDigit) && Second.All(char.IsAsciiLetterOrDigit) &&
        Radius1 is >= 0 and <= 1 && Radius2 is >= 0 and <= 1 && Speed is >= 0 and <= 1000 &&
        ActivationSpeed is >= 0 and <= 1000 && ActivationMs is >= 0 and <= 1000;
}

public static partial class LayoutImport
{
    static int Millis(JsonElement c, string field) => (int)Math.Clamp(c.Number(field,0),0,1000);
    static PanSource ReadPan(JsonElement c)
    {
        static double? Fraction(double p) => p is >= 0 and <= 100 ? p/100 : null;
        bool free = c.Child("IsLookAroundEnabled").ValueKind == JsonValueKind.True;
        return new(c.Child("KeyStartStop").ToString() == "F1" ? "F1" : Name(c.Child("KeyStartStop").ToString()),
            Name(c.Child("KeySuspend").ToString()), c.Child("MouseAcceleration").ValueKind == JsonValueKind.True,
            Millis(c,"ActivationTimeMs"), (long)Math.Clamp(c.Number("Tweaks",0),int.MinValue,uint.MaxValue),
            free ? Name(c.Child("KeyLookAround").ToString()) : "", free ? Fraction(c.Number("LookAroundX")) : null,
            free ? Fraction(c.Number("LookAroundY")) : null);
    }
    static StickSource ReadStick(JsonElement c) => new(Name(c.Child("KeySpeedModifier1").ToString()),
        Name(c.Child("KeySpeedModifier2").ToString()), Math.Clamp(c.Number("XRadius1",0)/100,0,1),
        Math.Clamp(c.Number("XRadius2",0)/100,0,1), Millis(c,"Speed"), Millis(c,"ActivationSpeed"), Millis(c,"ActivationTime"));
}

public partial record Layout
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public PanSource? ImportedPan { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StickSource? ImportedStick { get; set; }

    // Called explicitly on the import preview, never on loading a saved layout.
    public string ApplyCfgControls()
    {
        var notes = new List<string>();
        if (ImportedPan is { } pan && Has("Look"))
        {
            Aim = Aim with { UseZone = false, Camera = CameraMode.Classic, Boost = pan.Accelerate ? .25 : 0, Curve = 1 };
            Fps = Fps with { Feel = MouseFeel.Custom };
            string Pick(string key,string fallback)
            {
                if(key.Length==0 || key==fallback) return "";
                if(new AimKeys().Free(this,key)) return key;
                notes.Add($"Giữ {fallback}, phím {key} chưa dùng được.");
                return "";
            }
            var toggle=Pick(pan.Toggle,"F1");
            var suspend=Pick(pan.Suspend,"LeftCtrl");
            if(toggle==suspend) suspend="";
            Shortcuts=new(toggle,suspend);
            notes.Add(pan.Accelerate ? "Điểm gốc, tăng tốc 25% ước lượng." : "Điểm gốc, tuyến tính.");
            if (pan.FreeKey.Length > 0 && pan.FreeX is double x && pan.FreeY is double y)
            {
                if (!Blocked(pan.FreeKey) && !Uses(pan.FreeKey) && Nodes.Count < 64)
                    Nodes.Add(new(pan.FreeKey,x,y,"Free"));
                else notes.Add("Phím nhìn tự do đã dùng hoặc hết chỗ.");
            }
            if (pan.Tweaks != 0 || pan.ActivationMs > 0) notes.Add("Tweaks và thời gian Pan chỉ dùng đối chiếu.");
        }
        if (ImportedStick is { } stick)
            notes.Add($"D-pad gốc · tốc độ {stick.Speed}, kích hoạt {stick.ActivationMs} ms.");
        return string.Join(" ", notes);
    }

    public int GroupCfgTaps()
    {
        int joined = 0;
        foreach (var group in Nodes.GroupBy(n => (n.Key,n.Layer)).ToArray())
        {
            var key = group.Key.Key;
            if (group.Count() is < 2 or > 10 || !group.Any(n => n.Disabled) ||
                group.Any(n => n.SourceId <= 0 || Items[n.SourceId-1].Type != "Tap" || n.Tool != "Tap" || n.Fire) ||
                group.Select(n => (n.X,n.Y)).Distinct().Count() != group.Count()) continue;
            try { JoinAllTouches(Nodes.IndexOf(group.First())); joined++; }
            catch (InvalidDataException) { /* Keep reserved keys and unavailable layers inactive. */ }
        }
        return joined;
    }
}
