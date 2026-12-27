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
        {
            // No public conversion constant for BlueStacks speed. Expose the
            // estimated travel time and allow overriding it in the editor.
            static int Duration(int speed,int limit) => speed<=0 ? 0 : Math.Clamp((int)Math.Round(1000d/speed),1,limit);
            string Key(string k) => FpsControls.Keys.Contains(k) && !Blocked(k) && !Uses(k) ? k : "";
            string walk=Key(stick.First), sprint=Key(stick.Second);
            if(sprint==walk) sprint="";
            double Scale(double radius,double fallback)=>radius<=0 ? fallback : Math.Clamp(radius/Radius,.1,3);
            Fps=Fps with {WalkKey=walk,SprintKey=sprint,WalkScale=Scale(stick.Radius1,.5),
                SprintScale=Scale(stick.Radius2,1.35), ActivationMs=Math.Min(250,stick.ActivationMs),
                StartSwipeMs=Duration(stick.ActivationSpeed,120),SteeringMs=Duration(stick.Speed,80)};
            notes.Add($"D-pad · chờ {Fps.ActivationMs} ms, đổi hướng ước tính {Fps.SteeringMs} ms.");
            if(walk!=stick.First || sprint!=stick.Second) notes.Add("Cần chọn lại phím tốc độ.");
        }
        return string.Join(" ", notes);
    }

    // Only offer a swap for two distinct, unambiguous points from the original CFG.
    public bool CanPairCfgMouse(int panId)
    {
        if (panId < 1 || panId > Items.Count || Items[panId - 1].Type != "Pan" ||
            !Nodes.Any(n => n.SourceId == panId && !n.Disabled && n.Key == "Look")) return false;
        var pair = Nodes.Where(n => n.Layer == 0 && n.Key is "Mouse1" or "Mouse2").ToArray();
        if (pair.Length != 2 || pair[0].Key == pair[1].Key || pair.Any(n => !HeldPoint(n) || n.Together) ||
            (pair[0].X, pair[0].Y) == (pair[1].X, pair[1].Y)) return false;
        var fire = pair.FirstOrDefault(n => n.SourceId == panId);
        return fire != null && (fire.Fire || fire.Key == "Mouse1") &&
            pair.Any(n => n.SourceId > 0 && n.SourceId <= Items.Count && Items[n.SourceId - 1].Type == "Tap" && !n.Fire);
    }

    public void QuickCfgFps(int panId, bool useSource)
    {
        if (!Has("WASD") || !CanPairCfgMouse(panId))
            throw new InvalidDataException("Cần một D-pad và hai điểm chuột độc lập.");
        var next = Read(Export());
        if (useSource) next.ApplyCfgControls();
        next.PairMouse(!next.Fps.PairedMouse || next.FireButton == "Mouse2");
        next.Fps = next.Fps.ForShooter() with { Feel = MouseFeel.Custom, ActivationMs = 0, StartSwipeMs = 0,
            ReserveCombat = true, LookHz = next.Fps.LookHz == 0 ? 120 : next.Fps.LookHz };
        next.Aim = next.Aim.Balanced() with { Camera = CameraMode.Adaptive };
        next.CheckBindings();
        if (!new TouchEngine(next, static _ => { }).CameraArea.Usable)
            throw new InvalidDataException("Vùng lia chồng lên điều khiển khác. Chọn lại vị trí thủ công.");
        CopyFrom(next);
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
