using BDuong;

static class VideoComparisonChecks
{
    internal static void Run(Action<bool, string> check)
    {
        Plan plan = new(120, 1600, 20, "h264", false, true);
        var trials = VideoTrial.Sequence(plan, ["h264", "h265"]);
        check(trials.Length == 7 && trials[0] == trials[^1] && trials[1].Codec == "h265" &&
            trials[2].Hardware == false && trials.Skip(3).Select(t => t.Buffer).SequenceEqual([4,8,16,0]), "Video sequence");
        check(VideoTrial.Sequence(plan, []).Length == 6, "Do not guess encoder availability");
        var v = new Benchmark("Device", "1600x720", "h264", 120, 15, 14, 116, 9, new(31, 2, 6), true)
            { Decoder = "d3d11va", P10Fps = 95, Environment = new(33,120,35,20) };
        var a = new VideoReading(trials[0], v, null);
        var stable = new VideoReading(trials[3], v with { P10Fps = 106 }, null);
        var cpu = new VideoReading(trials[2], v with { P10Fps = 104, Decoder = "software" }, null);
        check(VideoReading.Suggest([a, stable, a]) == stable.Trial, "clear gain over both references");
        check(VideoReading.Suggest([a, stable, cpu, a]) == cpu.Trial, "prefer no buffer");
        check(VideoReading.Suggest([a, stable with { Trial = trials[5] }, a]) == null, "16 ms needs larger benefit");
        check(VideoReading.Suggest([a, cpu with { Video = cpu.Video with { Decoder = v.Decoder } }, a]) == null, "same decoder fallback");
        foreach (var wrong in new[] { v with { Texture = "720x1600" }, v with { Transport = new(31,2,17) },
            v with { MeanFps = 10 }, v with { Skipped = 100 }, v with { P10Fps = 113 }, v with { Samples = 4 },
            v with { Environment = new(33,120,35,18) }, v with { Decoder = null } })
            check(VideoReading.Suggest([a, stable, a with { Video = wrong }]) == null, "incomparable reference");
        var pulse = new WindowCadence(new(470,16,17), 58, 2, 8);
        var first = a with { Window = pulse };
        check(VideoReading.Suggest([first, stable with { Window = pulse with { LongGaps = 12 } }, first]) == null, "Windows gaps worsened");
    }
}
