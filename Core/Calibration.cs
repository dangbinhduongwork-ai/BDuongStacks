using System.Text.Json.Serialization;

namespace BDuong;

// Only camera controls are exchanged. Neither key bindings nor scripts are stored in a slot.
public sealed record MousePreset(Aim Aim, double X, double Y, double Right, double One, double Two,
    MouseFeel Feel, int Rate, bool Worker, bool Learn, double Smooth, bool LearnWorker = false, int AdsMs = 0, double FireScale = 1, double ScopedFireScale = 1, bool MatchAspect = false, VerticalGains? Vertical = null)
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public int FireMs { get; init; }
    public static MousePreset From(Layout map) => new(map.Aim, map.SensitivityX, map.SensitivityY,
        map.Fps.RightScale, map.Fps.Layer1, map.Fps.Layer2, map.Fps.Feel, map.Fps.LookHz, map.Fps.Worker, map.Fps.LearnRate, map.Fps.Smooth, map.Fps.LearnWorker, map.Fps.AdsMs, map.Fps.FireScale, map.Fps.ScopedFireScale, map.Fps.MatchAspect, map.Fps.Vertical) { FireMs = map.Fps.FireMs };

    public bool Valid() => FireMs is >= 0 and <= 100 && Vertical?.Valid() != false && Aim?.Valid() == true && X is >= .1 and <= 5 && Y is >= .1 and <= 5 &&
        Right is >= .1 and <= 3 && One is >= .1 and <= 3 && Two is >= .1 and <= 3 &&
        FireScale is >= .1 and <= 3 && ScopedFireScale is >= .1 and <= 3 && AdsMs is >= 0 and <= 250 && Enum.IsDefined(Feel) && FpsControls.Rates.Contains(Rate) && Smooth is >= 0 and <= .5;

    public void Apply(Layout map)
    {
        if (!Valid()) throw new ArgumentOutOfRangeException(nameof(MousePreset));
        var prior = From(map);
        if (this == prior) return;
        map.PreviousMouse = prior;
        map.Aim = Aim;
        map.SensitivityX = X;
        map.SensitivityY = Y;
        map.Fps = map.Fps with
        {
            MatchAspect = MatchAspect, Vertical = Vertical,
            RightScale = Right,
            AdsMs = AdsMs, FireMs = FireMs, FireScale = FireScale, ScopedFireScale = ScopedFireScale,
            Layer1 = One,
            Layer2 = Two,
            Feel = Feel,
            LookHz = Rate,
            Worker = Worker,
            LearnRate = Learn,
            LearnWorker = LearnWorker,
            Smooth = Smooth
        };
    }
}

public partial record Layout
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public MousePreset? PreviousMouse { get; set; }
}

public sealed record TurnSummary(MouseSetup Setup, long Counts, double Straightness, InputHealth Health)
{
    public double Centimeters(int dpi) => Counts * 2.54 / dpi;
    public bool Usable => Counts >= 100 && Straightness >= .90;
}

// A single focused lock interval. Keep totals only, never the individual gestures.
public sealed class TurnMeter
{
    long net, travel, vertical;
    bool mixed;
    public void Add(int x, int y, bool modified)
    {
        net += x;
        travel += Math.Abs((long)x);
        vertical += Math.Abs((long)y);
        mixed |= modified;
    }
    public TurnSummary? Finish(MouseSetup setup, InputHealth health)
    {
        if (travel == 0) return null;
        return new(setup, Math.Abs(net), mixed ? 0 : Math.Abs(net) / (double)(travel + vertical), health);
    }
}

public static class Calibration
{
    // Single straight stroke from rest. Old DPI compensation acts on raw
    // counts before the user's corrected physical DPI becomes active.
    internal static double Ratio(MousePreset source,MousePreset draft,double measured,double desired)
    {
        double original=measured*draft.Aim.MouseDpi/source.Aim.MouseDpi;
        if(source.Feel==MouseFeel.Fine) original=LookFrames.FineDistance(10*original)/10;
        if(draft.Feel==MouseFeel.Fine) desired=LookFrames.FineDistance(10*desired)/10;
        return original/desired;
    }
    public static int? EstimateDpi(long counts, double cm)
    {
        if (cm is not (>= 1 and <= 250) || counts <= 0) return null;
        double dpi = Math.Round(counts * 2.54 / cm);
        return dpi is >= 100 and <= 32000 ? (int)dpi : null;
    }

    public static MousePreset? Rescale(MousePreset original, MousePreset draft, double measured, double desired, bool both)
        => Turn(original,draft,measured,desired,both,360);

    // A partial turn starts from rest once, not once per quadrant of the
    // requested full turn. Integrate the actual stroke before extrapolating.
    public static MousePreset? Turn(MousePreset original,MousePreset draft,double measured,double desired,
        bool both,int degrees,double? second=null,double? third=null)
    {
        if (degrees is not (90 or 180 or 360) || original.MatchAspect!=draft.MatchAspect ||
            desired is not (>= 1 and <= 250) || !original.Valid() || !draft.Valid()) return null;
        if(second!=null || third!=null)
        {
            Span<double> trials=stackalloc double[]{measured,second??double.NaN,third??double.NaN};
            foreach(var n in trials)if(n is not (>0 and <=250) || n*360/degrees is <1 or >250)return null;
            trials.Sort();
            if(trials[2]-trials[0]>trials[1]*.1+1e-10)return null;
            measured=trials[1];
        }
        if(measured*360/degrees is not (>=1 and <=250))return null;
        // The measured turn used the old DPI compensation, even if the user corrected it now.
        double factor = Ratio(original,draft,measured,desired)*(360/degrees);
        var result = draft with { X = original.X * factor, Y = both ? original.Y * factor : draft.Y };
        return result.Valid() ? result : null;
    }

    // Use the same two vertical landmarks for both distances. Pitch may be limited by the game.
    public static double? Vertical(MousePreset source, MousePreset draft, double measured, double desired)
    {
        if (!source.Valid() || !draft.Valid() || measured is not (>= .1 and <= 250) ||
            desired is not (>= .1 and <= 250)) return null;
        double y = source.Y * Ratio(source,draft,measured,desired);
        return y is >= .1 and <= 5 ? y : null;
    }

    // Displacement from the real mapping engine on a fixed 120 Hz synthetic timeline.
    // Ignore lifts and anchor changes. No socket or hardware is involved.
    public static double[] Trace(Layout source, MousePreset preset, bool fast, double aspect = 16d / 9)
    {
        var map = source with { };
        preset.Apply(map);
        double previous = 0, sum = 0;
        var engine = new TouchEngine(map, c =>
        {
            if (c.Action == 2) sum += (c.X - previous) * 1920;
            previous = c.X;
        });
        engine.Aspect = aspect;
        var frames = new LookFrames(120, 120);
        double[] result = new double[65];
        for (int i = 1; i < result.Length; i++)
        {
            int delta = fast ? i switch { >= 9 and <= 12 => 72, >= 26 and <= 30 => -80, >= 44 and <= 48 => 30, _ => 0 }
                : i switch { <= 14 => 1, <= 18 => 0, <= 40 => -1, <= 52 => 1, _ => 0 };
            frames.AddTimed(delta, 0, map.Aim, i, map.Aim.MouseDpi, map.Fps.Feel);
            frames.Flush(engine, map.Fps.Filter());
            result[i] = sum;
        }
        engine.Release();
        return result;
    }
}
