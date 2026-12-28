namespace BDuong;

// Relative to the original custom response. Sample physical speeds in cm/s, independent of DPI.
public sealed record AxisResponse(double Slow, double Medium, double Fast)
{
    public bool Valid() => Slow is >= .5 and <= 2 && Medium is >= .5 and <= 2 && Fast is >= .5 and <= 2;
    public double At(double cmPerSecond) => cmPerSecond <= 20
        ? Slow + (Medium - Slow) * Math.Clamp((cmPerSecond - 5) / 15, 0, 1)
        : Medium + (Fast - Medium) * Math.Clamp((cmPerSecond - 20) / 20, 0, 1);

    // Signed distance error, measured by the player. This never predicts B's
    // performance from the values that were just used to fit it.
    public static TravelError? Compare(ReadOnlySpan<double> measured, ReadOnlySpan<double> target)
    {
        if (measured.Length!=3 || target.Length!=3) return null;
        Span<double> errors=stackalloc double[3];
        for (int i=0;i<3;i++)
        {
            if (measured[i] is not (>=.1 and <=250) || target[i] is not (>=.1 and <=250)) return null;
            errors[i]=(measured[i]-target[i])/target[i];
        }
        return new(errors[0],errors[1],errors[2]);
    }

    // Distances to the same landmark at the same speed, after any zoom transition.
    // Fit from A every time, so repeated clicks cannot amplify a correction.
    public static AxisResponse? Fit(AxisResponse? original, ReadOnlySpan<double> measured, ReadOnlySpan<double> target)
    {
        if (measured.Length != 3 || target.Length != 3 || original?.Valid() == false) return null;
        Span<double> ratios = stackalloc double[3];
        for (int i=0;i<3;i++)
        {
            if (measured[i] is not (>= .1 and <= 250) || target[i] is not (>= .1 and <= 250)) return null;
            ratios[i] = measured[i] / target[i];
        }
        var fit = new AxisResponse(ratios[0] * (original?.Slow ?? 1), ratios[1] * (original?.Medium ?? 1),
            ratios[2] * (original?.Fast ?? 1));
        return fit.Valid() ? fit : null;
    }
}

public readonly record struct TravelError(double Slow,double Medium,double Fast)
{
    public double Worst => Math.Max(Math.Abs(Slow),Math.Max(Math.Abs(Medium),Math.Abs(Fast)));
    public bool WithinGoal => Worst <= .03 + 1e-12;
}
