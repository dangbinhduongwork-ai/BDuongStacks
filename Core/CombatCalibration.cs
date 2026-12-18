namespace BDuong;

public enum AimState { Ads, Fire, ScopedFire }

public static class CombatCalibration
{
    public static double Gain(MousePreset p, AimState state, bool y)
    {
        var v = y ? p.Vertical : null;
        double ads = v?.Ads ?? p.Right;
        return state switch
        {
            AimState.Ads => ads,
            AimState.Fire => v?.Fire ?? p.FireScale,
            AimState.ScopedFire => ads * (v?.Scoped ?? p.ScopedFireScale),
            _ => throw new ArgumentOutOfRangeException(nameof(state))
        };
    }

    // Three distances measured on A, after the ADS transition. Fit B once
    // against the median, not against any preceding trial of the same control.
    public static MousePreset? Fit(MousePreset a, MousePreset b, AimState state, bool y,
        double first, double second, double third, double desired)
    {
        Span<double> samples = stackalloc double[] { first, second, third };
        foreach (var value in samples) if (value is not (>= .1 and <= 250)) return null;
        samples.Sort();
        if (desired is not (>= .1 and <= 250) || samples[2] - samples[0] > samples[1] * .1 + 1e-10 ||
            !Enum.IsDefined(state) || !a.Valid() || !b.Valid() || a.MatchAspect != b.MatchAspect ||
            a.Feel != b.Feel || a.Aim != (b.Aim with { MouseDpi = a.Aim.MouseDpi })) return null;
        double scale = Gain(a, state, y) * samples[1] / desired *
            (y ? a.Y / b.Y : a.X / b.X) * b.Aim.MouseDpi / a.Aim.MouseDpi;
        // Scoped gain already includes the ADS multiplier in TouchEngine.
        if (state == AimState.ScopedFire) scale /= Gain(b, AimState.Ads, y);
        if (scale is not (>= .1 and <= 3)) return null;

        var vertical = b.Vertical ?? new VerticalGains(null, null, null);
        // An empty Y inherits X. Freeze that inherited value before editing X.
        var result = state switch
        {
            AimState.Ads => b with { Right = y ? b.Right : scale,
                Vertical = vertical with { Ads = y ? scale : vertical.Ads ?? b.Right } },
            AimState.Fire => b with { FireScale = y ? b.FireScale : scale,
                Vertical = vertical with { Fire = y ? scale : vertical.Fire ?? b.FireScale } },
            _ => b with { ScopedFireScale = y ? b.ScopedFireScale : scale,
                Vertical = vertical with { Scoped = y ? scale : vertical.Scoped ?? b.ScopedFireScale } }
        };
        return result.Valid() ? result : null;
    }
}
