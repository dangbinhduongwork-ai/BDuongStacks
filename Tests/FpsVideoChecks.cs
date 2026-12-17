using BDuong;

static class FpsVideoChecks
{
    public static void Run(Action<bool, string> check, Phone phone, TuneReport report)
    {
        var auto = new Options { Preset = VideoPreset.Ultra, VideoBuffer = 16 };
        foreach (var (style, fps, size, mb) in new[] {
            (VideoPreset.Ultra, 120, 960, 12), (VideoPreset.FpsPerformance, 120, 1600, 24),
            (VideoPreset.FpsBalanced, 90, 1600, 20), (VideoPreset.FpsQuality, 120, 1920, 35) })
        {
            var options = auto with { Preset = style };
            var plan = Plan.Pick(phone, options);
            check(plan.Fps == fps && plan.Size == size && plan.Mbps == mb, "FPS presets");
            check(Plan.Pick(phone with { BatteryC = 45 }, options).Fps <= 60, "thermal guard");
            var down = plan.UnderLoad(phone, options, false);
            check(down.Size < plan.Size && down.Fps == plan.Fps || size == 960 && down.Fps < plan.Fps,
                "resolution before cap");
            check(down.Recover(phone, options).Size <= down.Size, "do not raise both dimensions and cap");
        }
        check(VideoPolicy.Buffer(auto) == 0 && Plan.Pick(phone, auto with { Fps = 60 }).Mbps == 8, "zero added delay");
        var profile = new TuningProfile(report, TuneMode.Auto, UseCodec: true);
        check(profile.Apply(phone, new() { Mbps = 77 }).Codec == "h264", "codec stays tied to tested bitrate");
        var alternate = report.Alternatives.Single(c => c.Video != null);
        check(!report.Comparable(alternate with { Video = alternate.Video! with { Seconds = 100 } }), "comparable trial duration");
        string? Run(bool busy = true, bool gaps = false, bool probing = false)
        {
            var policy = new MonitorPolicy();
            string? reason = null;
            for (int i = 0; i < 20; i++)
            {
                var sample = gaps && i == 12 ? new Sample(1, 0) : i % 5 >= 3 ? new Sample(96, 24) : new Sample(120, 0);
                reason = policy.Observe(sample, 33, TimeSpan.FromSeconds(30 + i), 120, probing, true, new(25, busy ? 92 : 20, 1));
            }
            return reason;
        }
        check(Run() != null && Run(busy: false) == null && Run(gaps: true) == null && Run(probing: true) == null,
            "only act on sustained motion with recurring PC overload");
    }
}
