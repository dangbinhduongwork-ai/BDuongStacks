namespace BDuong;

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

    double CombatGain()
    {
        var fps = layout.Fps;
        double blend = AdsBlend;
        double aim = 1 + (fps.RightScale - 1) * blend;
        if ((fps.FireScale == 1 && fps.ScopedFireScale == 1) ||
            !(HoldingFire("Mouse2") || HoldingFire("Mouse1"))) return aim;
        return fps.FireScale + (fps.RightScale * fps.ScopedFireScale - fps.FireScale) * blend;
    }

    void StartAds(bool down)
    {
        adsFrom = AdsBlend;
        adsTo = down ? 1 : 0;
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
        adsFrom = adsTo = 0;
        if (keepPad && steering) AdvanceSteering(80);
        steering = false;
    }
}
