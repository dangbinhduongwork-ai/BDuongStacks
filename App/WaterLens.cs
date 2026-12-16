using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BDuongStacks;

// Both ends share one clock. Only the outline changes, so the tabs never need to be laid out per frame.
internal readonly record struct DropShape(double Left, double Right, double Neck = 0, double Flow = 0)
{
    public double Width => Right - Left;
    public double Center => (Left + Right) / 2;

    public DropShape Towards(DropShape target, double progress)
    {
        if (progress <= 0) return this;
        if (progress >= 1) return target;
        double dx = target.Center - Center;
        double direction = Math.Sign(dx);
        // Keep a long jump from flooding the whole navigation bar.
        double available = Math.Max(0, 148 - .75 * Math.Max(0, Width - target.Width));
        double pull = Math.Min(1, available / Math.Max(1, Math.Abs(dx)));
        double t = Math.Min(1, progress / .86);
        double u = t * t * (3 - 2 * t);
        double head = double.Lerp(u, 1 - Math.Pow(1 - u, 2.6), pull);
        double tail = double.Lerp(u, Math.Pow(u, 2.6), pull);
        double left = double.Lerp(Left, target.Left, direction > 0 ? tail : head);
        double right = double.Lerp(Right, target.Right, direction > 0 ? head : tail);
        double swell = 4 * u * (1 - u) * Math.Min(1, Math.Abs(dx) / 80);
        double settle = Math.Pow(Math.Sin(Math.PI * Math.Max(0, (progress - .68) / .32)), 2);
        return new(left - settle * 1.6, right + settle * 1.6,
            double.Lerp(Neck * (1 - u), 10.6, swell), double.Lerp(Flow * (1 - u), direction, swell));
    }
}

public sealed class WaterLens : FrameworkElement
{
    static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(WaterLens), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    DropShape from, target;
    Point? pointer;

