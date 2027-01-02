namespace BDuong;

// A game gives the whole gesture to the control under its first touch. A camera DOWN
// on a button presses that button and leaves the camera dead until the next lift.
// Later moves may cross buttons, so only the landing point has to be clear.
internal readonly record struct Obstacle(double X, double Y, double Radius)
{
    // In units of the screen height. The shot is the largest button of most HUDs.
    const double Button = .075, Shot = .10;

    // Gestures that start on open ground do not mark a button.
    internal static Obstacle? From(Binding b) => b.Disabled ||
        b.Tool is "Look" or "WASD" or "Swipe" or "Scroll" or "Zoom" or "Rotate" or "Edge" ? null :
        new(b.X, b.Y, b.Fire || b.Key == "Mouse1" ? Shot : Button);

    internal bool Covers(double x, double y, double aspect) =>
        (x - X) * (x - X) * aspect * aspect + (y - Y) * (y - Y) < Radius * Radius;

    internal static Obstacle[] All(Layout map) => [.. map.Nodes.Select(From).OfType<Obstacle>()];
}

public sealed partial class TouchEngine
{
    // Android keeps a strip along each edge for its own gestures, in units of the short side.
    const double SystemStrip = .06;

    // Nothing moves when the wanted point is already clear. Otherwise give up the least
    // travel: sliding across the stroke is cheaper than starting further along it.
    (double X, double Y) Landing(Binding anchor, LookArea area, double x, double y, double stepX, double stepY, double restX, double restY)
    {
        double stripX = SystemStrip * Math.Min(1, 1 / Aspect), stripY = SystemStrip * Math.Min(1, Aspect);
        var open = new LookArea(Math.Max(area.Left, stripX), Math.Max(area.Top, stripY),
            Math.Min(area.Right, 1 - stripX), Math.Min(area.Bottom, 1 - stripY));
        if (!open.Usable) open = area;
        // Leave room for the rest of this batch, or at least for its next move.
        var free = Runway(open, area, restX, restY);
        if (!free.Usable) free = Runway(open, area, stepX, stepY);
        if (!free.Usable) return (x, y);

        var obstacles = playback?.Obstacles ?? Obstacle.All(layout);
        // A Look point dropped on a control is a choice, such as the aim stick of a twin-stick shooter.
        double homeX = layout.Aim.UseZone ? double.NaN : anchor.X;
        double wantX = Math.Clamp(x, free.Left, free.Right), wantY = Math.Clamp(y, free.Top, free.Bottom);
        double length = Math.Max(1e-12, Math.Sqrt(stepX * stepX * Aspect * Aspect + stepY * stepY));
        double costX = Aspect * (.4 + .6 * Math.Abs(stepX) * Aspect / length), costY = .4 + .6 * Math.Abs(stepY) / length;
        double best = double.MaxValue;
        for (int i = 0; i <= 100; i++)
        {
            double shift = (i + 1) / 2 * .02;
            if (shift * costY >= best) break;
            double row = wantY + (i % 2 == 0 ? shift : -shift);
            if (row < free.Top || row > free.Bottom) continue;
            for (int side = -1; side <= 1; side += 2)
            {
                double at = Slide(obstacles, homeX, anchor.Y, row, wantX, side);
                double cost = shift * costY + Math.Abs(at - wantX) * costX;
                if (at < free.Left || at > free.Right || cost >= best) continue;
                best = cost;
                (x, y) = (at, row);
            }
        }
        return (x, y);
    }

    static LookArea Runway(LookArea open, LookArea area, double dx, double dy) => new(
        Math.Max(open.Left, area.Left - Math.Min(0, dx)), Math.Max(open.Top, area.Top - Math.Min(0, dy)),
        Math.Min(open.Right, area.Right - Math.Max(0, dx)), Math.Min(open.Bottom, area.Bottom - Math.Max(0, dy)));

    // The nearest clear point of a row in one direction. Each circle can push only once.
    double Slide(Obstacle[] obstacles, double homeX, double homeY, double row, double x, int side)
    {
        for (bool pushed = true; pushed;)
        {
            pushed = false;
            foreach (var o in obstacles)
            {
                double dy = row - o.Y, span = o.Radius * o.Radius - dy * dy;
                if (span <= 0 || o.Covers(homeX, homeY, Aspect)) continue;
                double half = Math.Sqrt(span) / Aspect;
                if (Math.Abs(x - o.X) >= half - 1e-9) continue;
                x = o.X + side * half;
                pushed = true;
            }
        }
        return x;
    }
}
