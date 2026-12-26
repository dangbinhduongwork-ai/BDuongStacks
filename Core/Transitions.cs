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
    long fireAt;
    double fireFrom, fireTo;
    double FireBlend => layout.Fps.FireMs == 0 || fireFrom == fireTo ? fireTo :
        fireFrom + (fireTo-fireFrom)*Ease(Clock.GetElapsedTime(fireAt).TotalMilliseconds/layout.Fps.FireMs);

    // Only interpolate sensitivity. Button down/up are already committed.
    void TrackFire()
    {
        double target = HoldingFire("Mouse1") || HoldingFire("Mouse2") ? 1 : 0;
        if (fireTo == target) return;
        fireFrom = FireBlend;
        fireTo = target;
        if (layout.Fps.FireMs > 0) fireAt = Clock.GetTimestamp();
    }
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

    // Average the sensitivity ramp over at most the preceding mouse tick.
    // An early button flush shortens the interval. No event waits for it.
    long? priorBlend;
    static double Ramp(double ms, int duration, double tick)
    {
        if (tick <= 0 || ms <= 0 || ms >= duration + tick) return Ease(ms / duration);
        static double Integral(double t) => t >= 1 ? t - .5 : t*t*t*(1-.5*t);
        double to=ms/duration, from=Math.Max(0,(ms-tick)/duration);
        return to-from<1e-7 ? Ease(to) : Math.Clamp((Integral(to)-Integral(from))/(to-from),0,1);
    }

    (double X, double Y) CombatGain(int smoothRate)
    {
        var fps = layout.Fps;
        bool aiming=fps.AdsMs>0 && adsFrom!=adsTo;
        bool shooting=fps.FireMs>0 && fireFrom!=fireTo;
        long now=aiming || shooting ? Clock.GetTimestamp() : 0;
        double tick=0;
        if ((aiming || shooting) && smoothRate>0)
        {
            tick=1000d/smoothRate;
            if (priorBlend is long prior) tick=Math.Clamp(Clock.GetElapsedTime(prior,now).TotalMilliseconds,0,tick);
            priorBlend=now;
        }
        else priorBlend=null;
        double blend=aiming ? adsFrom+(adsTo-adsFrom)*Ramp(Clock.GetElapsedTime(adsAt,now).TotalMilliseconds,fps.AdsMs,tick) : adsTo;
        var v = fps.Vertical;
        double fire=shooting ? fireFrom+(fireTo-fireFrom)*Ramp(Clock.GetElapsedTime(fireAt,now).TotalMilliseconds,fps.FireMs,tick) : fireTo;
        if(blend==adsTo)adsFrom=adsTo;
        if(fire==fireTo)fireFrom=fireTo;
        double Axis(double ads, double hip, double scoped)
        {
            double free = 1 + (ads - 1) * blend;
            double shot = hip + (ads * scoped - hip) * blend;
            return fire == 1 ? shot : free + (shot - free) * fire;
        }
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

    int stickDelay,stickDuration;
    void StartSteering(Contact from, double x, double y, bool initial=false)
    {
        // Releasing the losing A/D key must not restart an ongoing turn to the same destination.
        if (steering && stickStart.Id == from.Id && stickX == Math.Clamp(x, 0, 1) && stickY == Math.Clamp(y, 0, 1)) return;
        stickStart = from;
        stickX = Math.Clamp(x, 0, 1);
        stickY = Math.Clamp(y, 0, 1);
        stickDelay=initial ? layout.Fps.ActivationMs : 0;
        stickDuration=initial ? layout.Fps.StartSwipeMs : layout.Fps.SteeringMs;
        travel = 0;
        steering = stickX != from.X || stickY != from.Y;
    }

    void AdvanceSteering(double ms)
    {
        if (!steering) return;
        if (!active.TryGetValue("WASD", out var now) || now.Id != stickStart.Id) { steering = false; return; }
        travel += ms;
        if(travel<stickDelay) return;
        double t = travel >= stickDelay+stickDuration ? 1 : Ease((travel-stickDelay)/stickDuration);
        steering = t < 1;
        Move("WASD", stickStart.X + (stickX - stickStart.X) * t, stickStart.Y + (stickY - stickStart.Y) * t);
    }

    void ResetTransitions(bool keepPad)
    {
        priorBlend=null;
        adsButtons = 0;
        adsFrom = adsTo = 0;
        fireFrom = fireTo = 0;
        if (keepPad && steering) AdvanceSteering(370);
        steering = false;
    }
}
