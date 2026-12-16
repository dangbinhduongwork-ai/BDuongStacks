namespace BDuong;

public enum TapMode { Press, Hold, Release, Double }

public sealed partial class TouchEngine
{
    enum Phase { Hold, Release, Second, Active }

    sealed class PointTimer(Binding node, string id, Phase phase)
    {
        public readonly Binding Node = node;
        public readonly string Id = id;
        public Phase State = phase;
        public double Elapsed;
    }

    readonly List<PointTimer> pointTimers = new(10);

    bool StartPoint(PointTimer point, bool onRelease = false)
    {
        if (!HasSlots(point.Node.Key, 1)) return false;
        Move(point.Id, point.Node.X, point.Node.Y);
        if (point.Node.ContactMs == 0 && !onRelease) return false;
        point.State = Phase.Active;
        point.Elapsed = 0;
        return true;
    }

    void PointDown(Binding b, string id)
    {
        for (int i = pointTimers.Count - 1; i >= 0; i--)
        {
            var old = pointTimers[i];
            if (old.Id != id) continue;
            pointTimers.RemoveAt(i);
            if (old.State == Phase.Second && old.Node == b)
            {
                if (StartPoint(old)) pointTimers.Add(old);
                return;
            }
            if (old.State == Phase.Active) Up(old.Id);
        }
        if (b.When == TapMode.Press && b.ContactMs == 0)
        {
            Move(id, b.X, b.Y);
            return;
        }
        var point = new PointTimer(b, id, b.When switch
        {
            TapMode.Hold => Phase.Hold,
            TapMode.Release => Phase.Release,
            TapMode.Double => Phase.Second,
            _ => Phase.Active
        });
        if (point.State != Phase.Active || StartPoint(point)) pointTimers.Add(point);
    }

    void PointUp(string id)
    {
        for (int i = pointTimers.Count - 1; i >= 0; i--)
        {
            var point = pointTimers[i];
            if (point.Id != id) continue;
            if (point.State == Phase.Hold) pointTimers.RemoveAt(i);
            else if (point.State == Phase.Release && !StartPoint(point, true)) pointTimers.RemoveAt(i);
            return;
        }
        Up(id);
    }

    void AdvancePoints(double ms)
    {
        for (int i = pointTimers.Count - 1; i >= 0; i--)
        {
            var p = pointTimers[i];
            if (p.State == Phase.Release) continue;
            p.Elapsed += ms;
            if (p.State == Phase.Active)
            {
                if (p.Elapsed < (p.Node.ContactMs > 0 ? p.Node.ContactMs : 32)) continue;
                Up(p.Id);
            }
            else
            {
                if (p.Elapsed < p.Node.TriggerMs) continue;
                if (p.State == Phase.Hold && StartPoint(p)) continue;
            }
            pointTimers.RemoveAt(i);
        }
    }
}
