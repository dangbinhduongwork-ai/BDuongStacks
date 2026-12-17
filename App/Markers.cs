using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Node = BDuong.Binding;
namespace BDuongStacks;

internal sealed partial class Surface
{
    static readonly Brush Mint = Ink("#96FBE8");
    static readonly Brush Dark = Tint("#B991C7DD", "#9C0C1C37", "#A244879B");
    static readonly Brush Active = Tint("#D88DFBE9", "#C7156C7F", "#DD51BEBB");
    static readonly Brush Ring = Tint("#8575A8C4", "#76142543", "#A1428D9F");
    static readonly Pen Rim = Outline(Tint("#F2EDFCFF", "#86ABC8FF", "#B3A5E9FF"), 1.25);
    static readonly Pen SelectedRim = Outline(Mint, 2);
    static readonly Brush KeyShadow = Ink("#3D081020");
    static readonly Brush FocusHalo = Ink("#3673F0E0");
    readonly Dictionary<string, AnimationClock> keyLights = [];
    AnimationClock? selectionLight;

    // Animate the highlight in the retained drawing only. No callbacks on the input or video clocks.
    static AnimationClock Flash() => new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(265))
    { FillBehavior = FillBehavior.Stop, DecelerationRatio = .75 }.CreateClock();

    static void Glint(DrawingContext g, Rect rect, AnimationClock? pulse = null)
    {
        double r = rect.Height / 2, span = Math.Min(17, rect.Width * .23);
        var top = new Point(rect.Left + rect.Width * .42, rect.Top + 2.6);
        g.DrawEllipse(WaterLens.Gleam, null, top, span, 1.6);
        g.DrawEllipse(WaterLens.Gleam, null, new(rect.Left + r * .32, rect.Top + r * .4), 2.2, 1.4);
        g.DrawEllipse(WaterLens.Halo, null, new(rect.Left + rect.Width * .59, rect.Bottom - 2.4), span, 1.9);
        if (pulse != null)
        {
            g.PushOpacity(0, pulse);
            g.DrawEllipse(WaterLens.Halo, null, new(rect.Left + rect.Width * .5, rect.Top + r), rect.Width * .49, r * .98);
            g.Pop();
        }
    }
    static Brush Tint(string top, string center, string bottom)
    {
        var paint = new LinearGradientBrush { StartPoint = new(.44, 0), EndPoint = new(.56, 1) };
        void Stop(string value, double position) => paint.GradientStops.Add(new((Color)ColorConverter.ConvertFromString(value), position));
        Stop(top, 0); Stop(center, .48); Stop(bottom, 1);
        paint.Freeze(); return paint;
    }
    static Pen Outline(Brush brush, double width)
    {
        var pen = new Pen(brush, width); pen.Freeze(); return pen;
    }
    static readonly Typeface Face = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    internal static Brush Ink(string hex) { var v = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); v.Freeze(); return v; }
    Point Center(Node n) => new(n.X * ActualWidth, n.Y * ActualHeight);
    double Radius(Node n) => n.Key switch { "WASD" => Math.Max(35, ActualHeight * Map.Radius), "Look" => 30, _ => 17 };
    Node? hovered;
    static readonly Brush EditorFill = Ink("#E5223048");
    static readonly Brush DeleteFill = Ink("#FF923B50");
    static readonly Pen EditorOutline = Outline(Ink("#AFB7CFDC"), 1);

    double EditorHalfWidth(Node node) => node.Key == "WASD" ? Radius(node) :
        Math.Max(13, Caption(node.Key == "Look" ? "F1" : node.Key).Length * 3.8 + 7);
    double EditorHalfHeight(Node node) => node.Key == "WASD" ? Radius(node) : 13;
    Point DeletePoint(Node node)
    {
        var p = Center(node);
        return new(Math.Clamp(p.X + EditorHalfWidth(node), 9, Math.Max(9, ActualWidth - 9)),
            Math.Clamp(p.Y - EditorHalfHeight(node), 9, Math.Max(9, ActualHeight - 9)));
    }
    bool CanHover => Editing && !dragging && !listening && !addingTouch && !choosingZone && !picking;
    bool OnDelete(Node node, Point p) => (DeletePoint(node) - p).Length <= 9;
    bool EditorHit(Node node, Point p)
    {
        var delta = p - Center(node);
        return Math.Abs(delta.X) <= EditorHalfWidth(node) + 1 && Math.Abs(delta.Y) <= EditorHalfHeight(node) + 1;
    }
    void UpdateHover(Point p)
    {
        Node? next = null;
        if (CanHover)
            next = hovered != null && Map.Nodes.Exists(n => ReferenceEquals(n, hovered)) && OnDelete(hovered, p)
                ? hovered : Map.Nodes.FindLast(n => EditorHit(n, p));
        if (ReferenceEquals(next, hovered)) return;
        hovered = next;
        InvalidateVisual();
    }
    protected override void OnMouseLeave(System.Windows.Input.MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        hovered = null;
        if (Editing) InvalidateVisual();
    }

    Point[] PadPoints(Node n)
    {
        var p = Center(n); double r = Radius(n) * .76;
        return [new(p.X, p.Y - r), new(p.X - r, p.Y), new(p.X, p.Y + r), new(p.X + r, p.Y)];
    }
    internal static string Caption(string key) => key switch { "Oem3" => "` ~", "LeftAlt" => "Alt", "Capital" => "Caps", "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", "Mouse4" => "X1", "Mouse5" => "X2", "WheelUp" => "↑", "WheelDown" => "↓", "LeftShift" => "Shift", "LeftCtrl" => "Ctrl", _ => key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]) ? key[1..] : key };
    readonly Dictionary<Node, Point> badges = new(ReferenceEqualityComparer.Instance);
    protected override void OnRender(DrawingContext g)
    {
        base.OnRender(g);
        if (Editing && Map.Fps.Snap)
        {
            var grid = new Pen(Ink("#2695ECFF"), 1);
            for (int j = 1; j < 40; j++)
            {
                double gx = j * ActualWidth / 40, gy = j * ActualHeight / 40;
                g.DrawLine(grid, new(gx, 0), new(gx, ActualHeight));
                g.DrawLine(grid, new(0, gy), new(ActualWidth, gy));
            }
        }
        DrawZone(g); DrawCross(g);
        if (Preview && !Editing)
        {
            foreach (var c in indicators.Values)
            {
                var pt = new Point(c.X * ActualWidth, c.Y * ActualHeight);
                g.DrawEllipse(Ink("#697DF9DC"), new Pen(Mint, 2), pt, 24, 24);
                g.DrawEllipse(Brushes.White, null, pt, 4, 4);
            }
        }
        if (!Editing && (Typing || !ShowLabels)) return;
        g.PushOpacity(Editing ? Math.Max(.46, Map.Visibility + .2) : Map.Visibility);
        void Text(string label, Point at, double size, Brush brush)
        {
            var ft = new FormattedText(label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Face, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            g.DrawText(ft, new Point(at.X - ft.Width / 2, at.Y - ft.Height / 2 - 1));
        }
        void Keycap(string key, Point pt, bool selectedKey, int size)
        {
            string caption = Caption(key);
            var w = Math.Max(size, caption.Length * 7 + 16);
            var rect = new Rect(pt.X - w / 2d, pt.Y - size / 2d, w, size);
            bool down = held.Contains(key);
            var shadow = rect; shadow.Offset(0, 2);
            double radius = size * .5;
            g.DrawRoundedRectangle(KeyShadow, null, shadow, radius, radius);
            g.DrawRoundedRectangle(down ? Active : Dark, selectedKey || down ? SelectedRim : Rim, rect, radius, radius);
            Glint(g, rect, selectedKey ? selectionLight : keyLights.GetValueOrDefault(key));
            Text(caption, pt, 13, Brushes.White);
        }
        badges.Clear();
        var occupied = Map.Nodes.Where(n => n.Key is "WASD" or "Look").Select(Center).ToList();
        for (int i = 0; i < Map.Nodes.Count; i++)
        {
            Node n = Map.Nodes[i]; var p = Center(n); double x = p.X, y = p.Y, r = Radius(n);
            if (!Editing && !Engine.Visible(n)) continue;
            bool picked = Editing && (selected == i || selection.Contains(i) || Highlight > 0 && n.SourceId == Highlight);
            g.PushOpacity(picked ? 1 : Highlight > 0 ? .34 : n.Disabled ? .5 : 1);
            if (Editing)
            {
                if (picked && n.Tool is "Swipe" or "Scroll")
                {
                    double degrees = n.Tool == "Scroll" ? (n.Angle >= 180 ? 90 : -90) : n.Angle;
                    double angle = degrees * Math.PI / 180;
                    var direction = new Vector(Math.Cos(angle), Math.Sin(angle));
                    var end = p + direction * (n.Distance * ActualHeight);
                    g.DrawLine(EditorOutline, p, end);
                    var tip = new Vector(-direction.Y, direction.X) * 4;
                    g.DrawLine(EditorOutline, end, end - direction * 8 + tip);
                    g.DrawLine(EditorOutline, end, end - direction * 8 - tip);
                }
                if (picked && n.Targets != null)
                {
                    var last = p;
                    foreach (var t in n.Targets)
                    {
                        var next = new Point(t.X * ActualWidth, t.Y * ActualHeight);
                        g.DrawLine(EditorOutline, last, next);
                        g.DrawEllipse(Mint, null, next, 3, 3);
                        last = next;
                    }
                }
                var rim = picked ? SelectedRim : EditorOutline;
                if (n.Key == "WASD")
                {
                    g.DrawEllipse(EditorFill, rim, p, r, r);
                    var directions = PadPoints(n);
                    for (int j = 0; j < 4; j++) Text(Caption(Map.Pad[j]), directions[j], 11, Brushes.White);
                }
                else
                {
                    double half = EditorHalfWidth(n);
                    g.DrawRoundedRectangle(EditorFill, rim, new Rect(x - half, y - 13, half * 2, 26), 13, 13);
                    Text(n.Key == "Look" ? "F1" : Caption(n.Key), p, 12, Brushes.White);
                }
                g.Pop();
                continue;
            }
            if (picked) g.DrawEllipse(FocusHalo, SelectedRim, p, r + 7, r + 7);
            var pen = picked ? SelectedRim : Rim;
            if (n.Key == "WASD")
            {
                g.DrawEllipse(Ring, pen, p, r, r);
                Glint(g, new Rect(p.X - r, p.Y - r, 2 * r, 2 * r), picked ? selectionLight : null);
                g.DrawEllipse(Dark, pen, p, 10, 10);
                var pts = PadPoints(n);
                for (int j = 0; j < 4; j++) Keycap(Map.Pad[j], pts[j], picked && padIndex == j, 26);
            }
            else if (n.Key == "Look")
            {
                if (ActualWidth > 2 * r + 4 && ActualHeight > 2 * r + 4)
                {
                    var bounded = new Point(Math.Clamp(p.X, r + 2, ActualWidth - r - 2), Math.Clamp(p.Y, r + 2, ActualHeight - r - 2));
                    if ((bounded - p).Length > 5) { g.DrawLine(pen, p, bounded); g.DrawEllipse(Mint, null, p, 3, 3); }
                    badges[n] = p = bounded;
                    occupied.Add(p);
                }
                g.DrawEllipse(Ring, pen, p, r, r);
                Glint(g, new Rect(p.X - r, p.Y - r, 2 * r, 2 * r), picked ? selectionLight : null);
                g.DrawEllipse(null, new Pen(Mint, 1.4), p, 18, 18);
                for (int k = 0; k < 4; k++)
                {
                    double t = k * Math.PI / 2;
                    g.DrawLine(new Pen(Mint, 2), p + new Vector(Math.Cos(t) * 12, Math.Sin(t) * 12), p + new Vector(Math.Cos(t) * 26, Math.Sin(t) * 26));
                }
                Text("F1", p, 12, Brushes.White);
            }
            else
            {
                var badge = p;
                if (ActualWidth > 60 && ActualHeight > 46)
                {
                    var origin = new Point(Math.Clamp(x, 29, ActualWidth - 29), Math.Clamp(y, 21, ActualHeight - 21));
                    badge = origin;
                    for (int k = 0; k < 16 && occupied.Exists(pt => Math.Abs(pt.X - badge.X) < 42 && Math.Abs(pt.Y - badge.Y) < 36); k++)
                    {
                        var angle = k * Math.PI / 4;
                        double distance = k < 8 ? 54 : 96;
                        badge = new(Math.Clamp(origin.X + Math.Cos(angle) * distance, 29, ActualWidth - 29), Math.Clamp(origin.Y + Math.Sin(angle) * distance, 21, ActualHeight - 21));
                    }
                    occupied.Add(badge); badges[n] = badge;
                    if ((badge - p).Length > 5) { g.DrawLine(pen, p, badge); g.DrawEllipse(Mint, null, p, 3, 3); }
                }
                Keycap(n.Key, badge, false, 34);
                if (n.Fire)
                {
                    var dot = badge + new Vector(16, -14);
                    g.DrawEllipse(Dark, SelectedRim, dot, 9, 9);
                    g.DrawEllipse(null, new Pen(Mint, 1.3), dot, 5, 5);
                    g.DrawEllipse(Mint, null, dot, 2, 2);
                }
                if (n.Disabled) Text("×", badge + new Vector(-15, -14), 17, Brushes.Orange);
                if (n.Tool != "Tap")
                {
                    string shortName = n.Tool switch { "Repeat" => n.UntilUp ? "∞" : "×" + n.Count, "Swipe" => "↗", "Scroll" => "↕", "Zoom" => n.Angle < 180 ? "+" : "−", "Rotate" => "↻", "Moba" => "M", "Edge" => "↔", "Skill" => "S", "Drag" => "↗", "Macro" => "▶", "Sequence" => "×" + (n.Targets!.Length + 1), _ => "◎" };
                    var center = new Point(badge.X + 14, badge.Y - 15); g.DrawEllipse(Active, null, center, 11, 10); Text(shortName, center, 11, Brushes.White);
                }
            }
            if (n.Layer > 0 || Map.Guidance && n.SourceId > 0)
            {
                var label = (n.Layer == 0 ? "" : Map.Layers[n.Layer - 1] + " + " + Caption(n.Key) + "  ") + (Map.Guidance && n.SourceId > 0 ? Map.Items[n.SourceId - 1].Label : "");
                if (label.Length > 0)
                {
                    if (label.Length > 22) label = label[..21] + "…";
                    var origin = badges.GetValueOrDefault(n, p);
                    double w = Math.Min(ActualWidth, Math.Max(46, 8 * label.Length + 10));
                    var pos = new Point(Math.Clamp(origin.X, w / 2, Math.Max(w / 2, ActualWidth - w / 2)), origin.Y > ActualHeight - 42 ? origin.Y - r - 13 : origin.Y + r + 13);
                    g.DrawRoundedRectangle(Dark, null, new Rect(pos.X - w / 2, pos.Y - 10, w, 20), 10, 10);
                    Text(label, pos, 11, Mint);
                }
            }
            g.Pop();
        }
        if (CanHover && hovered is { } hover && Map.Nodes.Exists(n => ReferenceEquals(n, hover)))
        {
            var corner = DeletePoint(hover);
            g.DrawEllipse(DeleteFill, EditorOutline, corner, 8, 8);
            Text("×", corner, 14, Brushes.White);
            var label = new Point(Math.Clamp(Center(hover).X, 62, Math.Max(62, ActualWidth - 62)),
                Center(hover).Y + EditorHalfHeight(hover) + 15);
            if (label.Y + 10 > ActualHeight) label.Y = Math.Max(10, Center(hover).Y - EditorHalfHeight(hover) - 15);
            g.DrawRoundedRectangle(EditorFill, null, new Rect(label.X - 62, label.Y - 10, 124, 20), 7, 7);
            Text($"X {hover.X:P1}   Y {hover.Y:P1}", label, 10, Brushes.White);
        }
        if (Highlight > 0 && Highlight <= Map.Items.Count && Map.Items[Highlight - 1] is { X: double hx, Y: double hy }
            && !Map.Nodes.Any(n => n.SourceId == Highlight))
        {
            var origin = new Point(hx * ActualWidth, hy * ActualHeight);
            g.DrawEllipse(Dark, new Pen(Mint, 2), origin, 20, 20);
            Text(Highlight.ToString(), origin, 14, Mint);
        }
        if (Editing && pending is Point q) { g.DrawEllipse(Dark, new Pen(Mint, 1), q, 14, 14); Text("+", q, 19, Mint); }
        if (Editing && listening)
        {
            var tip = new Point(ActualWidth / 2, 27);
            g.DrawRoundedRectangle(Dark, Rim, new Rect(tip.X - 126, 10, 252, 34), 17, 17);
            Text("Bấm phím hoặc nút chuột · Esc hủy", tip, 13, Mint);
        }
        g.Pop();
    }
}
