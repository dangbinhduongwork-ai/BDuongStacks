namespace BDuong;

// Video and selection belong to just this session. A layout explicitly saved
// from the live editor, its application links and Wi-Fi memory can survive it.
public sealed class QuickPlay
{
    readonly Preferences saved;
    readonly Layout initial;
    readonly string name;
    readonly bool temporary;
    public Preferences Session { get; }

    public QuickPlay(Preferences source, double aspect)
    {
        saved = source;
        var original = source.Active;
        var map = ShooterProfile.Prepare(original);
        if (original.Fps.PairedMouse)
        {
            // Respect tuned axes, hand preference, filters and chosen look rate.
            map.Fps = original.Fps with { FireLock = true, Worker = true };
        }
        else map.Fps = map.Fps with { CompactLook = true };
        Session = new()
        {
            Selected = source.Selected, Maps = new(source.Maps), AppMaps = new(source.AppMaps),
            GameLooks = source.GameLooks,
            Options = source.Options, Pinned = true
        };
        name = ShooterProfile.Apply(Session, map, aspect: aspect);
        temporary = !source.Maps.ContainsKey(name);
        initial = Session.Active;
        Session.BeforeShooter = null;
        Session.Options = Session.Options with
        {
            Integrated = true, SmartFps = source.Options.UseHistory, UseHistory = source.Options.UseHistory,
            Learned = 0, Suggestion = null
        };
    }

    public void Persist()
    {
        // The live editor replaces entries on Save. Selecting another scheme,
        // changing video quality or ending a session does not save a new layout.
        foreach (var pair in Session.Maps)
            if (!temporary || pair.Key != name || !ReferenceEquals(pair.Value, initial) ||
                Session.AppMaps.ContainsValue(name))
                saved.Maps[pair.Key] = pair.Value;
        saved.AppMaps = new(Session.AppMaps);
        if (saved.Options.WifiHistory != Session.Options.WifiHistory)
            saved.Options = saved.Options with { WifiHistory = Session.Options.WifiHistory };
    }
}
