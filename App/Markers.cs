using System.Globalization;
using System.Windows;
using System.Windows.Media;
using Node = BDuong.Binding;
namespace BDuongStacks;

internal sealed partial class Surface
{
    static readonly Brush Mint = Ink("#73F0E0"), Lavender = Ink("#CEC2FF"), Dark = Ink("#D0181A38"), Active = Ink("#EA6550D7");
    static readonly Typeface Face = new(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.SemiBold, FontStretches.Normal);
    internal static Brush Ink(string hex) { var v = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex)); v.Freeze(); return v; }
    Point Center(Node n) => new(n.X * ActualWidth, n.Y * ActualHeight);
    double Radius(Node n) => n.Key switch { "WASD" => Math.Max(35, ActualHeight * Map.Radius), "Look" => 30, _ => 17 };
    Point Gear(Node n)
    {
        var c = Center(n); var r = Radius(n) * .8;
        return new(Math.Clamp(c.X + r, 10, Math.Max(10, ActualWidth - 10)), Math.Clamp(c.Y + r, 10, Math.Max(10, ActualHeight - 10)));
    }
    Point[] PadPoints(Node n)
    {
        var p = Center(n); double r = Radius(n) * .76;
        return [new(p.X, p.Y - r), new(p.X - r, p.Y), new(p.X, p.Y + r), new(p.X + r, p.Y)];
    }
    static string Caption(string key) => key switch { "Mouse1" => "LMB", "Mouse2" => "RMB", "Mouse3" => "MMB", "Mouse4" => "X1", "Mouse5" => "X2", "WheelUp" => "↑", "WheelDown" => "↓", "LeftShift" => "Shift", "LeftCtrl" => "Ctrl", _ => key.Length == 2 && key[0] == 'D' && char.IsDigit(key[1]) ? key[1..] : key };
    bool Hit(Node n, Point p) => Math.Abs(Center(n).X - p.X) <= Math.Max(Radius(n) + 6, Caption(n.Key).Length * 4 + 7) && Math.Abs(Center(n).Y - p.Y) <= Radius(n) + 6;
    protected override void OnRender(DrawingContext g)
    {
        base.OnRender(g);
        if (Preview && !Editing)
        {
            foreach (var c in indicators.Values)
            {
                var pt = new Point(c.X * ActualWidth, c.Y * ActualHeight);
                g.DrawEllipse(Ink("#697DF9DC"), new Pen(Mint, 2), pt, 24, 24);
                g.DrawEllipse(Brushes.White, null, pt, 4, 4);
            }
        }
        if (!Editing && (Typing || !Labels || !Map.ShowKeys || Map.Visibility == 0)) return;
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
            g.DrawRoundedRectangle(held.Contains(key) ? Active : Dark, new Pen(selectedKey ? Mint : Lavender, selectedKey ? 2 : 1.4), rect, 12, 12);
            Text(caption, pt, 13, Brushes.White);
        }
        for (int i = 0; i < Map.Nodes.Count; i++)
        {
            Node n = Map.Nodes[i]; var p = Center(n); double x = p.X, y = p.Y, r = Radius(n);
            bool picked = Editing && selected == i;
            var pen = new Pen(picked ? Mint : Lavender, 1.6);
            if (n.Key == "WASD")
            {
                g.DrawEllipse(Ink("#75171E3C"), pen, p, r, r);
                g.DrawEllipse(Dark, pen, p, 10, 10);
                var pts = PadPoints(n);
                for (int j = 0; j < 4; j++) Keycap(Map.Pad[j], pts[j], picked && padIndex == j, 26);
            }
            else if (n.Key == "Look")
            {
                g.DrawEllipse(Dark, pen, p, r, r);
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
                if (Editing && n.Tool is "Swipe" or "Scroll")
                {
                    var a = n.Tool == "Scroll" ? (n.Angle >= 180 ? 90 : -90) : n.Angle;
                    var vec = new Vector(Math.Cos(a * Math.PI / 180), Math.Sin(a * Math.PI / 180));
                    var end = p + vec * (n.Distance * ActualHeight);
                    g.DrawLine(pen, p, end);
                    var tip = new Vector(-vec.Y, vec.X) * 5;
                    g.DrawLine(pen, end, end - vec * 9 + tip); g.DrawLine(pen, end, end - vec * 9 - tip);
                }
                if (Editing && n.Targets != null)
                {
                    var prev = p; int index = 1;
                    foreach (var item in n.Targets)
                    {
                        var next = new Point(item.X * ActualWidth, item.Y * ActualHeight);
                        g.DrawLine(pen, prev, next);
                        g.DrawEllipse(Dark, pen, next, 11, 11);
                        Text((++index).ToString(), next, 11, Mint);
                        prev = next;
                    }
                }
                Keycap(n.Key, p, picked, 34);
                if (n.Tool != "Tap")
                {
                    string shortName = n.Tool switch { "Repeat" => "×" + n.Count, "Swipe" => "↗", "Scroll" => "↕", "Zoom" => n.Angle < 180 ? "+" : "−", "Rotate" => "↻", "Moba" => "M", "Edge" => "↔", "Skill" => "S", "Drag" => "↗", "Sequence" => "×" + (n.Targets!.Length + 1), _ => "◎" };
                    var center = new Point(x + 14, y - 15); g.DrawEllipse(Active, null, center, 11, 10); Text(shortName, center, 11, Brushes.White);
                }
            }
            if (picked)
            {
                var gp = Gear(n); g.DrawEllipse(Mint, null, gp, 10, 10); Text("⚙", gp, 13, Dark);
            }
        }
        if (Editing && pending is Point q) { g.DrawEllipse(Dark, new Pen(Mint, 1), q, 14, 14); Text("+", q, 19, Mint); }
        g.Pop();
    }
}
