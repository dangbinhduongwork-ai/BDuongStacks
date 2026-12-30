namespace BDuong;

// One producer (focused UI). The worker only accumulates deltas. It never owns touch
// IDs, calls the dispatcher or writes to Android. UI takes over on an edge or a full ring.
public sealed class MotionWorker : IDisposable
{
    readonly record struct Sample(int X, int Y, Aim Aim, long At, int Dpi, MouseFeel Feel,int Batch);
    readonly Sample[] pending = new Sample[64];
    readonly object gate = new();
    readonly LookFrames frames;
    readonly Thread thread;
    int count;
    bool stopped;

    public MotionWorker(LookFrames target)
    {
        frames = target;
        thread = new Thread(Run) { IsBackground = true, Name = "BDuong motion" };
        thread.Start();
    }

    public void Add(int x, int y, Aim aim, long at, int dpi, MouseFeel feel,int batch=0)
    {
        lock (gate)
        {
            if (stopped) return;
            if (count == pending.Length) Drain();
            pending[count++] = new(x, y, aim, at, dpi, feel,batch);
            if (count == 4) Monitor.Pulse(gate);
        }
    }
    void Run()
    {
        lock (gate)
        {
            while (!stopped)
            {
                if (count < 4) Monitor.Wait(gate);
                if (!stopped) Drain();
            }
        }
    }
    void Drain()
    {
        for (int i = 0; i < count; i++)
        {
            var p = pending[i];
            frames.AddTimed(p.X, p.Y, p.Aim, p.At, p.Dpi, p.Feel,p.Batch);
        }
        count = 0;
    }
    public void Synchronize()
    {
        lock (gate) { if (!stopped) Drain(); }
    }
    public void Dispose()
    {
        lock (gate)
        {
            stopped = true;
            count = 0;
            Monitor.Pulse(gate);
        }
        thread.Join();
        frames.Clear();
    }
}
