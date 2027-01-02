namespace BDuong;

public sealed partial class TouchEngine
{
    // One snapshot per playback layout. Edits never mutate this lookup table.
    sealed class PlaybackIndex
    {
        internal readonly Dictionary<string, Binding[]>[] Layers = [new(), new(), new()];
        internal readonly HashSet<string> Keys = new(StringComparer.Ordinal);
        internal readonly bool MapsLeft;
        internal readonly Binding[] Fire;
        internal readonly Obstacle[] Obstacles;
        internal readonly Dictionary<(double X, double Y), string> FireSlots = [];
        public PlaybackIndex(Layout source)
        {
            foreach (var group in source.Nodes.Where(n => !n.Disabled).GroupBy(n => (n.Layer, n.Key)))
            {
                Layers[group.Key.Layer].Add(group.Key.Key, group.ToArray());
                Keys.Add(group.Key.Key);
            }
            if (Keys.Contains("WASD")) Keys.UnionWith(source.Pad);
            foreach (var key in source.Layers) if (key.Length != 0) Keys.Add(key);
            if (source.Shortcuts is { } shortcuts)
            {
                if(shortcuts.Toggle.Length>0) Keys.Add(shortcuts.Toggle);
                if(shortcuts.Suspend.Length>0) Keys.Add(shortcuts.Suspend);
            }
            if (source.Fps.DpiKey.Length > 0) Keys.Add(source.Fps.DpiKey);
            if (source.Fps.SprintKey.Length > 0) Keys.Add(source.Fps.SprintKey);
            if (source.Fps.WalkKey.Length > 0) Keys.Add(source.Fps.WalkKey);
            if (source.Fps.RightScale != 1 || source.Fps.Vertical?.Ads != null) Keys.Add("Mouse2");
            if (source.SwitchKey.Length != 0) Keys.Add(source.SwitchKey);
            MapsLeft = source.MapsFreeLeft();
            Fire = source.Nodes.Where(n => n.Fire && !n.Disabled).ToArray();
            Obstacles = Obstacle.All(source);
            foreach (var n in Fire) FireSlots.TryAdd((n.X, n.Y), "#fire" + FireSlots.Count);
        }
    }
    PlaybackIndex? playback;
    public void BeginEdit() => playback = null;
    public void PreparePlayback()
    {
        if (pressed.Count != 0 || active.Count != 0 || Moving) throw new InvalidOperationException("Release input before rebuilding the layout.");
        areaCache = default;
        playback = new PlaybackIndex(layout);
    }
    public bool Uses(string key) => playback?.Keys.Contains(key) ?? layout.Uses(key);
    public bool MapsFreeLeft => playback?.MapsLeft ?? layout.MapsFreeLeft();
    public bool NeedsPointer
    {
        get
        {
            if (dragFire != null) return true;
            foreach (var key in pressed)
                if (latched.TryGetValue(key, out var n) && n.Tool is "Moba" or "Skill" or "Free" or "Edge") return true;
            return false;
        }
    }
    Binding? Match(string key, int layer)
    {
        if (playback != null) return playback.Layers[layer].TryGetValue(key, out var group) ? group[0] : null;
        foreach (var node in layout.Nodes)
            if (!node.Disabled && node.Key == key && node.Layer == layer) return node;
        return null;
    }
}
