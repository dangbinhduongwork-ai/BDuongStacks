namespace BDuong;

public static class MovePressure
{
    // A press or lift may be batched behind its final camera movement. Spend no
    // time waiting for a batch. Under pressure remove only exact interior points
    // on the wire grid. Retain the final aim pixel, then every edge in order.
    public static int BeforeButton(Span<Contact> batch, int width, int height, int queued, double ageMs, bool burst)
    {
        if (batch.Length < 4 || width is < 1 or > 65535 || height is < 1 or > 65535 ||
            queued < 0 || !double.IsFinite(ageMs) || ageMs < 1000d / (burst ? 240 : 120) ||
            (queued < (burst ? 1 : 2) && ageMs < 1000d/60))
            return batch.Length;
        int n=0;
        while (n<batch.Length && batch[n].Action==2 && batch[n].Id==batch[0].Id)
        {
            if (batch[n].X is not (>=0 and <=1) || batch[n].Y is not (>=0 and <=1)) return batch.Length;
            n++;
        }
        if (n<3 || n==batch.Length || batch[n].Action is not (0 or 1)) return batch.Length;

        return StraightPrefix(batch,n,width,height);
    }

    // The next queue item starts with a button. It remains owned by the FIFO
    // and is never consumed here. Reduce only a stale, single-camera prefix.
    public static int BeforeQueuedButton(Span<Contact> moves, int width, int height, double ageMs, bool burst)
    {
        if (moves.Length < 3 || width is <1 or >65535 || height is <1 or >65535 ||
            !double.IsFinite(ageMs) || ageMs < 1000d/(burst ? 240 : 120)) return moves.Length;
        foreach (var m in moves)
            if (m.Id!=moves[0].Id || m.Action!=2 || m.X is not (>=0 and <=1) || m.Y is not (>=0 and <=1))
                return moves.Length;
        return StraightPrefix(moves,moves.Length,width,height);
    }

    static int StraightPrefix(Span<Contact> batch,int n,int width,int height)
    {
        int kept=1;
        for(int i=1;i<n-1;i++)
        {
            var a=batch[kept-1];
            var b=batch[i];
            var c=batch[i+1];
            long bx=Contact.Pixel(b.X,width), by=Contact.Pixel(b.Y,height);
            long dx=bx-Contact.Pixel(a.X,width), dy=by-Contact.Pixel(a.Y,height);
            long ex=Contact.Pixel(c.X,width)-bx, ey=Contact.Pixel(c.Y,height)-by;
            // Do not create a long jump or collapse a reversal or a corner.
            if (dx*ey==dy*ex && dx*ex+dy*ey>=0 && Math.Max(Math.Abs(dx+ex),Math.Abs(dy+ey))<=24)
                continue;
            batch[kept++]=b;
        }
        if (kept==n-1) return batch.Length;
        batch[(n-1)..].CopyTo(batch[kept..]);
        return kept+batch.Length-n+1;
    }

    // The wire protocol truncates to phone pixels. Under pressure remove
    // only redundant interior MOVE records of an all-camera packet. Keep
    // both endpoints so a corner or a button boundary remains observable.
    public static int UniqueWifi(Span<Contact> moves,int width,int height)
    {
        if(width is <1 or >65535 || height is <1 or >65535 || moves.Length<3)return moves.Length;
        foreach(var p in moves)
            if(p.Id!=moves[0].Id || p.Action!=2 || !double.IsFinite(p.X) || !double.IsFinite(p.Y))return moves.Length;
        int kept=1;
        for(int i=1;i<moves.Length-1;i++)
        {
            var p=moves[i];
            var a=moves[kept-1];
            if(Contact.Pixel(a.X,width)!=Contact.Pixel(p.X,width) || Contact.Pixel(a.Y,height)!=Contact.Pixel(p.Y,height))
                moves[kept++]=p;
        }
        // A small correction can quantize to the same pixel as the final
        // packet. Keep the newest endpoint, never remove the first one.
        var end=moves[^1];
        if(kept>1 && Contact.Pixel(moves[kept-1].X,width)==Contact.Pixel(end.X,width) &&
                     Contact.Pixel(moves[kept-1].Y,height)==Contact.Pixel(end.Y,height))
            kept--;
        moves[kept++]=end;
        return kept;
    }
    // Socket writer only. Back off immediately after a quiet interval.
    public sealed class Burst
    {
        int streak;
        double last;
        public bool Update(int queued, double nowMs, double waitMs, double writeMs)
        {
            if (!double.IsFinite(nowMs) || nowMs <= last || nowMs-last > 80) streak = 0;
            last = nowMs;
            if (queued < 1 || !double.IsFinite(waitMs) || !double.IsFinite(writeMs) ||
                waitMs < 0 || writeMs < 0 || (waitMs < 4 && writeMs < 2))
                streak = 0;
            else streak = Math.Min(3,streak+1);
            return streak >= 2;
        }
    }
    // Early Wi-Fi pressure during four-contact play. Thin only exact straight
    // interior moves. Never join writes or simplify a contact boundary here.
    public static int ScopedWifi(Span<Contact> moves, int backlog, double ageMs, bool burst = false,
        int width = 0, int height = 0)
    {
        if (backlog < (burst ? 1 : 2) || backlog >= 4 || !double.IsFinite(ageMs) ||
            ageMs < 1000d/(burst ? 240 : 120) || moves.Length < 3)
            return moves.Length;
        foreach (var c in moves) if (c.Id != moves[0].Id || c.Action != 2) return moves.Length;
        return Compact(moves,1,width,height,false);
    }
    // One decision for both a single packet and multiple queued packets.
    // For the first delayed scoped shot, remove only duplicate wire pixels.
    // Thin straight lines only on confirmed pressure or a deeper queue.
    public static int Wifi(Span<Contact> moves, int backlog, double ageMs, int width, int height,
        bool combat, bool scoped, bool burst)
    {
        if (backlog < 1 || !double.IsFinite(ageMs) || moves.Length < 3 ||
            ageMs < (burst ? 1000d / 240 : 8)) return moves.Length;
        foreach (var c in moves)
            if (c.Id != moves[0].Id || c.Action != 2 || !double.IsFinite(c.X) || !double.IsFinite(c.Y))
                return moves.Length;

        int count = moves.Length;
        if (burst || scoped && ageMs >= 1000d / 120)
            count = UniqueWifi(moves, width, height);
        if (backlog >= 4 && ageMs >= 8)
            return Reduce(moves[..count], backlog, ageMs, width, height, combat);
        return scoped ? ScopedWifi(moves[..count], Math.Min(backlog, 3), ageMs, burst, width, height) : count;
    }

