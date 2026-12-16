namespace BDuong;

public record CfgItem(int Id, string Type, string Key, double? X, double? Y, string Label, string Category,
    string Alternate, string Note, string[] Commands, int Count, int Delay, bool UntilUp);

public partial record Layout
{
    public string Scheme { get; set; } = "";
    public List<CfgItem> Items { get; set; } = [];
    public bool GameFunctions { get; set; }
    public bool Blocked(string key) => Reserved.Contains(key) && !(GameFunctions && key is "F2" or "F3");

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

    // Resolve a conflict in the draft only. A multi-touch group always requires an explicit choice.
    public void Resolve(int index, string mode, string key = "")
    {
        var node = Nodes[index];
        if (node.Tool is "Look" or "WASD") throw new InvalidDataException("Chỉnh nút đặc biệt trong trình sửa.");
        if (mode == "off") { Nodes[index] = node with { Disabled = true, Together = false }; return; }
        if (mode != "assign") key = node.Key;
        if (string.IsNullOrWhiteSpace(key) || key.Length > 18 || !key.All(char.IsAsciiLetterOrDigit) ||
            key is "WASD" or "Look" || Blocked(key) || Modifier(key) || SwitchKey == key || Has("WASD") && Pad.Contains(key))
            throw new InvalidDataException("Phím dành cho hệ thống hoặc điều hướng. Hãy gán phím khác.");
        var peers = Enumerable.Range(0, Nodes.Count).Where(i => i != index && Nodes[i].Key == key && Nodes[i].Layer == node.Layer && !Nodes[i].Disabled).ToArray();
        if (mode == "assign" && peers.Length > 0) throw new InvalidDataException("Phím đã dùng. Hãy chọn phím khác.");
        if (mode == "group" && (node.Tool != "Tap" || node.Pulse || peers.Length is 0 or >= 10 || peers.Any(i => Nodes[i].Tool != "Tap" || Nodes[i].Pulse)))
            throw new InvalidDataException("Cần một điểm chạm khác đang bật cùng phím. Tối đa 10 điểm.");
        if (mode is not ("group" or "assign" or "only")) throw new ArgumentException(nameof(mode));
        foreach (int i in peers) Nodes[i] = Nodes[i] with { Disabled = mode == "only", Together = mode == "group" };
        Nodes[index] = node with { Key = key, Disabled = false, Together = mode == "group" };
    }
}
