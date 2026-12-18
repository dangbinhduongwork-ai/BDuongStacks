namespace BDuong;

// Deterministic, bounded gestures. Only the focused WPF surface advances time.
public sealed partial class TouchEngine
{
    sealed record Motion(Binding Node)
    {
        public double Milliseconds;
        public int Taps = 1;
        public int Step;
        public bool Down, Midpoint;
    }
    readonly Dictionary<string, Motion> motions = [];
    // Snapshot before iterating because completed gestures remove their own entry.
    readonly List<Motion> frameMotions = new(10);
    public bool Moving => steering || motions.Count > 0 || pointTimers.Exists(static p => p.State != Phase.Release);

    bool Begin(Binding node)
    {
        if (motions.ContainsKey(node.Key)) return false;
        bool two = node.Tool == "Zoom";
        if (!HasSlots(node.Key, two ? 2 : 1)) return false;
        if (node.Macro != null)
        {
            if (!node.Macro.Valid()) return false;
            var macro = motions[node.Key] = new Motion(node);
            Play(macro);
            return true;
        }
        if (node.Pulse)
        {
            motions[node.Key] = new(node); Move(node.Key, node.X, node.Y); return true;
        }
        if (node.Tool == "Moba") return true; // Wait until the pointer exits the deadzone.
        if (node.Tool == "Sequence")
        {
            var motion = new Motion(node);
            motions[node.Key] = motion;
            Sequence(motion);
            return true;
        }
        if (node.Tool == "Drag")
        {
            motions[node.Key] = new(node);
            Move(node.Key, node.X, node.Y);
            return true;
        }
        if (node.Tool is "Repeat" or "Swipe" or "Zoom" or "Rotate" or "Scroll")
        {
            motions[node.Key] = new(node);
            Animate(node, 0);
        }
        else Move(node.Key, node.X, node.Y);
        return true;
    }

    // Each step waits for its own delay, presses for at least 20 ms, then releases.
    void Sequence(Motion motion)
    {
        var n = motion.Node;
        if (motion.Down)
        {
            if (motion.Milliseconds < 20) return;
            Up(n.Key);
            motion.Down = false;
            motion.Milliseconds = 0;
            if (++motion.Step > n.Targets!.Length) { motions.Remove(n.Key); return; }
        }
        var point = motion.Step == 0 ? new GestureTarget(n.X, n.Y, n.StartDelay) : n.Targets![motion.Step - 1];
        if (motion.Milliseconds < point.Delay) return;
        if (!HasSlots(n.Key, 1)) { motions.Remove(n.Key); return; }
        Move(n.Key, point.X, point.Y);
        motion.Down = true;
        motion.Milliseconds = 0;
    }

    public void Advance(double ms)
    {
        if (!double.IsFinite(ms) || ms <= 0) return;
        AdvanceSteering(ms);
        AdvancePoints(ms);
        frameMotions.Clear();
        frameMotions.AddRange(motions.Values);
        foreach (var motion in frameMotions)
        {
            if (!motions.TryGetValue(motion.Node.Key, out var running) || running != motion) continue;
            var n = motion.Node;
            motion.Milliseconds += ms;
            if (n.Macro != null) { Play(motion); continue; }
            if (n.Pulse)
            {
                if (motion.Milliseconds >= 24) { Up(n.Key); motions.Remove(n.Key); }
                continue;
            }
            if (n.Tool == "Sequence") { Sequence(motion); continue; }
            if (n.Tool == "Drag")
            {
                if (motion.Milliseconds <= n.StartDelay) continue;
                var end = n.Targets![0];
                double ratio = Math.Min(1, (motion.Milliseconds - n.StartDelay) / n.Duration);
                Move(n.Key, n.X + (end.X - n.X) * ratio, n.Y + (end.Y - n.Y) * ratio);
                if (ratio == 1) motions.Remove(n.Key); // Hold endpoint until key up.
                continue;
            }
            double t = Math.Min(1, motion.Milliseconds / n.Duration);
            if (n.Tool == "Repeat")
            {
                if (t >= .45) Up(n.Key);
                if (t == 1 && (n.UntilUp || motion.Taps < n.Count))
                {
                    if (!HasSlots(n.Key, 1)) { motions.Remove(n.Key); continue; }
                    // Keep small tick overshoot but never replay a backlog after a stall.
                    motion.Milliseconds = Math.Min(motion.Milliseconds - n.Duration, n.Duration * .25);
                    if (!n.UntilUp) motion.Taps++;
                    Animate(n, 0);
                    continue;
                }
            }
            else
            {
                if (n.Tool == "Scroll" && !motion.Midpoint && t >= .5)
                {
                    if (t > .5) Animate(n, .5);
                    motion.Midpoint = true;
                }
                Animate(n, t);
            }
            if (t == 1)
            {
                Up(n.Key + "#2"); Up(n.Key);
                motions.Remove(n.Key);
            }
        }
    }

