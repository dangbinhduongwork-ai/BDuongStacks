namespace BDuong;

public static class MovePressure
{
    public static bool CanJoin(ReadOnlySpan<Contact> contacts, long raw, long press, double ageMs)
    {
        if (raw <= 0 || press != 0 || ageMs < 8 || contacts.Length is < 1 or > 2) return false;
        foreach (var c in contacts) if (c.Action != 2) return false;
        return true;
    }
    // Compact only the interior of short collinear runs within old raw packets.
    // Keep every edge, corner and reversal, and sample at least one move in three.
    public static int Reduce(Span<Contact> points, int backlog, double ageMs)
    {
        if (backlog < 4 || ageMs < 8 || points.Length < 3) return points.Length;
        int kept = 1, skipped = 0;
        for (int i = 1; i < points.Length - 1; i++)
        {
            var a = points[kept - 1];
            var b = points[i];
            var c = points[i + 1];
            if (skipped < 2 && a.Action == 2 && b.Action == 2 && c.Action == 2 && a.Id == b.Id && b.Id == c.Id)
            {
                double x = b.X - a.X, y = b.Y - a.Y, u = c.X - b.X, v = c.Y - b.Y;
                double dot = x * u + y * v;
                if (dot > 0 && Math.Abs(x * v - y * u) <= dot * 1e-6)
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
