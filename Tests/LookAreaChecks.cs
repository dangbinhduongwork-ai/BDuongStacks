using BDuong;

static class LookAreaChecks
{
    public static void Run(Action<bool, string> check)
    {
        foreach (bool mirrored in new[] { false, true })
        foreach (double aspect in new[] { 4d / 3, 16d / 9, 20d / 9, 9d / 16 })
        {
            var layout = new Layout
            {
                Nodes = [new("WASD", mirrored ? .87 : .13, .78), new("Look", mirrored ? .03 : .97, .97)],
                Aim = new Aim().Balanced() with { StartX = mirrored ? .4 : .6 }, Radius = .08
            };
            var points = new List<Contact>();
            check(layout.Trial()[mirrored ? 1 : 0] == 1, "a sustained sweep toward the pad restarts only once");
            var e = new TouchEngine(layout, points.Add) { Aspect = aspect };
            e.PreparePlayback();
            e.Look(mirrored ? .47 : -.47, .33);
            check(points.Count > 0 && points.All(p => mirrored ? p.X < .5 : p.X > .5), "camera misses floating pad before walking");
            e.Key("W", true);
            var stick = points[^1].Id;
            e.Key("A", true);
            points.Clear();
            for (int i = 0; i < 80; i++) e.Look(i % 2 == 0 ? 1.2 : -1.2, .35, accelerated: true);
            check(e.Count == 2 && points.All(p => p.Id != stick && e.CameraArea.Contains(p.X, p.Y)), "all moves and re-anchors separate from held WASD");
            e.Key("A", false); e.Key("W", false);
            check(e.Count == 1 && points[^1].Id == stick && points[^1].Action == 1, "one independent stick release");
            e.Release();
        }
        var overlap = new Layout { Aim = new(.12, .70, .18, .78, true) };
        var blocked = new TouchEngine(overlap, _ => throw new Exception("camera entered pad"));
        blocked.Look(.1, .1);
        check(!blocked.CameraArea.Usable && blocked.Count == 0, "no unsafe down in a fully covered zone");
        overlap.Aim = new(.02, .4, .42, .85, true, .16, .49);
        var sameSide = blocked.CameraArea;
        check(sameSide.Usable && sameSide.Contains(.16, .49) && sameSide.Bottom < .62, "same-side zone trimmed above fixed stick");
        overlap.Nodes.RemoveAt(0);
        check(blocked.CameraArea == new LookArea(.02, .4, .42, .85), "no pad leaves zone intact");
    }
}
