namespace BDuong;

// dumpsys gfxinfo <package> framestats. Never persist raw windows, package names or timestamps.
// https://developer.android.com/tools/dumpsys#gfxinfo
public record AndroidFrames(long Latest, double[] Durations)
{
    public FramePacing? Pacing { get; init; }
    public static AndroidFrames Read(string dump, long after = 0)
    {
        long latest = after;
        SortedDictionary<long, long> window = new(), best = new();
        SortedSet<long> gaps = new(), bestGaps = new();
        void SelectWindow()
        {
            if (window.Count > best.Count || window.Count == best.Count && window.Count > 0 &&
                window.Last().Key > best.Last().Key) { best = window; bestGaps = gaps; }
            window = new(); gaps = new();
        }
        int flags = -1, start = -1, end = -1, required = -1;
        using var reader = new StringReader(dump);
        while (reader.ReadLine() is { } raw)
        {
            var line = raw.Trim();
            if (line == "---PROFILEDATA---") { SelectWindow(); required = -1; continue; }
            if (line.Contains("IntendedVsync", StringComparison.Ordinal))
            {
                SelectWindow();
                var header = line.Split(',', StringSplitOptions.TrimEntries);
                flags = Array.IndexOf(header, "Flags");
                start = Array.IndexOf(header, "IntendedVsync");
                end = Array.IndexOf(header, "FrameCompleted");
                required = flags < 0 || start < 0 || end < 0 ? -1 : Math.Max(flags, Math.Max(start, end));
                continue;
            }
            if (required < 0) continue;
            var row = line.Split(',');
            if (row.Length <= required || !long.TryParse(row[start], out var ns) || ns <= after || ns == long.MaxValue) continue;
            if (!long.TryParse(row[end], out var done) || done <= ns || done - ns > 10_000_000_000L) { gaps.Add(ns); continue; }
            latest = Math.Max(latest, ns);
            if (!int.TryParse(row[flags], out var flag) || flag != 0) { gaps.Add(ns); continue; }
            window[ns] = done;
            if (window.Count > 120) window.Remove(window.First().Key);
        }
        SelectWindow();
        List<long> times = [];
        long previous = 0;
        foreach (var (ns, done) in best)
        {
            if (previous > 0 && bestGaps.GetViewBetween(previous, ns).Count > 0) times.Add(0);
            times.Add(done);
            previous = ns;
        }
        return new(latest, [.. best.Select(p => (p.Value - p.Key) / 1_000_000d)]) { Pacing = FramePacing.From(times) };
    }
}
