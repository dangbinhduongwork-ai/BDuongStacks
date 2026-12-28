namespace BDuong;

public enum MouseFeel { Custom, Raw, Precision, Smooth, Competitive, Adaptive, Fine }

public record FpsControls(double RightScale = 1, double Layer1 = 1, double Layer2 = 1, double Smooth = 0,
    string DpiKey = "", int AlternateDpi = 1600, string WalkKey = "", double WalkScale = .5, bool Snap = false)
{
    public MouseFeel Feel { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool CompactLook { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool PairedMouse { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ReserveCombat { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool SingleMouse { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool MatchAspect { get; init; }
    public double HorizontalFactor(double aspect) =>
        MatchAspect && aspect is >= .25 and <= 4 ? (16d / 9) / aspect : 1;
    public bool Worker { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool FireLock { get; init; }
    public FpsControls ForShooter() => this with
    {
        Feel = MouseFeel.Competitive, FireLock = true, LastDirection = true, SteeringMs = 0,
        LookHz = 0, SingleMouse = true, Worker = true, Smooth = 0
    };
    public FpsControls ForFpsSetup() => PairedMouse
        ? this with { FireLock=true, Worker=true, LastDirection=true, SteeringMs=0 }
        : ForShooter();

    public bool LearnRate { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool LearnWorker { get; init; }
    public int LookHz { get; init; }
    public bool LastDirection { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public VerticalGains? Vertical { get; init; }
    public double FireScale { get; init; } = 1;
    public double ScopedFireScale { get; init; } = 1;
    public int AdsMs { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int FireMs { get; init; }
    public int SteeringMs { get; init; }
    public string SprintKey { get; init; } = "";
    public double SprintScale { get; init; } = 1.35;
    public int ActivationMs { get; init; }
    public int StartSwipeMs { get; init; }
    public bool SpeedKey(string key) => key.Length > 0 && (key == WalkKey || key == SprintKey);
    public double PadExtent(double radius) => Math.Min(.30,radius * Math.Max(1,
        Math.Max(WalkKey.Length>0 ? WalkScale : 1,SprintKey.Length>0 ? SprintScale : 1)));
    public static readonly int[] Rates = [0, 60, 90, 120, 144, 240];
    public int ResolveHz(int video) => LookHz != 0 && Rates.Contains(LookHz) ? LookHz :
        Feel is MouseFeel.Competitive or MouseFeel.Fine ? 120 : Math.Clamp(video, 60, 120);
    // The independent RAWINPUT receiver already owns InputGate. The clock still
    // enforces its next deadline and no filtered remainder can be pending.
    public bool DispatchOnDue() => Feel is MouseFeel.Competitive or MouseFeel.Fine or MouseFeel.Raw ||
        Feel == MouseFeel.Custom && Smooth == 0 && PairedMouse && FireLock;
    public double Filter() => Feel switch { MouseFeel.Smooth => .30, MouseFeel.Adaptive => .32, MouseFeel.Custom => Smooth, _ => 0 };
    public static double Factor(MouseFeel feel, Aim aim, double speed) => feel switch
    {
        MouseFeel.Custom => aim.Gain(speed),
        MouseFeel.Adaptive => .72 + .28 * Math.Clamp((speed - 2) / 16, 0, 1),
        MouseFeel.Precision => .6 + .4 * Math.Clamp((speed - 3) / 25, 0, 1),
        _ => 1
    };
    public static readonly string[] Keys = ["F8", "F9", "F10", "F12", "LeftShift", "RightShift", "LeftCtrl", "RightCtrl", "V", "B", "N", "K", "L", "Mouse4", "Mouse5"];
    public bool Takes(string key) => !string.IsNullOrEmpty(key) && (key == DpiKey || SpeedKey(key));

    public bool Valid(Layout l)
    {
        bool Available(string k) => k == "" || Keys.Contains(k) && !l.Modifier(k) && !l.Has(k) &&
            l.SwitchKey != k && !(l.Has("WASD") && l.Pad.Contains(k));
        return Vertical?.Valid() != false && FireScale is >= .1 and <= 3 && ScopedFireScale is >= .1 and <= 3 && AdsMs is >= 0 and <= 250 && FireMs is >= 0 and <= 100 && SteeringMs is >= 0 and <= 80 &&
            Enum.IsDefined(Feel) && Rates.Contains(LookHz) && RightScale is >= .1 and <= 3 && Layer1 is >= .1 and <= 3 && Layer2 is >= .1 and <= 3 &&
            Smooth is >= 0 and <= .5 && WalkScale is >= .1 and <= 3 && SprintScale is >= .1 and <= 3 &&
            ActivationMs is >= 0 and <= 250 && StartSwipeMs is >= 0 and <= 120 && AlternateDpi is >= 100 and <= 32000 &&
            Available(WalkKey) && Available(SprintKey) && Available(DpiKey) &&
            (SprintKey == "" || SprintKey != WalkKey) && !SpeedKey(DpiKey);
    }
}

public sealed partial class TouchEngine
{
    public bool Alternate { get; private set; }
    public int EffectiveDpi => Alternate ? layout.Fps.AlternateDpi : layout.Aim.MouseDpi;
    public bool ModifiedLook => Alternate || Layer != 0 || adsButtons != 0 || HoldingFire("Mouse2") ||
        layout.Fps.PairedMouse && HoldingFire("Mouse1");
    double LayerGain => Layer switch { 1 => layout.Fps.Layer1, 2 => layout.Fps.Layer2, _ => 1 };
}
