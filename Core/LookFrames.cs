using System.Diagnostics;

namespace BDuong;

// Input speed belongs to the raw stream. An early flush on a button edge only
// consumes displacement. It must not change the speed of the following packet.
public sealed class LookFrames(int targetFps, long frequency = 0)
{
    public int Rate { get; } = Math.Clamp(targetFps, 60, 120);
    readonly double units = 120d / (frequency > 0 ? frequency : Stopwatch.Frequency);
    long? previous;
    double distance, duration, x, y, tailX, tailY;
    public bool HasTail => tailX != 0 || tailY != 0;
    bool timed;
    public void Add(int dx, int dy) { x += dx; y += dy; }

    public void AddTimed(int dx, int dy, Aim aim, long ticks, int effectiveDpi = 0)
    {
        if (dx == 0 && dy == 0) return;
        timed = true;
        double gain = 1;
        if (aim.Boost > 0)
        {
            double dt = previous.HasValue ? (ticks - previous.Value) * units : 0;
            previous = ticks;
            if (dt < 0 || dt > 4) { distance = duration = 0; dt = 0; }
            // Estimate counts per 1/120 s, with about one reference frame of memory.
            // Ignore an unknown first interval and cap the effect of a burst of queued events.
            if (dt > 0)
            {
                double keep = 1 / (1 + dt);
                distance = distance * keep + Math.Max(Math.Abs((double)dx), Math.Abs((double)dy));
                duration = duration * keep + dt;
            }
            if (duration > 0)
                gain = aim.Gain(distance / Math.Max(duration, .015) * aim.ReferenceDpi / (effectiveDpi > 0 ? effectiveDpi : aim.MouseDpi));
        }
        x += dx * gain;
        y += dy * gain;
    }

    public void Clear()
    {
        previous = null;
        distance = duration = x = y = tailX = tailY = 0;
        timed = false;
    }

    public void Flush(TouchEngine engine, double smooth = 0)
    {
        // Two-tap FIR, at most one extra tick. Button boundaries flush the full tail.
        double weight = Math.Clamp(smooth, 0, .5);
        bool scaled = timed || HasTail;
        double dx = tailX + x * (1 - weight), dy = tailY + y * (1 - weight);
        tailX = x * weight;
        tailY = y * weight;
        x = y = 0;
        timed = false;
        if (dx == 0 && dy == 0) return;
        engine.Look(dx / 1920d, dy / 1080d, Rate, scaled);
    }
}
