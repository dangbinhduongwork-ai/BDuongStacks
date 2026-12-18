using System.Text.Json;
namespace BDuong;

public record SchemeChoice(int Index, string Name, bool Selected, int Items);

public sealed class SchemeFile
{
    const string Signature = "BDuongStacks/Layouts/1";
    readonly JsonElement root;
    readonly string text;
    readonly bool blue, bundle;
    public bool IsBlueStacks => blue;
    public IReadOnlyList<SchemeChoice> Choices { get; }
    public const int MaxBytes = 8_000_000;
    public SchemeFile(string text, string fileName)
    {
        if (System.Text.Encoding.UTF8.GetByteCount(text) > MaxBytes) throw new InvalidDataException("Tệp vượt 8 MB.");
        this.text = text;
        using var doc = JsonDocument.Parse(text, new() { MaxDepth = 32, AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        root = doc.RootElement.Clone();
        if (root.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Định dạng bộ phím không hợp lệ.");
        bundle = root.TryGetProperty("Format", out var format) && format.ToString() == Signature;
        blue = !bundle && !root.TryGetProperty("Nodes", out _) && root.TryGetProperty("ControlSchemes", out _);
        if (!blue && !bundle) { Choices = [new(0, fileName, true, 0)]; return; }
        if (!root.TryGetProperty(blue ? "ControlSchemes" : "Layouts", out var array) ||
            array.ValueKind != JsonValueKind.Array || array.GetArrayLength() is 0 or > 128)
            throw new InvalidDataException("Chọn tệp chứa từ 1 đến 128 bộ.");
        List<SchemeChoice> list = [];
        foreach (var item in array.EnumerateArray())
        {
            int i = list.Count;
            if (item.ValueKind != JsonValueKind.Object) throw new InvalidDataException("Mục bộ phím không hợp lệ.");
            string name = item.TryGetProperty("Name", out var label) ? new string(label.ToString().Where(c => !char.IsControl(c)).Take(96).ToArray()).Trim() : "";
            int count = item.TryGetProperty("GameControls", out var nodes) && nodes.ValueKind == JsonValueKind.Array ? nodes.GetArrayLength() : 0;
            list.Add(new(i, name.Length == 0 ? fileName + " " + (i + 1) : name,
                item.TryGetProperty("Selected", out var active) && active.ValueKind == JsonValueKind.True, count));
        }
        if (!list.Any(c => c.Selected)) list[0] = list[0] with { Selected = true };
        Choices = list;
    }
    public Imported Read(int index)
    {
        if ((uint)index >= (uint)Choices.Count) throw new ArgumentOutOfRangeException(nameof(index));
        if (blue) return LayoutImport.ParseBlue(root, root.GetProperty("ControlSchemes"), index);
        if (bundle) return new(Layout.Read(root.GetProperty("Layouts")[index].GetProperty("Layout").GetRawText()), 0, "BDuongStacks");
        return LayoutImport.Parse(text);
    }
    public static string Backup(Preferences data)
    {
        if (data.Maps.Count is < 1 or > 128) throw new InvalidDataException("Chỉ sao lưu tối đa 128 bộ trong một tệp.");
        var output = JsonSerializer.Serialize(new
        {
            Format = Signature,
            Layouts = data.Maps.Select(kv =>
            new { Name = kv.Key, Selected = kv.Key == data.Selected, Layout = Layout.Validate(kv.Value) })
        });
        if (System.Text.Encoding.UTF8.GetByteCount(output) > MaxBytes) throw new InvalidDataException("Bản sao vượt 8 MB.");
        return output;
    }
    public static string AddCopies(Preferences data, IReadOnlyList<(string Name, Layout Map, bool Selected)> chosen)
    {
        if (chosen.Count == 0) throw new InvalidDataException("Chưa chọn bộ phím.");
        var validated = chosen.Select(c => (c.Name, Map: Layout.Read(c.Map.Export()), c.Selected)).ToArray();
        string? active = null;
        foreach (var c in validated)
        {
            string key = c.Name;
            for (int i = 2; data.Maps.ContainsKey(key); i++) key = c.Name + " " + i;
            data.Maps.Add(key, c.Map);
            if (c.Selected || active == null) active = key;
        }
        return data.Selected = active!;
    }
}