    internal DropShape Shape => from.Towards(target, (double)GetValue(ProgressProperty));
    internal AnimationClock? MoveTo(DropShape next, bool animate)
    {
        // Read the current contour before replacing the clock, even when reversing mid-flight.
        var current = Shape;
        from = current;
        target = next;
        pointer = null;
        double distance = Math.Abs(next.Center - current.Center);
        AnimationClock? clock = null;
        if (animate && current.Width > 0 && current != next)
        {
            double ms = 305 + Math.Min(108, distance * .31);
            clock = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(ms))
            {
                FillBehavior = FillBehavior.Stop
            }.CreateClock();
            ApplyAnimationClock(ProgressProperty, clock, HandoffBehavior.SnapshotAndReplace);
            // A replacement clock otherwise reports the old progress until the next dispatcher tick.
            clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        }
        else BeginAnimation(ProgressProperty, null);
        InvalidateVisual();
        return clock;
    }

    internal void Reflect(Point? position)
    {
        if (position is Point p && (p.X <= Shape.Left || p.X >= Shape.Right)) position = null;
        if (pointer == position) return;
        pointer = position;
        InvalidateVisual();
    }

    internal double LightStrength
    {
        get
        {
            if (pointer is not Point point || Shape.Width <= 0) return 0;
            double x = (point.X - Shape.Left) / Shape.Width;
            return Math.Clamp(Math.Min(x, 1 - x) * 6, 0, 1);
        }
    }

    static LinearGradientBrush Tint(params (double Position, string Hex)[] stops)
    {
        var brush = new LinearGradientBrush { StartPoint = new(.5, 0), EndPoint = new(.5, 1) };
        foreach (var (p, hex) in stops) brush.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(hex), p));
        brush.Freeze();
        return brush;
    }

    static Pen Edge(Brush brush, double thickness)
    {
        var pen = new Pen(brush, thickness);
        pen.Freeze();
        return pen;
    }

    static RadialGradientBrush Light(byte alpha)
    {
        var brush = new RadialGradientBrush(Color.FromArgb(alpha, 225, 255, 255), Color.FromArgb(0, 166, 245, 255));
        brush.Freeze();
        return brush;
    }

    // The clear center leaves the underlying bar visible. Reflections concentrate around the meniscus.
    internal static readonly Brush Water = Tint((0, "#72E6FFFF"), (.12, "#337DDDFC"), (.39, "#14BDEBFF"),
        (.64, "#139EFFF6"), (.86, "#2F56CEDA"), (1, "#758CFFEA"));
    internal static readonly Pen Lip = Edge(Tint((0, "#DCFFFFFF"), (.22, "#8BC9FBFF"), (.53, "#548CD5E7"),
        (.8, "#87B6F2FB"), (1, "#CBABFFF1")), 1.05);
    internal static readonly Pen Refracted = Edge(Tint((0, "#4EDBFEFF"), (.25, "#1388D9F3"),
        (.52, "#0C70BDDA"), (1, "#4193FDE8")), 4);
    static readonly Pen Shade = Edge(Tint((0, "#0B0C213B"), (1, "#56021128")), 2.6);
    internal static readonly Brush Gleam = Light(228), Halo = Light(90), Reflection = Light(63);
    static readonly TranslateTransform ShadowOffset = new(0, 1.3);

    protected override void OnRender(DrawingContext dc)
    {
        var s = Shape;
        if (s.Width < 40 || ActualHeight <= 0) return;
        DrawDrop(dc, s, ActualHeight, pointer, LightStrength);
    }

    internal static void DrawDrop(DrawingContext dc, DropShape s, double height, Point? pointer = null, double light = 0)
    {
        double h = height / 2;
        double r = h - .75;
        double a = s.Left + h, b = s.Right - h;
        double mid = s.Center - .085 * (b - a) * s.Flow;
        double waist = r - s.Neck;
        const double k = .55228475; // Cubic approximation of a circular end cap.
        var outline = new StreamGeometry();
        using (var g = outline.Open())
        {
            g.BeginFigure(new(a, h - r), true, true);
            Side(a, b, -1);
            Cap(b, 1);
            Side(b, a, 1);
            Cap(a, -1);

            void Side(double start, double end, int sign)
            {
                double y = h + sign * r, inner = h + sign * waist;
                g.BezierTo(new(double.Lerp(start, mid, .46), y), new(double.Lerp(start, mid, .59), inner), new(mid, inner), true, true);
                g.BezierTo(new(double.Lerp(end, mid, .59), inner), new(double.Lerp(end, mid, .46), y), new(end, y), true, true);
            }
            void Cap(double x, int sign)
            {
                double d = sign * r;
                g.BezierTo(new(x + d * k, h - d), new(x + d, h - d * k), new(x + d, h), true, true);
                g.BezierTo(new(x + d, h + d * k), new(x + d * k, h + d), new(x, h + d), true, true);
            }
        }
        outline.Freeze();
        dc.PushTransform(ShadowOffset);
        dc.DrawGeometry(null, Shade, outline);
        dc.Pop();
        dc.DrawGeometry(Water, null, outline);
        dc.PushClip(outline);
        dc.DrawGeometry(null, Refracted, outline);
        // Glints hug opposite curved edges and travel with the drop.
        double left = a + 5 + 4 * s.Flow, right = b - 4 + 4 * s.Flow;
        dc.DrawEllipse(Halo, null, new(left, 1), 33, 10);
        dc.DrawEllipse(Gleam, null, new(left, 2.3), 19, 1.7);
        dc.DrawEllipse(Gleam, null, new(a - 11, 6.5), 3.6, 1.9);
        dc.DrawEllipse(Halo, null, new(right, height), 38, 9);
        dc.DrawEllipse(Gleam, null, new(right, height - 2.1), 19, 1.5);
        if (Math.Abs(s.Flow) > .001)
        {
            dc.PushOpacity(Math.Abs(s.Flow));
            dc.DrawEllipse(Halo, null, new(s.Center + s.Flow * s.Width * .42, h), 19, 25);
            dc.Pop();
        }
        if (pointer is Point p && light > 0)
        {
            dc.PushOpacity(light);
            dc.DrawEllipse(Reflection, null, new(p.X, 3 + p.Y * .35), 42, 24);
            dc.Pop();
        }
        dc.Pop();
        dc.DrawGeometry(null, Lip, outline);
    }
}
