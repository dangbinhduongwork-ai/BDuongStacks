using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BDuongStacks;

// Draw a short bridge behind neighboring controls. The decorator owns no input or mouse capture.
public sealed class WaterGroup : Decorator
{
    static readonly DependencyProperty ProgressProperty = DependencyProperty.Register(
        "Progress", typeof(double), typeof(WaterGroup), new FrameworkPropertyMetadata(1d, FrameworkPropertyMetadataOptions.AffectsRender));
    Point source, destination;
    long? departed;
    bool hasTarget;
    double radius;
    double Progress => (double)GetValue(ProgressProperty);
    DropShape Along(double distance) => new DropShape(-radius, radius)
        .Towards(new(distance - radius, distance + radius), Progress);

    protected override HitTestResult? HitTestCore(PointHitTestParameters hitTestParameters) => null;

    internal void Hover(Button button, bool over)
    {
        if (!over) { departed = Stopwatch.GetTimestamp(); return; }
        if (!IsVisible || !button.IsEnabled || !Glass.Motion || Mouse.LeftButton == MouseButtonState.Pressed)
        {
            hasTarget = false;
            return;
        }
        Point point = button.TranslatePoint(new(button.ActualWidth / 2, button.ActualHeight / 2), this);
        bool adjacent = hasTarget && (departed == null || Stopwatch.GetElapsedTime(departed.Value).TotalMilliseconds < 145);
        departed = null;
        Move(point, Math.Min(button.ActualWidth, button.ActualHeight), adjacent);
        hasTarget = true;
    }

    internal AnimationClock? Move(Point point, double diameter, bool animate)
    {
        var axis = destination - source;
        var here = axis.Length < 1 || Progress >= 1 ? destination : source + axis * (Along(axis.Length).Center / axis.Length);
        BeginAnimation(ProgressProperty, null);
        source = here;
        destination = point;
        radius = Math.Clamp(diameter * .47, 14, 21);
        double distance = (point - here).Length;
        if (!animate || distance is < 6 or > 180) return null;
        var clock = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(225 + distance * .53))
        { FillBehavior = FillBehavior.Stop }.CreateClock();
        ApplyAnimationClock(ProgressProperty, clock);
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        return clock;
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Progress is <= 0 or >= 1) return;
        var axis = destination - source;
        var contour = Along(axis.Length);
        dc.PushOpacity(.68 * Math.Pow(Math.Sin(Math.PI * Progress), 2));
        dc.PushTransform(new TranslateTransform(source.X, source.Y));
        dc.PushTransform(new RotateTransform(Math.Atan2(axis.Y, axis.X) * 180 / Math.PI));
        dc.PushTransform(new TranslateTransform(0, -radius));
        WaterLens.DrawDrop(dc, contour, 2 * radius);
        dc.Pop(); dc.Pop(); dc.Pop(); dc.Pop();
    }
}
