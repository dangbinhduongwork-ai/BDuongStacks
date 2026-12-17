using System.Text.Json;

namespace BDuong;

public sealed record MouseSetup(string Key, int Dpi, MouseFeel Feel, bool Worker)
{
    public static MouseSetup From(Layout map)
    {
        var signature = new
        {
            Pipeline = 2,
            map.Aim,
            map.SensitivityX,
            map.SensitivityY,
            Fps = map.Fps with { LookHz = 0, LearnRate = false, Worker = false },
            Anchor = map.Nodes.FirstOrDefault(n => n.Key == "Look" && !n.Disabled)
        };
        return new(Profiles.Key(JsonSerializer.Serialize(signature)), map.Aim.MouseDpi, map.Fps.Feel, map.Fps.Worker);
    }
}

public static class MousePolicy
{
    public static int[] Candidates(int video) => video switch
    {
        <= 60 => [60, 90, 120],
        <= 90 => [90, 120, 144],
        _ => [120, 144, 240]
    };

    static bool Enough(Latency? sample) => sample is { Count: >= 100, Median: >= 0, P99: >= 0 and < 1000 } &&
        sample.P95 >= sample.Median && sample.P99 >= sample.P95;

    public static bool Valid(InputHealth? s) => s is
    {
        Setup: { Key.Length: 20, Dpi: >= 100 and <= 32000 },
        PacketHz: > 0 and <= 100000, Frames: >= 100, LateFrames: >= 0
    } && s.LateFrames <= s.Frames &&
        Enough(s.RawToWrite) && Enough(s.Ui) && Enough(s.Write);

    // A faster setting needs two independent runs beating both baseline runs. Do not
    // probe by changing the rate while the user is playing or replaying their input.
    public static int Choose(int baseline, MouseSetup setup, Phone phone, int display, Plan plan, PlayerMode mode,
        string texture, IEnumerable<PlayRun> history, DateTimeOffset now)
    {
        if (!PerformanceStudy.Cool(phone.BatteryC) || display <= 0) return baseline;
        var rates = Candidates(plan.Fps);
        var rows = history.Where(r => r.Matches(phone, display) && r.Video == plan && r.Mode == mode &&
            r.Texture == texture && r.Ended <= now && r.Ended >= now.AddDays(-30) && Valid(r.Mouse) &&
            r.Mouse!.Setup == setup && rates.Contains(r.Mouse.Rate) && PerformanceStudy.Cool(r.PeakC))
            .OrderByDescending(r => r.Ended).DistinctBy(r => r.SessionId)
            .GroupBy(r => r.Mouse!.Rate).Select(g => g.Take(2).ToArray()).Where(g => g.Length == 2).ToArray();
        var current = rows.FirstOrDefault(g => g[0].Mouse!.Rate == baseline);
        if (current == null) return baseline;
        double best = current.Min(r => r.Mouse!.RawToWrite!.P95);
        double tail = current.Min(r => r.Mouse!.RawToWrite!.P99!.Value);
        double packets = current.Average(r => r.Mouse!.PacketHz);
        var better = rows.Where(g => g[0].Mouse!.Rate != baseline &&
            g.All(r => r.Stable && r.Mouse is { ReducedMoves: 0, ClippedSweeps: 0 } m &&
                m.DispatchHz >= .8 * m.Rate && m.PacketHz >= m.Rate && Math.Abs(m.PacketHz - packets) <= packets * .25 &&
                m.LateFrames <= m.Frames * .02 && m.Ui!.P95 < 1000d / m.Rate && m.Write!.P95 <= 2 &&
                m.RawToWrite!.P95 + .5 < best && m.RawToWrite.P99 <= tail) &&
            g.Average(r => r.Stats.MeanFps) >= current.Average(r => r.Stats.MeanFps) * .98)
            .OrderBy(g => g.Max(r => r.Mouse!.RawToWrite!.P95)).ThenBy(g => g[0].Mouse!.Rate).FirstOrDefault();
        return better?[0].Mouse!.Rate ?? baseline;
    }
}
