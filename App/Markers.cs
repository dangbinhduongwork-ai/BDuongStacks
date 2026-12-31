using System.Globalization;
using System.Windows;
using System.Windows.Media;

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
    static readonly Brush KeyFace = Tint("#FFFFFFFF","#F1EFF9FF","#DEE0EFFF");
    static readonly Brush KeyInk = Ink("#11213F");
    static readonly Pen KeyOutline = Outline(Ink("#8C15203C"),1.25);
    static readonly Brush DeleteFill = Ink("#FF923B50");
    static readonly Pen EditorOutline = Outline(Ink("#AFB7CFDC"), 1);

    string LockCaption => Map.Shortcuts?.Toggle is {Length:>0} key ? key : "F1";
    double EditorHalfWidth(Node node) => node.Key == "WASD" ? Radius(node) :
        Math.Max(13, Caption(node.Key == "Look" ? LockCaption : node.Key).Length * 3.8 + 7);
    double EditorHalfHeight(Node node) => node.Key == "WASD" ? Radius(node) : 13;
    Point DeletePoint(Node node)
    {
        var p = Center(node);
        double y=p.Y-EditorHalfHeight(node);
        if(y<9 && p.Y+EditorHalfHeight(node)<=ActualHeight-9) y=p.Y+EditorHalfHeight(node);
        return new(Math.Clamp(p.X + EditorHalfWidth(node),9,Math.Max(9,ActualWidth-9)),
            Math.Clamp(y,9,Math.Max(9,ActualHeight-9)));
    }
    Point SettingsPoint(Node node)
    {
        var p=Center(node);
        var cross=DeletePoint(node);
        double x=Math.Clamp(p.X-EditorHalfWidth(node),9,Math.Max(9,ActualWidth-9));
        if (cross.X-x<20) x=cross.X+20<ActualWidth-9 ? cross.X+20 : Math.Max(9,cross.X-20);
        return new(x,cross.Y);
    }
    bool OnSettings(Node node,Point p) => (SettingsPoint(node)-p).Length<=9 && !OnDelete(node,p);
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
            next = hovered != null && Map.Nodes.Exists(n => ReferenceEquals(n, hovered)) && (OnDelete(hovered, p) || OnSettings(hovered,p))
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
        var p = Center(n); double r = Radius(n) * .65;
        return [new(p.X, p.Y - r), new(p.X - r, p.Y), new(p.X, p.Y + r), new(p.X + r, p.Y)];
    }
    internal static string Caption(string key) => key switch { "Oem3" => "` ~", "LeftAlt" => "Alt", "Capital" => "Caps", "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", "Mouse4" => "X1", "Mouse5" => "X2", "WheelUp" => "↑", "WheelDown" => "↓", "LeftShift" => "Shift", "LeftCtrl" => "Ctrl", _ => key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]) ? key[1..] : key };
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
        bool Down(string key) => !StillLabels && held.Contains(key);
        void Text(string label, Point at, double size, Brush brush)
        {
            var ft = new FormattedText(label, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, Face, size, brush, VisualTreeHelper.GetDpi(this).PixelsPerDip);
            g.DrawText(ft, new Point(at.X - ft.Width / 2, at.Y - ft.Height / 2 - 1));
        }
        for (int i = 0; i < Map.Nodes.Count; i++)
        {
            Node n = Map.Nodes[i]; var p = Center(n); double x = p.X, y = p.Y, r = Radius(n);
            if (!Editing && !Engine.Visible(n, !StillLabels)) continue;
            bool picked = Editing && (selected == i || selection.Contains(i) || Highlight > 0 && n.SourceId == Highlight);
            g.PushOpacity(picked ? 1 : Highlight > 0 ? .34 : n.Disabled ? .5 : 1);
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
            bool hot = picked || Down(n.Key);
            var rim = hot ? SelectedRim : Editing ? KeyOutline : EditorOutline;
            var face = Editing ? hot ? Mint : KeyFace : EditorFill;
            var ink = Editing ? KeyInk : Brushes.White;
            if (n.Key == "WASD")
            {
                g.DrawEllipse(EditorFill, hot ? SelectedRim : EditorOutline, p, r, r);
                var directions = PadPoints(n);
                var size=Math.Clamp(r*.53,18,34);
                g.DrawEllipse(null,EditorOutline,p,4,4);
                for (int j=0;j<4;j++)
                {
                    var pt=directions[j];
                    string key=Caption(Map.Pad[j]);
                    double width=Math.Max(size,key.Length*6+6);
                    if(Editing || Down(Map.Pad[j]))
                        g.DrawRoundedRectangle(Down(Map.Pad[j]) ? Mint : KeyFace,KeyOutline,
                            new Rect(pt.X-width*.5,pt.Y-size*.5,width,size),size*.3,size*.3);
                    Text(key,pt,11,Editing || Down(Map.Pad[j]) ? KeyInk : Brushes.White);
                }
            }
            else
            {
                double half = EditorHalfWidth(n);
                g.DrawRoundedRectangle(face, rim, new Rect(x - half, y - 13, half * 2, 26), 13, 13);
                Text(Caption(n.Key == "Look" ? LockCaption : n.Key), p, 12, ink);
            }
            g.Pop();
        }
        if (CanHover && hovered is { } hover && Map.Nodes.Exists(n => ReferenceEquals(n, hover)))
        {
            var gear=SettingsPoint(hover);
            g.DrawEllipse(EditorFill,EditorOutline,gear,8,8);
            var pen=Outline(Mint,1.5);
            g.DrawEllipse(null,pen,gear,3.2,3.2);
            for(int i=0;i<8;i++)
            {
                double theta=Math.PI*i/4;
                var dir=new Vector(Math.Cos(theta),Math.Sin(theta));
                g.DrawLine(pen,gear+dir*3.6,gear+dir*5.4);
            }
            var corner = DeletePoint(hover);
            g.DrawEllipse(DeleteFill, EditorOutline, corner, 8, 8);
            Text("×", corner, 14, Brushes.White);
            var label = new Point(Math.Clamp(Center(hover).X, 62, Math.Max(62, ActualWidth - 62)),
                Center(hover).Y + EditorHalfHeight(hover) + 15);
            if (corner.Y>Center(hover).Y) label.Y=corner.Y+22;
            if (label.Y + 10 > ActualHeight) label.Y = Math.Max(10, corner.Y - 22);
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
