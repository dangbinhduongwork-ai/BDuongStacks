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
        var testPlan = report.Tested with { Fps = b.Cap };
        EffectPeriod Phase(bool on) => new(on, 8, 6, on ? 80 : 89, on ? 54 : 0, new(31, 1, 2), on ? 24 : 0, true);
        var effects = new EffectsReport(b.Model, b.Texture, b.Codec, b.Cap, 32, [Phase(false), Phase(true), Phase(true), Phase(false)])
        {
            PhysicalUsb = true, RunId = report.RunId, Decoder = b.Decoder, P10Off = 87, P10On = 76,
            Environment = MeasurementContext.From(phone, testPlan)
        };
        var study = new PerformanceStudy(phone.Api, phone.Hz, testPlan.Mbps, [b.Cap], [effects, effects, effects],
            [new(b, 36)], 36, 37) { RunId = report.RunId };
        check(study.MotionCost(testPlan, b), "motion cost confirmed by three matching USB comparisons");
        foreach (var nonmatch in new[] { effects with { PhysicalUsb = false }, effects with { P10On = null },
            effects with { RunId = Guid.NewGuid() }, effects with { Decoder = "other" }, effects with { P10Off = 77 } })
            check(!(study with { Effects = [effects, effects, nonmatch] }).MotionCost(testPlan, b), "require consistent motion cost");
        var quiet = profile with { Report = report with { MotionCost = true, Tested = testPlan } };
        check(Decide(original, variant: quiet).Settings == (original with { Competition = true }) &&
            !Decide(original, false, quiet).Settings.Competition, "only reduce motion for matched smart sessions");
        var codec = new CodecTry("h265", b with { P10Fps = 89, Codec = "h265" }, 36);
        var both = profile with { Report = report with { Alternatives = [codec] } };
        check(Decide(original, variant: both).Settings is { Codec: "h265", Hardware: true }, "only one tested change at once");
        foreach (var bad in new TuneReport[] { report with { Captured = now.AddDays(-31) },
            report with { Captured = now.AddSeconds(2) }, report with { RunId = Guid.Empty },
            report with { Levels = [new(b with { PhysicalUsb = false }, 36)] },
            report with { Levels = [new(b with { Transport = new(31, 3, 19) }, 36)] } })
            check(Decide(original, variant: profile with { Report = bad }).Restore == null, "reject stale or simulated trials");
        var poor = new PlayRun(Guid.NewGuid(), now.AddMinutes(-2), phone, 144, plan, b.Texture, 44,
            new(44, 70, 45, 280, 8, 2), 36, 2, null) { Continuous=true };
        check(Decide(original, runs: [poor, poor]).Restore != null, "one session is one vote");
        var other = poor with { SessionId = Guid.NewGuid(), Ended = now.AddMinutes(-4) };
        check(Decide(original, runs: [poor, other with {Continuous=false}]).Restore != null, "no codec vote from gaps");
        check(Decide(original, runs: [poor, other]).Restore == null, "revert after two poor runs");
        check(Decide(original, runs: [poor, other with { MonitorHz = 60 }]).Restore != null, "ignore display change");
        check(Decide(original, runs: [poor, other with { Ended = report.Captured.AddHours(-1) }]).Restore != null, "ignore stale history");
    }
}
