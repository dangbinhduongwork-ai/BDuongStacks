namespace BDuong;

// One convex region for DOWN, every MOVE and the next anchor after a long sweep.
// Keeping only the endpoints outside the stick would still allow a swipe through it.
public readonly record struct LookArea(double Left, double Top, double Right, double Bottom)
{
    internal const double LeftHalf = .498, RightHalf = .502;
    public bool Usable => Right - Left >= .01 && Bottom - Top >= .01;
    public bool Contains(double x, double y) => x >= Left && x <= Right && y >= Top && y <= Bottom;

    internal static LookArea For(Aim aim, Binding anchor, Binding? pad, double radius, double aspect)
    {
        var area = aim.UseZone ? new LookArea(aim.Left, aim.Top, aim.Right, aim.Bottom) : new LookArea(0, 0, 1, 1);
        if (pad == null) return area;
        double x = aim.UseZone ? aim.OriginX : anchor.X, y = aim.UseZone ? aim.OriginY : anchor.Y;
        // Some games accept a floating stick anywhere on its side, even before WASD goes down.
        // Preserve deliberately narrow regions away from the pad.
        if (area.Left < .5 && area.Right > .5)
        {
            if (pad.X < .5 && x >= .5 && area.Right >= .55) area = area with { Left = RightHalf };
            if (pad.X > .5 && x < .5 && area.Left <= .45) area = area with { Right = LeftHalf };
        }
        return area.Exclude(pad.X, pad.Y, radius + .02, aspect, x, y);
    }

    internal LookArea Exclude(double x, double y, double radius, double aspect, double startX, double startY)
    {
        double rx = radius / aspect;
        if (x + rx <= Left || x - rx >= Right || y + radius <= Top || y - radius >= Bottom) return this;
        // Prefer a slice that keeps the original origin. If it overlaps the pad, move
        // to the largest usable slice. A zone entirely inside the pad stays inactive.
        LookArea best = default;
        double score = 0;
        void Try(LookArea candidate)
        {
            if (!candidate.Usable) return;
            double value = (candidate.Right - candidate.Left) * (candidate.Bottom - candidate.Top);
            if (candidate.Contains(startX, startY)) value += 1;
            if (value > score) { best = candidate; score = value; }
        }
        Try(this with { Left = x + rx });
        Try(this with { Right = x - rx });
        Try(this with { Top = y + radius });
        Try(this with { Bottom = y - radius });
        return best;
    }
}

public sealed partial class TouchEngine
{
    public LookArea CameraArea => Match("Look", 0) is { } anchor ? AreaFor(anchor) : default;

    (Binding? Anchor, double Aspect, LookArea Area) areaCache;

    LookArea AreaFor(Binding anchor)
    {
        if (playback == null) return ComputeArea(anchor);
        if (!ReferenceEquals(areaCache.Anchor, anchor) || areaCache.Aspect != Aspect)
            areaCache = (anchor, Aspect, ComputeArea(anchor));
        return areaCache.Area;
    }

    LookArea ComputeArea(Binding anchor)
    {
        var aim = layout.Aim;
        var area = LookArea.For(aim, anchor, Match("WASD", 0), layout.Fps.PadExtent(layout.Radius), Aspect);
        double x = aim.UseZone ? aim.OriginX : anchor.X, y = aim.UseZone ? aim.OriginY : anchor.Y;
        // Keep the same region on both edges of a shot so the camera never jumps on press.
        if (playback != null)
        {
            foreach (var fire in playback.Fire)
                area = area.Exclude(fire.X, fire.Y, .045, Aspect, x, y);
        }
        else foreach (var fire in layout.Nodes)
            if (fire.Fire && !fire.Disabled) area = area.Exclude(fire.X, fire.Y, .045, Aspect, x, y);
        // Scoped aim is a separate stationary finger. Keep its exclusion active
        // even before the button goes down, exactly like the shot exclusion.
        if (layout.Fps.PairedMouse)
        {
            foreach (string key in MousePair)
                if (Match(key, 0) is { Fire: false } scope)
                    area = area.Exclude(scope.X, scope.Y, .045, Aspect, x, y);
        }
        return area;
    }
    static readonly string[] MousePair = ["Mouse1", "Mouse2"];
}
