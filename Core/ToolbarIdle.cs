namespace BDuong;

public sealed class ToolbarIdle
{
    long last;
    bool wasFull;
    public bool Show(bool fullscreen, bool pinned, bool atTop, long now)
    {
        if (!fullscreen || !wasFull || pinned || atTop || now<last) last=now;
        wasFull=fullscreen;
        return !fullscreen || now-last<2500;
    }
}
