using BDuong;

static class VideoChoiceChecks
{
    public static void Run(Action<bool,string> check)
    {
        var original = new Options { Fps = 144, Size = -1, Mbps = 35, Codec = "h265",
            WifiMode = WifiMode.Light, UsbFast = true, WifiAimAuto = true, UseHistory = false,
            SuperSharp = true, Hardware = false, VideoBuffer = 16, FpsGame = false };
        var phone = new Phone(34, 1080, 2400, 120, 8192, 36);
        foreach (bool wifi in new[]{false,true})
        {
            var device = new Device(wifi ? "192.168.7.9:37000" : "local", "Demo", "device");
            foreach (var choice in Enum.GetValues<VideoChoice>())
            {
                var changed = VideoChoices.Apply(original, choice, wifi);
                var play = changed.ForPlay(device);
                var plan = Plan.Pick(phone, play);
                bool fast = choice == VideoChoice.Competitive, high = choice == VideoChoice.Quality;
                int size = high ? 1920 : wifi && fast ? 1280 : 1600;
                int rate = wifi ? fast ? 14 : high ? 26 : 20 : fast ? 24 : high ? 35 : 30;
                check(plan.Fps == 120 && plan.Size == size && plan.Mbps == rate && plan.Codec == "h265" &&
                    VideoPolicy.Buffer(play) == (fast ? 0 : high ? 8 : 4), $"Video choice {choice} wifi={wifi}");
                check(play.UsesWifiProfile == wifi && (wifi ? changed.UsbFast : changed.WifiMode == WifiMode.Light),
                    "Transport selectors remain independent");
                check(VideoChoices.Selected(changed, wifi) == choice &&
                    VideoChoices.Selected(changed with { Size = -1 }, wifi) == null, "Auto and custom video selection");
                check(changed is { SuperSharp:true, Hardware:false, UseHistory:false, WifiAimAuto:true } &&
                    VideoChoices.Restore(changed with { Audio = false }, original, wifi) == (original with { Audio = false }),
                    "Video undo preserves other changes");
                check(Plan.Pick(phone with { BatteryC = 44 }, play).Fps == 60 &&
                    Plan.Pick(phone, play with { Learned = 90 }).Fps == 90, "Respect Auto limits");
            }
        }
        foreach (var unavailable in new[]{ original with { Uhid = true }, original with { Mapped = false },
            original with { Record = true } })
            check(VideoChoices.Apply(unavailable, VideoChoice.Quality, true) == unavailable &&
                VideoChoices.Selected(unavailable, true) == null, "Skip unsupported sessions");
    }
}
