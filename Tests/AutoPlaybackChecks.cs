using BDuong;

static class AutoPlaybackChecks
{
    public static void Run(Action<bool, string> check, Phone phone, TuneReport report)
    {
        var now = report.Captured.AddHours(2);
        var profile = new TuningProfile(report, TuneMode.Auto);
        var original = profile.Apply(phone, new() { MonitorHz = 144, SmartFps = true });
        PlaybackTrial Decide(Options options, bool usb = true, TuningProfile? variant = null, PlayRun[]? runs = null) =>
            PlaybackTrial.Choose(phone, options, variant ?? profile, usb, runs ?? [], now);
        var trial = Decide(original);
        var plan = Plan.Pick(phone, trial.Settings);
        check(trial.Restore == Plan.Pick(phone, original) && !trial.Settings.Hardware && plan.Fps == 90,
            "Auto FPS tries same-cap software decoder with rollback");
        foreach (var ignore in new Options[] { original with { SmartFps = false }, original with { UseHistory = false },
            original with { FpsGame = false }, original with { Size = 1600 }, original with { Mbps = 30 },
            original with { Record = true }, original with { Fps = 90 }, original with { MonitorHz = 0 },
            original with { Preset = VideoPreset.Ultra } })
            check(Decide(ignore).Settings == ignore && Decide(ignore).Restore == null, "respect manual choices and evidence");
        check(Decide(original, false).Restore == null && Decide(original, variant: profile with { Mode = TuneMode.Off }).Restore == null,
            "no trials over Wi-Fi or opted out");
        var b = report.Baseline;
        var codec = new CodecTry("h265", b with { P10Fps = 89, Codec = "h265" }, 36);
        var both = profile with { Report = report with { Alternatives = [codec] } };
        check(Decide(original, variant: both).Settings is { Codec: "h265", Hardware: true }, "only one tested change at once");
        foreach (var bad in new TuneReport[] { report with { Captured = now.AddDays(-31) },
            report with { Captured = now.AddSeconds(2) }, report with { RunId = Guid.Empty },
            report with { Levels = [new(b with { PhysicalUsb = false }, 36)] },
            report with { Levels = [new(b with { Transport = new(31, 3, 19) }, 36)] } })
            check(Decide(original, variant: profile with { Report = bad }).Restore == null, "reject stale or simulated trials");
        var poor = new PlayRun(Guid.NewGuid(), now.AddMinutes(-2), phone, 144, plan, b.Texture, 44,
            new(44, 70, 45, 280, 8, 2), 36, 2, null);
        check(Decide(original, runs: [poor, poor]).Restore != null, "one session is one vote");
        var other = poor with { SessionId = Guid.NewGuid(), Ended = now.AddMinutes(-4) };
        check(Decide(original, runs: [poor, other]).Restore == null, "revert after two poor runs");
        check(Decide(original, runs: [poor, other with { MonitorHz = 60 }]).Restore != null, "ignore display change");
        check(Decide(original, runs: [poor, other with { Ended = report.Captured.AddHours(-1) }]).Restore != null, "ignore stale history");
    }
}
