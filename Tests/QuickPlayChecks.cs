using BDuong;
using System.Text.Json;

static class QuickPlayChecks
{
    internal static void Run(Action<bool, string> check)
    {
        foreach (bool usb in new[]{true,false})
        foreach (bool wifi in new[]{true,false})
        foreach (bool smart in new[]{true,false})
        {
            var user = new Preferences { Options = new() { UseHistory=usb, WifiPlayHistory=wifi, SmartFps=smart } };
            var trial = new QuickPlay(user, 20d / 9);
            check(trial.Session.Options.SmartFps == (smart && usb), "Quick play respects smart FPS opt-in");
            ShooterProfile.Apply(user);
            check(user.Options.SmartFps == (smart && usb), "Saved FPS respects smart FPS opt-in");
            user.Options = user.Options with { UseHistory=!usb, WifiPlayHistory=!wifi };
            check(ShooterProfile.Restore(user) && user.Options.UseHistory==!usb &&
                user.Options.WifiPlayHistory==!wifi, "Undo FPS preserves latest history choices");
        }
        Options options = new()
        {
            Fps = 90, Size = 1920, Mbps = 28, UseHistory = false, Learned = 60, Codec = "h265",
            VideoBuffer = 16, Integrated = false, Hardware = false, Uhid = true, LimitDisplay = true
        };
        foreach (var feel in new[]{MouseFeel.Custom,MouseFeel.Raw,MouseFeel.Smooth})
        foreach (bool right in new[]{true,false})
        foreach (int rate in new[]{0,120,240})
        {
            var data = new Preferences { Options = options };
            data.Active.PairMouse(right);
            data.Active.Fps = data.Active.Fps with { Feel=feel, LookHz=rate, Smooth=.15, ReserveCombat=true };
            data.Active.Aim = data.Active.Aim with { Boost=.25, ResponseX=new(.9,1,1.1) };
            var temporary = new QuickPlay(data,20d/9).Session;
            ShooterProfile.Apply(data);
            check(data.Active.Export()==temporary.Active.Export() && data.Active.Fps.Feel==feel &&
                data.Active.Fps.LookHz==rate && data.Active.Fps.ReserveCombat, "Saved and temporary FPS share calibration");
            check(!data.Options.UseHistory && !data.Options.SmartFps &&
                ShooterProfile.Restore(data) && data.Options==options, "Preserve opt-out and undo");
        }
        var source = new Preferences { Options = options };
        source.AppMaps["game.example"] = source.Selected;
        string before = JsonSerializer.Serialize(source);
        var play = new QuickPlay(source, 20d / 9);
        var session = play.Session;
        check(session.Pinned && session.Selected != source.Selected && session.Active.FireButton == "Mouse2" &&
            session.Active.Fps is { FireLock: true, CompactLook: true, PairedMouse: true, Worker: true }, "quick combat");
        check(PlayerMode.Pick(session.Options) == new PlayerMode(true, 0) &&
            session.Options is { UseHistory: false, SmartFps: false, Hardware: false, Codec: "h265", Learned: 0,
                MinimalHud: true, Competition: true, LimitDisplay: true } && WifiGuide.Eligible(session.Options.ForTransport(
                    new Device("demo._adb-tls-connect._tcp", "Demo", "device"))), "quick temporary video");
        var phone = new Phone(34, 2400, 1080, 120, 8000, 37);
        check(Plan.Pick(phone, session.Options).Fps == 120 &&
            Plan.Pick(phone with { BatteryC = 44 }, session.Options).Fps == 60 &&
            Plan.Pick(phone with { Hz = 90 }, session.Options).Fps == 90, "quick respects thermal and phone limits");
        session.Options = session.Options with { Learned = 30 };
        play.Persist();
        check(JsonSerializer.Serialize(source) == before, "unchanged quick play adds no layout or profile changes");
        string fps = session.Selected;
        session.Maps[fps] = Layout.Read(session.Active.Export());
        session.Active.SensitivityY = .84;
        session.AppMaps["second.example"] = fps;
        play.Persist();
        check(source.Maps.Count == 2 && source.Maps[fps].SensitivityY == .84 && source.Active.SensitivityY != .84 &&
            source.Selected != fps && source.AppMaps["second.example"] == fps && source.Options == options,
            "save explicit live changes without overwriting settings");
        source.Selected = fps;
        source.Active.PairMouse(false);
        source.Active.Fps = source.Active.Fps with { Feel = MouseFeel.Adaptive, LookHz = 144, Vertical = new(.6, .7, .8) };
        var custom = new QuickPlay(source, 16d / 9);
        check(custom.Session.Active.FireButton == "Mouse1" && custom.Session.Active.SensitivityY == .84 &&
            custom.Session.Active.Fps == source.Active.Fps, "keep swapped controls, both axes, gain and rate");
        source.Options = options with { Record = true };
        before = JsonSerializer.Serialize(source);
        try { _ = new QuickPlay(source, 2); throw new Exception("quick should not cancel recording"); }
        catch (InvalidDataException) { check(JsonSerializer.Serialize(source) == before, "failed quick leaves source unchanged"); }
        source.Options = options;
        source.Active.Nodes.RemoveAll(n => n.Key == "WASD");
        before = JsonSerializer.Serialize(source);
        try { _ = new QuickPlay(source, 2); throw new Exception("quick needs movement"); }
        catch (InvalidDataException) { check(JsonSerializer.Serialize(source) == before, "failed layout has no side effects"); }
    }
}