    // Include single-MOVE packets in the early USB path. Preserve the
    // original thresholds for healthy links and unscoped gestures.
    public static int Usb(Span<Contact> moves, int backlog, double ageMs, int width, int height,
        bool combat, bool scoped, bool burst)
    {
        if (!double.IsFinite(ageMs) || backlog<1 || ageMs<1000d/240 || moves.Length<3) return moves.Length;
        if (!(burst && scoped)) return Reduce(moves,backlog,ageMs,width,height,combat);
        foreach(var c in moves)
            if(c.Action!=2 || c.Id!=moves[0].Id || !double.IsFinite(c.X) || !double.IsFinite(c.Y))
                return moves.Length;
        int length=UniqueWifi(moves,width,height);
        return backlog>=4 && ageMs>=8 ? Reduce(moves[..length],backlog,ageMs,width,height,combat)
            : ScopedUsb(moves[..length],backlog,ageMs,width,height);
    }

    // The USB fast profile has no video buffer. During sustained congestion,
    // only reduce redundant interior points older than a 240 Hz tick.
    public static int ScopedUsb(Span<Contact> moves, int backlog, double ageMs, int width = 0, int height = 0)
    {
        if (backlog < 1 || !double.IsFinite(ageMs) || ageMs < 1000d/240 || moves.Length<3) return moves.Length;
        foreach(var c in moves) if(c.Action!=2 || c.Id!=moves[0].Id) return moves.Length;
        return Compact(moves,1,width,height,false);
    }
    public static bool CanJoin(ReadOnlySpan<Contact> contacts, long raw, long press, double ageMs, bool wifiBurst=false)
    {
        if (raw <= 0 || press != 0 || !double.IsFinite(ageMs) || ageMs < (wifiBurst ? 1000d/240 : 8) ||
            contacts.Length is < 1 or > 32) return false;
        foreach (var c in contacts) if (c.Action != 2 || c.Id != contacts[0].Id) return false;
        return true;
    }
    // The second sample may be slightly off a line due to sensor quantization.
    // Bound the permitted perpendicular error to a quarter pixel on the touch grid.
    static bool NearLine(double x, double y, double u, double v, int width, int height)
    {
        if (width <= 0 || height <= 0) return false;
        x *= width; y *= height; u *= width; v *= height;
        double cross = x * v - y * u;
        return x * u + y * v > 0 && cross * cross * 16 <= (x + u) * (x + u) + (y + v) * (y + v);
    }

    // Compact only the interior of short collinear runs within old raw packets.
    // Keep every edge, corner and reversal. In combat, only thin dense straight
    // runs further if already two 120 Hz frames behind and eight packets deep.
    public static int Reduce(Span<Contact> points, int backlog, double ageMs, int width = 0, int height = 0, bool combat = false)
    {
        if (backlog < 4 || !double.IsFinite(ageMs) || ageMs < 8 || points.Length < 3) return points.Length;
        int limit = combat && ageMs >= 1000d / 60 && backlog >= 8 ? 5 : 2;
        return Compact(points,limit,width,height,ageMs>=12);
    }

    static int Compact(Span<Contact> points,int limit,int width,int height,bool allowNoise)
    {
        int kept = 1, skipped = 0;
        for (int i = 1; i < points.Length - 1; i++)
        {
            var a = points[kept - 1];
            var b = points[i];
            var c = points[i + 1];
            if (skipped < limit && a.Action == 2 && b.Action == 2 && c.Action == 2 && a.Id == b.Id && b.Id == c.Id)
            {
                double x = b.X - a.X, y = b.Y - a.Y, u = c.X - b.X, v = c.Y - b.Y;
                double dot = x * u + y * v;
                // Check the would-be gap from the last retained sample, not
                // just the two original steps. Never split an existing step.
                if (dot > 0 && (width == 0 && height == 0 ||
                    width is >0 and <=65535 && height is >0 and <=65535 &&
                    Math.Abs(Contact.Pixel(c.X,width)-Contact.Pixel(a.X,width)) <= 24 &&
                    Math.Abs(Contact.Pixel(c.Y,height)-Contact.Pixel(a.Y,height)) <= 24) &&
                    (Math.Abs(x * v - y * u) <= dot * 1e-6 ||
                    skipped == 0 && allowNoise && NearLine(x, y, u, v, width, height)))
                {
                    skipped++;
                    continue;
                }
            }
            skipped = 0;
            points[kept++] = b;
        }
        points[kept++] = points[^1];
        return kept;
    }
}
