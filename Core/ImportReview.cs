namespace BDuong;

public record CfgItem(int Id, string Type, string Key, double? X, double? Y, string Label, string Category,
    string Alternate, string Note, string[] Commands, int Count, int Delay, bool UntilUp);

public partial record Layout
{
    public string Scheme { get; set; } = "";
    public List<CfgItem> Items { get; set; } = [];
    public bool GameFunctions { get; set; }
    public bool Blocked(string key) => Shortcuts?.Assigned(key) == true || Reserved.Contains(key) && !(GameFunctions && key is "F2" or "F3");

    bool ValidImport()
    {
        if (Scheme is not { Length: <= 96 } || Items == null || Items.Count > 128
            || Items.Where((c, i) => c == null || c.Id != i + 1 ||
                new[] { c.Type, c.Key, c.Label, c.Category, c.Alternate, c.Note }.Any(s => s is not { Length: <= 256 })
                || c.X is < 0 or > 1 || c.Y is < 0 or > 1
                || c.Commands is not { Length: <= 64 } || c.Commands.Any(s => s is not { Length: <= 160 })).Any()
            || Nodes.Any(b => b.SourceId < 0 || b.SourceId > Items.Count || b.Disabled && b.Key is "Look" or "WASD"
                || b.Together && (b.Disabled || b.Tool != "Tap"))) return false;
        return Nodes.Where(b => !b.Disabled).GroupBy(b => (b.Key, b.Layer))
            .All(g => g.Count() == 1 || g.Count() <= 10 && g.All(b => b.Together));
    }

    public bool Near(Binding b) => Nodes.Any(n => !ReferenceEquals(n, b) && Math.Abs(n.X - b.X) < .004 && Math.Abs(n.Y - b.Y) < .004);

    // Only explicit user assignments enable inactive CFG points. Import itself stays inert.
    public void Resolve(int index, string mode, string key = "")
    {
        var node = Nodes[index];
        if (node.Tool is "Look" or "WASD") throw new InvalidDataException("Chỉnh nút đặc biệt trong trình sửa.");
        if (mode == "all") { JoinAllTouches(index); return; }
        if (mode == "off") { Nodes[index] = node with { Disabled = true, Together = false }; UngroupSingletons(); return; }
        if (mode != "assign") key = node.Key;
        CheckTrigger(key);
        if (mode is "assign" or "group")
        {
            if (mode == "group" && !Nodes.Where((_, i) => i != index).Any(n => !n.Disabled && n.Key == key && n.Layer == node.Layer))
                throw new InvalidDataException("Cần một điểm chạm khác đang bật cùng phím.");
            AssignPoint(index, node, key);
            return;
        }
        if (mode != "only") throw new ArgumentException(nameof(mode));
        for (int i = 0; i < Nodes.Count; i++)
            if (i != index && Nodes[i].Key == key && Nodes[i].Layer == node.Layer && !Nodes[i].Disabled)
                Nodes[i] = Nodes[i] with { Disabled = true, Together = false };
        Nodes[index] = node with { Disabled = false, Together = false };
    }
}
