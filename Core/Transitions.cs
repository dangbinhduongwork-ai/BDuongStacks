namespace BDuong;

public sealed record VerticalGains(double? Ads, double? Fire, double? Scoped)
{
    public bool Valid() => Ads is null or >= .1 and <= 3 && Fire is null or >= .1 and <= 3 &&
        Scoped is null or >= .1 and <= 3;
}

public sealed partial class TouchEngine
{
    public TimeProvider Clock { get; init; } = TimeProvider.System;
    long adsAt;
    double adsFrom, adsTo;
    bool steering;
    Contact stickStart;
    double stickX, stickY, travel;

    static double Ease(double fraction)
    {
        double t = Math.Clamp(fraction, 0, 1);
        return t * t * (3 - 2 * t);
    }

    double AdsBlend => layout.Fps.AdsMs == 0 || adsFrom == adsTo ? adsTo :
        adsFrom + (adsTo - adsFrom) * Ease(Clock.GetElapsedTime(adsAt).TotalMilliseconds / layout.Fps.AdsMs);

    (double X, double Y) CombatGain()
    {
        var fps = layout.Fps;
        double blend = AdsBlend;
        var v = fps.Vertical;
        bool fire = (fps.FireScale != 1 || fps.ScopedFireScale != 1 || v != null) &&
            (HoldingFire("Mouse2") || HoldingFire("Mouse1"));
        double Axis(double ads, double hip, double scoped) => fire
            ? hip + (ads * scoped - hip) * blend : 1 + (ads - 1) * blend;
        double x = Axis(fps.RightScale, fps.FireScale, fps.ScopedFireScale);
        return (x, v == null ? x : Axis(v.Ads ?? fps.RightScale, v.Fire ?? fps.FireScale, v.Scoped ?? fps.ScopedFireScale));
    }

    int adsButtons;
    void SetAds(string key, bool down)
    {
        int button = key == "Mouse1" ? 1 : 2;
        adsButtons = down ? adsButtons | button : adsButtons & ~button;
        double target = adsButtons != 0 ? 1 : 0;
        if (adsTo == target) return;
        adsFrom = AdsBlend;
        adsTo = target;
        if (layout.Fps.AdsMs > 0) adsAt = Clock.GetTimestamp();
    }

    void StartSteering(Contact from, double x, double y)
    {
        // Releasing the losing A/D key must not restart an ongoing turn to the same destination.
        if (steering && stickStart.Id == from.Id && stickX == Math.Clamp(x, 0, 1) && stickY == Math.Clamp(y, 0, 1)) return;
        stickStart = from;
        stickX = Math.Clamp(x, 0, 1);
        stickY = Math.Clamp(y, 0, 1);
        travel = 0;
        steering = stickX != from.X || stickY != from.Y;
    }

    void AdvanceSteering(double ms)
    {
        if (!steering) return;
        if (!active.TryGetValue("WASD", out var now) || now.Id != stickStart.Id) { steering = false; return; }
        travel += ms;
        double t = travel >= layout.Fps.SteeringMs ? 1 : Ease(travel / layout.Fps.SteeringMs);
        steering = t < 1;
        Move("WASD", stickStart.X + (stickX - stickStart.X) * t, stickStart.Y + (stickY - stickStart.Y) * t);
    }

    void ResetTransitions(bool keepPad)
    {
        adsButtons = 0;
        adsFrom = adsTo = 0;
        if (keepPad && steering) AdvanceSteering(80);
        steering = false;
    }
}