    void Animate(Binding n, double t)
    {
        var angle = n.Angle * Math.PI / 180d;
        double r = n.Distance;
        if (n.Tool == "Zoom")
        {
            double spread = r * (.1 + .9 * (n.Angle >= 180 ? 1 - t : t)) / Aspect;
            Move(n.Key, n.X - spread, n.Y);
            Move(n.Key + "#2", n.X + spread, n.Y);
        }
        else if (n.Tool == "Rotate")
        {
            angle = t * Math.PI * (n.Angle >= 180 ? -1 : 1);
            Move(n.Key, n.X + Math.Cos(angle) * r / Aspect, n.Y + Math.Sin(angle) * r);
        }
        else
        {
            if (n.Tool == "Scroll") angle = n.Angle >= 180 ? Math.PI / 2 : -Math.PI / 2;
            Move(n.Key, n.X + t * r * Math.Cos(angle) / Aspect, n.Y + t * r * Math.Sin(angle));
        }
    }

    // An unbound wheel drives a short finger swipe in touch-only apps.
    public void Wheel(double x, double y, int delta)
    {
        if (delta == 0) return;
        const string key = "#wheel";
        if (motions.Remove(key, out var previous))
        {
            if (!previous.Midpoint) Animate(previous.Node, .5);
            Animate(previous.Node, 1);
            Up(key);
        }
        double distance = Math.Clamp(Math.Abs((double)delta) / 120 * .12, .025, .36);
        double start = Math.Clamp(y, distance, 1 - distance);
        Begin(new(key, x, start, "Scroll", distance, delta > 0 ? 180 : 0, 60));
    }

    // Absolute pointer movement relative to the virtual pad or skill anchor.
    public void Pointer(double x, double y)
    {
        if (dragFire != null)
        {
            Look(x - dragX, y - dragY);
            dragX = x;
            dragY = y;
        }
        foreach (string key in pressed)
        {
            var n = latched.GetValueOrDefault(key);
            if (n == null || n.Tool is not ("Moba" or "Skill" or "Free" or "Edge")) continue;
            double dx = (x - n.X) * Aspect, dy = y - n.Y;
            if (n.Tool == "Moba")
            {
                Steer(n, dx / n.Distance, dy / n.Distance);
                continue;
            }
            if (n.Tool == "Edge")
            {
                dx = x < .05 ? 1 : x > .95 ? -1 : 0;
                dy = y < .05 ? 1 : y > .95 ? -1 : 0;
                if (dx == 0 && dy == 0) { Up(key); continue; }
                if (!active.ContainsKey(key)) Move(key, n.X, n.Y);
            }
            var magnitude = Math.Sqrt(dx * dx + dy * dy);
            double scale = magnitude > 0 ? Math.Min(1, n.Distance / magnitude) : 0;
            Move(key, n.X + dx * scale / Aspect, n.Y + dy * scale);
        }
    }
}
