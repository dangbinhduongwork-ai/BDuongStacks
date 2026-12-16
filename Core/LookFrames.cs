namespace BDuong;

// Owned by the input dispatcher. A delayed wakeup flushes exactly one frame.
public sealed class LookFrames(int targetFps)
{
    public int Rate { get; } = Math.Clamp(targetFps, 60, 120);
    long x, y;
    public void Add(int dx, int dy) { x += dx; y += dy; }
    public void Clear() { x = y = 0; }
    public void Flush(TouchEngine engine)
    {
        if (x == 0 && y == 0) return;
        var (dx, dy) = (x, y);
        Clear();
        engine.Look(dx / 1920d, dy / 1080d, Rate);
    }
}
