namespace BDuong;

public record FpsControls(double RightScale = 1, double Layer1 = 1, double Layer2 = 1, double Smooth = 0,
    string DpiKey = "", int AlternateDpi = 1600, string WalkKey = "", double WalkScale = .5, bool Snap = false)
{
    public static readonly string[] Keys = ["F8", "F9", "F10", "F12", "LeftShift", "RightShift", "LeftCtrl", "RightCtrl", "V", "B", "N", "K", "L", "Mouse4", "Mouse5"];
    public bool Takes(string key) => !string.IsNullOrEmpty(key) && (key == DpiKey || key == WalkKey);

    public bool Valid(Layout l)
    {
        bool Available(string k) => k == "" || Keys.Contains(k) && !l.Modifier(k) && !l.Has(k) &&
            l.SwitchKey != k && !(l.Has("WASD") && l.Pad.Contains(k));
        return RightScale is >= .1 and <= 3 && Layer1 is >= .1 and <= 3 && Layer2 is >= .1 and <= 3 &&
            Smooth is >= 0 and <= .5 && WalkScale is >= .1 and <= 1 && AlternateDpi is >= 100 and <= 32000 &&
            Available(WalkKey) && Available(DpiKey) && (DpiKey == "" || DpiKey != WalkKey);
    }
}

public sealed partial class TouchEngine
{
    public bool Alternate { get; private set; }
    public int EffectiveDpi => Alternate ? layout.Fps.AlternateDpi : layout.Aim.MouseDpi;
    double LookMultiplier => (pressed.Contains("Mouse2") ? layout.Fps.RightScale : 1) *
        (Layer switch { 1 => layout.Fps.Layer1, 2 => layout.Fps.Layer2, _ => 1 });
}
