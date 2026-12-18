using BDuong;
using System.Text.Json;

static class EditionChecks
{
    public static void Run(Action<bool, string> check)
    {
        var free = Entitlements.Free;
        var pro = Entitlements.ProPreview;
        var phone = new Phone(34, 1440, 3200, 120, 8000, 33);
        void Reject(Action action, string label)
        {
            try { action(); check(false, label); }
            catch (InvalidDataException) { check(true, label); }
        }

        foreach (int fps in new[] { 0, 30, 45, 60, 90, 120, 144, 165, 240 })
        foreach (int size in new[] { -1, 0, 960, 1280, 1600, 1920, 2560, 3840 })
        {
            var options = new Options { Fps = fps, Size = size, SmartFps = true, Preset = VideoPreset.Quality };
            var session = free.Video(options);
            var start = Plan.Pick(phone, session);
            var low = start.UnderLoad(phone, session, false);
            var recover = low.Recover(phone, session);
            check(start.Fps == (fps == 0 ? 60 : Math.Min(fps, 60)) && start.Size == (size == 960 ? 960 : 1280) &&
                recover.Fps <= 60 && recover.Size is > 0 and <= 1280 && !session.SmartFps && !session.UseHistory &&
                options.SmartFps && pro.Video(options) == options, $"edition video {fps}/{size}");
        }
        check(Plan.Pick(phone with { Hz = 30 }, free.Video(new())).Fps == 30 &&
            Plan.Pick(phone, pro.Video(new())).Fps == 120, "Auto respects phone and Pro target");
        var forged = JsonSerializer.Deserialize<Options>("""{"Pro":true,"Fps":240,"Size":-1,"AutoCeiling":240}""")!;
        var limited = Plan.Pick(phone, free.Video(forged));
        check(limited.Fps == 60 && limited.Size == 1280, "settings cannot grant a plan");
        var imported = new SchemeFile("""{"ControlSchemes":[{"Name":"A","GameControls":[]}]}""", "renamed.json");
        Reject(() => free.RequireImport(imported), "detect CFG content regardless of extension");
        pro.RequireImport(imported);
        var map = new Layout();
        map.PlaceTouch("Mouse4", .1, .2);
        map.PlaceTouch("Mouse4", .3, .4);
        free.RequireLayout(map);
        map.PlaceTouch("Mouse4", .5, .6);
        Reject(() => free.RequireLayout(map), "Free third point");
        for (int i = 3; i < 10; i++) map.PlaceTouch("Mouse4", .2, i / 10d);
        pro.RequireLayout(map);
        var full = new Layout { Nodes = [] };
        for (int i = 0; i < 15; i++) full.PlaceTouch("Key" + i, .2, .4);
        free.RequireLayout(full);
        full.PlaceTouch("Key15", .2, .5);
        Reject(() => free.RequireLayout(full), "Free sixteenth node");
        var advanced = new Layout { Fps = new() { MatchAspect = true } };
        Reject(() => free.RequireLayout(advanced), "advanced scaling via JSON");
        var data = new Preferences();
        var before = SchemeFile.Backup(data);
        Reject(() => free.AddCopies(data, [("bad", full, true)]), "oversized import");
        Reject(() => free.AddCopies(data, [("one", new(), true), ("two", new(), false)]), "atomic import");
        check(SchemeFile.Backup(data) == before, "failed imports leave the library intact");
        ShooterProfile.Apply(data, access: free);
        check(data.Maps.Count == 2 && data.Active.Fps.PairedMouse && !data.Options.SmartFps, "free paired shooter");
        ShooterProfile.Verify(data.Active, 20d / 9);
        ShooterProfile.Apply(data, access: free);
        check(data.Maps.Count == 2, "reuse second slot");
        data.Active.SensitivityY = 1.3;
        ShooterProfile.Restore(data);
        var backup = SchemeFile.Backup(data);
        Reject(() => ShooterProfile.Apply(data, access: free), "no third preset via shooter shortcut");
        check(SchemeFile.Backup(data) == backup && data.BeforeShooter == null, "refusal preserves links and undo");
        pro.AddCopies(data, [("ten", map, true)]);
        var original = SchemeFile.Backup(data);
        Reject(() => free.RequireLayout(data.Active), "downgrade cannot run oversized map");
        check(original == SchemeFile.Backup(data) && data.Maps.Count == 3, "downgrade preserves export");
        pro.RequireSpace(127, 1);
        Reject(() => pro.RequireSpace(128, 1), "stay within backup limit");
    }
}
