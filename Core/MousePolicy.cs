using System.Text.Json;

namespace BDuong;

public sealed record MouseSetup(string Key, int Dpi, MouseFeel Feel, bool Worker)
{
    // Bump when the physical meaning of timing or input changes. Old runs
    // stay readable, but cannot train a different pipeline.
    internal static readonly Version FirstCompatibleBuild = new(1,41,0);

    public static MouseSetup From(Layout map)
    {
        var signature = new
        {
            Pipeline = FirstCompatibleBuild.ToString(),
            Stick = map.Nodes.FirstOrDefault(n => n.Key == "WASD" && !n.Disabled),
            map.Pad,
            map.KeepPadCenter,
            map.Deadzone,
            map.SwitchKey,
            map.Radius,
            Buttons = map.Nodes.Where(n => !n.Disabled && (n.Fire || n.Key is "Mouse1" or "Mouse2")),
            map.LeftWhileUnlocked,
            map.Shortcuts,
            map.Aim,
            map.SensitivityX,
            map.SensitivityY,
            Fps = map.Fps with { LookHz = 0, LearnRate = false, Worker = false, LearnWorker = false },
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
    static IEnumerable<PlayRun> Matching(MouseSetup setup, Phone phone, int display, Plan plan, PlayerMode mode,
        string texture, IEnumerable<PlayRun> history, DateTimeOffset now, bool allowWorker)
    {
        var rates = Candidates(plan.Fps);
        var alternate = setup with { Worker = !setup.Worker };
        return history.Where(r => r.Gpu==null && r.Build >= MouseSetup.FirstCompatibleBuild && r.CompleteWindows &&
            r.Matches(phone, display) && r.Device.CurrentHz == phone.CurrentHz && r.Video == plan && r.Mode == mode &&
            r.Texture == texture && r.Ended <= now && r.Ended >= now.AddDays(-30) && Valid(r.Mouse) &&
            (r.Mouse!.Setup == setup || allowWorker && r.Mouse.Setup == alternate) &&
            rates.Contains(r.Mouse.Rate) && PerformanceStudy.Cool(r.PeakC))
            .OrderByDescending(r => r.Ended).DistinctBy(r => r.SessionId);
    }

    public static string Coverage(PlayRun anchor, IEnumerable<PlayRun> history, DateTimeOffset now)
    {
        if (!Valid(anchor.Mouse) || anchor.MonitorHz <= 0)
            return "Chưa đủ mẫu chuột. Cần 100 mẫu thời gian và thông tin màn hình trong mỗi lượt.";
        var group = Matching(anchor.Mouse!.Setup!, anchor.Device, anchor.MonitorHz, anchor.Video, anchor.Mode,
            anchor.Texture, history, now, true).Select(r => r.Mouse!).ToArray();
        string Cell(bool worker, int rate)
        {
            var pair = group.Where(m => m.Setup!.Worker == worker && m.Rate == rate).Take(2).ToArray();
            string text = $"{rate} Hz {pair.Length}/2";
            return pair.Length < 2 ? text : text +
                $" (p95 ≤ {pair.Max(m => m.RawToWrite!.P95):0.##} · p99 ≤ {pair.Max(m => m.RawToWrite!.P99):0.##} ms)";
        }
        string Path(bool worker) => string.Join(" · ", Candidates(anchor.Video.Fps).Select(rate => Cell(worker, rate)));
        return "Phiên có mẫu khớp A trong 30 ngày · Raw → ghi cao nhất của hai lượt gần nhất\nGiao diện · " + Path(false) +
            "\nĐộc lập · " + Path(true);
    }

    static bool Proof(PlayRun run)
    {
        int cap=run.Video.Fps;
        bool Healthy(PlaybackStats s) => s.Count>=30 && s.MeanFps>=cap*115d/120 && s.MeanFps<=cap*1.1 &&
            s.P10Fps>=cap*112d/120 && s.P10Fps<=cap*1.1 && s.LossPercent is >=0 and <.5;
        return run.Stable && PlayEvidence.Reliable(run.Scoped) &&
            Math.Abs((double)run.Seconds-run.Stats.Count)<=run.Seconds*.05 && Healthy(run.Stats) &&
            (run.Checkpoints==null || run.Checkpoints.All(p=>Healthy(p.Video))) &&
            (run.Endurance==null || Healthy(run.Endurance.End));
    }

    public static int Choose(int baseline, MouseSetup setup, Phone phone, int display, Plan plan, PlayerMode mode,
        string texture, IEnumerable<PlayRun> history, DateTimeOffset now) =>
        Decide(baseline, setup, phone, display, plan, mode, texture, history, now, false).Rate;

    public static MouseDecision Decide(int baseline, MouseSetup setup, Phone phone, int display, Plan plan, PlayerMode mode,
        string texture, IEnumerable<PlayRun> history, DateTimeOffset now, bool allowWorker)
    {
        var original = new MouseDecision(baseline, setup.Worker, null, null);
        if (!PerformanceStudy.Cool(phone.BatteryC) || DisplayRate.Nominal(display) < plan.Fps ||
            DisplayRate.Nominal(phone.AutoHz)<plan.Fps ||
            phone.CurrentHz is <24 or >360) return original;
        var rows = Matching(setup, phone, display, plan, mode, texture, history, now, allowWorker)
            .GroupBy(r => (r.Mouse!.Rate, r.Mouse.Setup!.Worker)).Select(g => g.Take(2).ToArray()).Where(g => g.Length == 2).ToArray();
        var current = rows.FirstOrDefault(g => g[0].Mouse!.Rate == baseline && g[0].Mouse!.Setup == setup);
        // Never discard a weak recent window in favour of an older fast one.
        // Only compare independent four-contact sessions at the same video cadence.
        if (current == null || !current.All(Proof)) return original;
        int floor = current.Min(r => r.Stats.P10Fps!.Value);
        double loss = current.Max(r => r.Stats.LossPercent!.Value);
        double best = current.Min(r => r.Mouse!.RawToWrite!.P95);
        double tail = current.Min(r => r.Mouse!.RawToWrite!.P99!.Value);
        double packets = current.Average(r => r.Mouse!.PacketHz);
        bool compareCombat = current.All(r => r.Combat is { Count: >= 100, P99: not null });
        bool SafeInCombat(PlayRun run) => !compareCombat || run.Combat is { Count: >= 100, P99: not null } trial &&
            current.All(r => trial.P95 <= r.Combat!.P95 && trial.P99 <= r.Combat.P99);
        // The generic movement distribution can hide regressions while
        // holding both mouse buttons. Compare independent scoped samples.
        bool SafeWhileScoped(PlayRun run) => Proof(run) && run.Stats.P10Fps>=floor && run.Stats.LossPercent<=loss &&
            current.All(r=>run.Scoped!.P95<=r.Scoped!.P95 && run.Scoped.P99<=r.Scoped.P99);
        var better = rows.Where(g => g != current && g.All(SafeInCombat) && g.All(SafeWhileScoped) &&
            g.All(r => r.Stable && r.Mouse is { ReducedMoves: 0, ClippedSweeps: 0 } m &&
                m.DispatchHz >= .8 * m.Rate && m.PacketHz >= m.Rate && Math.Abs(m.PacketHz - packets) <= packets * .25 &&
                m.LateFrames <= m.Frames * .02 && m.Ui!.P95 < 1000d / m.Rate && m.Write!.P95 <= 2 &&
                m.RawToWrite!.P95 + .5 < best && m.RawToWrite.P99 <= tail) &&
            g.Average(r => r.Stats.MeanFps) >= current.Average(r => r.Stats.MeanFps) * .98)
            .OrderBy(g => g.Max(r => r.Mouse!.RawToWrite!.P95)).ThenBy(g => g[0].Mouse!.Rate).FirstOrDefault();
        return better == null ? original :
            new(better[0].Mouse!.Rate, better[0].Mouse!.Setup!.Worker, tail, packets);
    }
}

public sealed record MouseDecision(int Rate, bool Worker, double? ReferenceTail, double? PacketRate)
{
    public bool Learned => ReferenceTail.HasValue;
    public string Label => $"{Rate} Hz · " + (Worker ? "nhịp độc lập" : "giao diện");
}

// Only independent active windows count. Three consecutive misses veto the
// learned path for this configuration until the next video session.
public sealed class RateWatch
{
    long lastFrames;
    int strikes;
    public void Reset() { lastFrames = 0; strikes = 0; }
    public bool Observe(MouseDecision choice, InputHealth sample, int videoCap, int rendered, double temperature)
    {
        if (!choice.Learned || choice.Worker != sample.Setup?.Worker || sample.Rate != choice.Rate) return false;
        if (temperature >= 43) return true;
        if (sample.Frames < lastFrames) Reset();
        if (sample.Frames - lastFrames < 256 || !MousePolicy.Valid(sample)) return false;
        lastFrames = sample.Frames;
        bool falling = sample.RawToWrite!.P99 > choice.ReferenceTail * 1.1 + .5 ||
            sample.Ui!.P95 > 1000d / choice.Rate || sample.Write!.P95 > 2 ||
            sample.DispatchHz < .8 * choice.Rate || sample.PacketHz < choice.Rate ||
            sample.PacketHz < choice.PacketRate * .65 || rendered >= .35 * videoCap && rendered < .75 * videoCap;
        strikes = falling ? strikes + 1 : 0;
        return strikes >= 3;
    }
}
