namespace BDuong;

public partial record Layout
{
    // Mouse1 shoots unless a mouse button was marked as the shot. The wheel cannot hold one.
    public bool IsShot(Binding b) => HeldPoint(b) && (b.Fire ? !b.Key.StartsWith("Wheel", StringComparison.Ordinal) :
        b is { Key: "Mouse1", Together: false } &&
        !Nodes.Exists(static n => n is { Fire: true, Disabled: false, Key: "Mouse1" or "Mouse2" }));

    // An explicit choice wins. Otherwise only a game that needs it drags its shot, and only
    // the one under the camera thumb: a shot beside the stick leaves that thumb free.
    public bool DragsShot(Binding b, bool game) => HeldPoint(b) && (b.OneThumb ?? game && IsShot(b) &&
        b.X > .5 != Nodes.Exists(static n => n is { Key: "WASD", Disabled: false, X: > .5 }));
}

public sealed partial class TouchEngine
{
    // The game in front turns only with the finger that holds the shot, as a thumb does
    // on a phone, and ignores a second finger until that one lifts.
    public bool OneThumb { get; set; }

    string thumb = "";
    double thumbX, thumbY;
    public bool ThumbOnShot => thumb.Length != 0;
    public bool Turning => Looking || ThumbOnShot;

    // The button keeps this finger for the whole drag, so it may cross everything else.
    const double DragLow = .01, DragHigh = .99;
    static bool OffScreen(double v) => v is < DragLow - 1e-9 or > DragHigh + 1e-9;

    void Press(Binding b, string finger)
    {
        bool drags = !ThumbOnShot && layout.DragsShot(b, OneThumb);
        // One thumb leaves the camera for the button.
        if (drags) Up("Look");
        Move(finger, b.X, b.Y);
        if (drags) (thumb, thumbX, thumbY) = (finger, b.X, b.Y);
    }

    bool DragShot(double dx, double dy, int budget)
    {
        if (!active.TryGetValue(thumb, out var p)) return false;
        double roomX = dx > 0 ? DragHigh - thumbX : thumbX - DragLow;
        double roomY = dy > 0 ? DragHigh - thumbY : thumbY - DragLow;
        // A button right on the edge cannot restart a drag towards it. Hold still there.
        if (roomX < .04) { roomX = 1; dx = Math.Clamp(p.X + dx, DragLow, DragHigh) - p.X; }
        if (roomY < .04) { roomY = 1; dy = Math.Clamp(p.Y + dy, DragLow, DragHigh) - p.Y; }
        double spans = Math.Max(Math.Abs(dx) / roomX, Math.Abs(dy) / roomY);
        if (spans > .8 * budget)
        {
            double ratio = .8 * budget / spans;
            dx *= ratio;
            dy *= ratio;
            ClippedSweeps++;
        }
        double distance = Math.Max(Math.Abs(dx) * 1920, Math.Abs(dy) * 1080);
        int steps = Math.Clamp((int)Math.Ceiling(Math.Max(distance / 24, spans / .8)), 1, budget);
        double stepX = dx / steps, stepY = dy / steps;
        for (int i = 0; i < steps; i++)
        {
            if (OffScreen(p.X + stepX) || OffScreen(p.Y + stepY))
            {
                // Out of screen: press the same button again and go on.
                CameraResets++;
                active.Remove(thumb);
                emit(p with { Action = 1 });
                Move(thumb, CarryFraction(p.X, thumbX, DragLow, DragHigh, stepX, TouchPixels.Width),
                    CarryFraction(p.Y, thumbY, DragLow, DragHigh, stepY, TouchPixels.Height));
                p = active[thumb];
            }
            Move(thumb, Math.Clamp(p.X + stepX, DragLow, DragHigh), Math.Clamp(p.Y + stepY, DragLow, DragHigh));
            p = active[thumb];
        }
        return true;
    }
}
