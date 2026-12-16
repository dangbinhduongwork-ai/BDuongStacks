using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace BDuongStacks;

// A non-interactive layer underneath the button's content. No layout, focus or capture changes.
public sealed class WaterFace : FrameworkElement
{
    const FrameworkPropertyMetadataOptions Paint = FrameworkPropertyMetadataOptions.AffectsRender;
    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(
        nameof(Fill), typeof(Brush), typeof(WaterFace), new FrameworkPropertyMetadata(null, Paint));
    public static readonly DependencyProperty HotProperty = DependencyProperty.Register(
        nameof(Hot), typeof(bool), typeof(WaterFace), new PropertyMetadata(false, React));
    public static readonly DependencyProperty PressedProperty = DependencyProperty.Register(
        nameof(Pressed), typeof(bool), typeof(WaterFace), new PropertyMetadata(false, React));
    public Brush? Fill { get => (Brush?)GetValue(FillProperty); set => SetValue(FillProperty, value); }
    public bool Hot { get => (bool)GetValue(HotProperty); set => SetValue(HotProperty, value); }
    public bool Pressed { get => (bool)GetValue(PressedProperty); set => SetValue(PressedProperty, value); }

    static readonly DependencyProperty WashProperty = DependencyProperty.Register(
        "Wash", typeof(double), typeof(WaterFace), new FrameworkPropertyMetadata(0d, Paint));
    static readonly DependencyProperty DepthProperty = DependencyProperty.Register(
        "Depth", typeof(double), typeof(WaterFace), new FrameworkPropertyMetadata(0d, Paint));
    internal double Wash => (double)GetValue(WashProperty);
    internal double Depth => (double)GetValue(DepthProperty);
    Point origin = new(.5, .5);

    static void React(DependencyObject obj, DependencyPropertyChangedEventArgs e)
    {
        var face = (WaterFace)obj;
        bool press = e.Property == PressedProperty;
        bool active = (bool)e.NewValue;
        if (!press && face.TemplatedParent is Button { Parent: Panel { Parent: WaterGroup group } } button)
            group.Hover(button, active);
        if (active && face.IsMouseOverButton() && Glass.Motion)
        {
            var pointer = Mouse.GetPosition(face);
            face.origin = new(Math.Clamp(pointer.X / face.ActualWidth, 0, 1), Math.Clamp(pointer.Y / face.ActualHeight, 0, 1));
        }
        face.Transition(press, active, Glass.Motion && face.IsVisible);
    }

    bool IsMouseOverButton() => TemplatedParent is UIElement { IsMouseOver: true } && ActualWidth > 0 && ActualHeight > 0;

    internal AnimationClock? Transition(bool press, bool active, bool animate)
    {
        var property = press ? DepthProperty : WashProperty;
        double start = (double)GetValue(property), end = active ? 1 : 0;
        BeginAnimation(property, null);
        SetValue(property, end);
        if (!animate || start == end) return null;
        int ms = press ? (active ? 94 : 285) : (active ? 242 : 205);
        IEasingFunction ease = press && !active
            ? new BackEase { Amplitude = .8, EasingMode = EasingMode.EaseOut }
            : new QuadraticEase { EasingMode = EasingMode.EaseOut };
        var clock = new DoubleAnimation(start, end, TimeSpan.FromMilliseconds(ms))
        { FillBehavior = FillBehavior.Stop, EasingFunction = ease }.CreateClock();
        ApplyAnimationClock(property, clock);
        clock.Controller!.SeekAlignedToLastTick(TimeSpan.Zero, TimeSeekOrigin.BeginTime);
        return clock;
    }

    static readonly Brush Pool = Surface.Ink("#2468EDE6");
    static readonly Brush Pressure = Surface.Ink("#42102039");

    protected override void OnRender(DrawingContext dc)
    {
        double w = ActualWidth, h = ActualHeight;
        if (w < 8 || h < 8) return;
        double wash = IsEnabled ? Wash : 0, depth = IsEnabled ? Depth : 0;
        double inset = .84 + 1.45 * depth - .24 * wash;
        var bounds = new Rect(inset, inset + .65 * depth, w - 2 * inset, h - 2 * inset);
        double r = Math.Min(Math.Min(bounds.Width, bounds.Height) / 2, Glass.GetRadius(this).TopLeft);
        var outline = new RectangleGeometry(bounds, r, r);
        outline.Freeze();
        double energy = Math.Clamp(wash + Math.Max(0, depth), 0, 1);
        if (Fill != null) dc.DrawGeometry(Fill, null, outline);
        dc.PushOpacity(.56 + .38 * energy);
        dc.DrawGeometry(WaterLens.Water, null, outline);
        dc.Pop();
        dc.PushClip(outline);
        dc.PushOpacity(.52 + .4 * energy);
        dc.DrawGeometry(null, WaterLens.Refracted, outline);
        dc.Pop();
        if (wash > 0)
        {
            dc.PushOpacity(wash);
            dc.DrawGeometry(Pool, null, outline);
            // Light spreads from the entry point and settles toward the middle.
            var center = new Point(w * double.Lerp(origin.X, .5, wash * .76), h * double.Lerp(origin.Y, .22, wash));
            dc.DrawEllipse(WaterLens.Reflection, null, center, 6 + w * wash * .64, 5 + h * wash * .72);
            dc.Pop();
        }
        if (depth > 0)
        {
            dc.PushOpacity(depth);
            dc.DrawGeometry(Pressure, null, outline);
            dc.DrawEllipse(WaterLens.Reflection, null, new(origin.X * w, origin.Y * h), 6 + w * depth, 5 + h * depth);
            dc.Pop();
        }
        double span = Math.Min(22, w * .21);
        double glint = double.Lerp(Math.Max(r * .86, w * .24), w * .57, wash);
        dc.PushOpacity(.62 + .38 * energy);
        dc.DrawEllipse(WaterLens.Gleam, null, new(glint, bounds.Top + 1.55), span, 1.55);
        dc.DrawEllipse(WaterLens.Halo, null, new(glint, bounds.Top), span * 1.6, 6);
        dc.DrawEllipse(WaterLens.Gleam, null, new(bounds.Left + r * .4, bounds.Top + r * .3), 2.4, 1.32);
        dc.DrawEllipse(WaterLens.Gleam, null, new(w - glint, bounds.Bottom - 1.4), span * .82, 1.45);
        dc.Pop();
        dc.Pop();
        dc.PushOpacity(.52 + .48 * energy);
        dc.DrawGeometry(null, WaterLens.Lip, outline);
        dc.Pop();
    }
}
