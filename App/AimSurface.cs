using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace BDuongStacks;

internal sealed partial class Surface
{
    bool choosingZone;
    Point? zoneStart;
    Rect? zoneDraft;
    readonly HashSet<Key> suspending = [];
    internal bool Suspended => suspending.Count > 0;
    internal bool SuspendLook(Key key, bool down)
    {
        lock (InputGate) return SuspendLocked(key, down);
    }
    bool SuspendLocked(Key key, bool down)
    {
        if (key is not (Key.LeftCtrl or Key.RightCtrl)) return false;
        if (down)
        {
            if (!IsKeyboardFocused || !(Locked || Suspended) || !Map.Aim.Suspend || Map.Uses(key.ToString())) return false;
            suspending.Add(key);
            if (Locked)
            {
                Engine.Up("Look");
                Locked = false; LockChanged?.Invoke(); Redraw();
            }
        }
        else
        {
            if (!suspending.Remove(key)) return false;
            if (!Suspended && IsKeyboardFocused && !Editing && !Typing)
            {
                if (direct) { direct = false; Engine.Up("direct"); }
                pointer = null;
                Locked = true; LockChanged?.Invoke(); Redraw();
            }
        }
        return true;
    }

    internal void ArmZone()
    {
        if (!Editing) return;
        Focus(); picking = false; choosingZone = true; zoneStart = null; zoneDraft = null;
        Note?.Invoke("Kéo một khung trên vùng trống của trò chơi.");
    }
    void FinishZone()
    {
        if (zoneDraft is Rect r)
        {
            var a = Map.Aim with { UseZone = true, StartX = null, StartY = null, Left = r.Left / ActualWidth, Top = r.Top / ActualHeight, Right = r.Right / ActualWidth, Bottom = r.Bottom / ActualHeight };
            if (a.Valid()) { Map.Aim = a; Change(); Inspect?.Invoke(); }
            else Note?.Invoke("Hãy chọn vùng rộng và cao ít nhất 5% màn hình.");
        }
        choosingZone = false; zoneStart = null; zoneDraft = null; Redraw();
    }
    void DrawZone(DrawingContext g)
    {
        var a = Map.Aim;
        if (!Map.Has("Look")) return;
        if (Editing && (Selected?.Key == "Look" || choosingZone || Highlight > 0 && Map.Nodes.Any(b => b.Key == "Look" && b.SourceId == Highlight)))
        {
            if (a.UseZone || zoneDraft != null)
            {
                var rect = zoneDraft ?? new Rect(new Point(a.Left * ActualWidth, a.Top * ActualHeight), new Point(a.Right * ActualWidth, a.Bottom * ActualHeight));
                g.DrawRectangle(Ink("#1B83EEDD"), new Pen(Mint, 1.7) { DashStyle = DashStyles.Dash }, rect);
                g.DrawEllipse(Dark, new Pen(Mint, 2), zoneDraft == null ? new Point(a.OriginX * ActualWidth, a.OriginY * ActualHeight) : new Point(rect.Left + rect.Width / 2, rect.Top + rect.Height / 2), 6, 6);
                foreach (var node in Map.Nodes)
                    if (!node.Disabled && node.Key != "Look" && rect.Contains(Center(node)))
                        g.DrawEllipse(null, new Pen(Brushes.Orange, 1.4), Center(node), Radius(node) + 4, Radius(node) + 4);
            }
        }
    }
    void DrawCross(DrawingContext g)
    {
        var a = Map.Aim;
        if (!a.Cross || !Map.Has("Look") || Typing || (Editing ? Selected?.Key != "Look" && Highlight == 0 : !Locked && !a.Always)) return;
        Point c = new(a.X * ActualWidth, a.Y * ActualHeight);
        double r = Math.Clamp(ActualHeight / 60, 6, 20) * a.Size;
        g.PushOpacity(a.Opacity);
        var pen = new Pen(Ink(a.Color), Math.Clamp(r / 5, 1, 4));
        foreach (var axis in new Vector[] { new(1, 0), new(0, 1), new(-1, 0), new(0, -1) })
        {
            g.DrawLine(new Pen(Dark, pen.Thickness + 2), c + axis * (r * .26), c + axis * r);
            g.DrawLine(pen, c + axis * (r * .26), c + axis * r);
        }
        g.Pop();
    }
}
