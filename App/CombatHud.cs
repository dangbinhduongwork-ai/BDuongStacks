using BDuong;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace BDuongStacks;

// Transparent, non-interactive and drawn only when points change. Coordinates
// are relative to the video surface, never to the desktop or the letterbox.
internal sealed class CombatHud : FrameworkElement
{
    internal readonly AimTrace Trail = new();
    readonly Pen path = new(new SolidColorBrush(Color.FromArgb(203, 255, 215, 75)), 2.5);
    readonly FingerView[] visible = new FingerView[10];
    readonly Pen[] rings = [new(Brushes.White, 2), new(Brushes.Turquoise, 2),
        new(Brushes.Salmon, 2), new(Brushes.Gold, 2), new(Brushes.LightSkyBlue, 2)];
    readonly Pen outline = new(new SolidColorBrush(Color.FromArgb(185, 7, 14, 29)), 5);
    readonly FormattedText?[] captions = new FormattedText?[5];
    double scale;
    internal int Count { get; private set; }

    internal CombatHud()
    {
        IsHitTestVisible = false;
        foreach (var pen in rings) pen.Freeze();
        outline.Freeze();
        path.Freeze();
        ClipToBounds = true;
    }

    internal void Refresh(Surface surface, bool show)
    {
        Span<FingerView> points = stackalloc FingerView[10];
        int n = 0;
        if (show)
        {
            // A diagnostic frame can wait for the next refresh. Never make
            // the dispatcher wait for a pending aim packet to update it.
            if (!surface.InputGate.TryEnter()) return;
            try { n = surface.Engine.CopyFingers(points); }
            finally { surface.InputGate.Exit(); }
        }
        bool changed = Trail.Update(points[..n], Environment.TickCount64);
        if (!changed && n == Count && points[..n].SequenceEqual(visible.AsSpan(0, n))) return;
        points[..n].CopyTo(visible);
        if (n < Count) Array.Clear(visible, n, Count - n);
        Count = n;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Count == 0) return;
        double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (dpi != scale) { Array.Clear(captions); scale = dpi; }
        var track = Trail.Points;
        Point Screen(FingerView p) => new(p.X * ActualWidth, p.Y * ActualHeight);
        for (int j = 1; j < track.Length; j++)
        {
            dc.DrawLine(outline, Screen(track[j-1]), Screen(track[j]));
            dc.DrawLine(path, Screen(track[j-1]), Screen(track[j]));
        }
        foreach (var point in visible.AsSpan(0, Count))
        {
            var p = new Point(point.X * ActualWidth, point.Y * ActualHeight);
            int i = (int)point.Role;
            dc.DrawEllipse(null, outline, p, 13, 13);
            dc.DrawEllipse(null, rings[i], p, 13, 13);
            var text = captions[i] ??= new FormattedText(point.Role switch
            {
                FingerRole.Stick => "CẦN", FingerRole.Fire => "BẮN", FingerRole.Aim => "LIA", FingerRole.Scope => "NGẮM", _ => "CHẠM"
            }, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, new Typeface("Segoe UI Semibold"), 11, rings[i].Brush, dpi);
            double x = Math.Clamp(p.X - text.Width / 2, 5, Math.Max(5, ActualWidth - text.Width - 5));
            double y = p.Y > 40 ? p.Y - 36 : p.Y + 17;
            dc.DrawRoundedRectangle(outline.Brush, null, new(x - 4, y - 1, text.Width + 8, text.Height + 2), 5, 5);
            dc.DrawText(text, new(x, y));
        }
    }

    string? previous;
    int priorCount = -1;
    string display = "";
    internal string Display(string details)
    {
        if (details != previous || priorCount != Count)
        {
            priorCount = Count;
            previous = details;
            display = $"PC · {Count} điểm chạm    {details}";
        }
        return display;
    }

    internal static string Summary(Live live)
    {
        string Tail(InputPath path) => live.Input?.Session?.Samples[(int)path] is { } t
            ? t.P99 is { } high ? $"{t.P95:0.##}/{high:0.##}" : $"{t.P95:0.##}/–" : "–";
        var health = live.Health is { } h ? $" · p10 {h.P10} · bỏ {h.Loss:0.#}%" : "";
        var usb = live.Usb is { } r && live.UsbAge is <= 15 ? $" · USB p95 {r.P95:0.##} ms" :
            live.Wifi is { } w && live.WifiAge is <= 15 ? $" · Wi-Fi p95 {w.P95:0.##} ms" : "";
        var temp = live.Temp > 0 ? $" · pin {live.Temp:0.#} °C" : "";
        var mouse = live.Input is { PacketHz: > 0 } input
            ? $"Chuột ~{input.PacketHz} gói/s · lia {input.DispatchHz} nhịp/s · đặt lại {input.CameraResets} lần · giới hạn {input.ClippedSweeps} lần\n"
            : "";
        return mouse + $"Chiếu {live.Stats?.Rendered.ToString() ?? "–"} FPS · trần {live.Plan.Fps} · {live.Size}{health}{temp}{usb}\n" +
            $"PC đến socket · p95/p99 (ms)    Cần {Tail(InputPath.Steer)}    Bắn {Tail(InputPath.Fire)}    Lia {Tail(InputPath.Motion)}\n" +
            $"Cùng lúc    Cần {Tail(InputPath.CombatSteer)}    Bắn {Tail(InputPath.CombatFire)}    Lia {Tail(InputPath.CombatMotion)}    Lia + ngắm {Tail(InputPath.ScopedMotion)}";
    }
}
