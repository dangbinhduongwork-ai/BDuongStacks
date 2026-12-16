namespace BDuong;

public partial record Layout
{
    public string[] Layers { get; set; } = ["", ""];
    public bool Guidance { get; set; }
    public bool Modifier(string key) => key.Length > 0 && Layers.Contains(key);
    public static readonly string[] LayerKeys = ["RightShift", "F8", "F9", "F10", "F12", "LeftShift", "V", "B", "N", "K", "L", "P", "J", "U", "I", "O"];
    bool ValidLayers() => Layers is { Length: 2 } && Layers.All(k => k == "" || LayerKeys.Contains(k) &&
        !Has(k) && SwitchKey != k && !(Has("WASD") && Pad.Contains(k))) && (Layers[0] == "" || Layers[0] != Layers[1]) &&
        Nodes.All(n => n.Layer == 0 || n.Layer is 1 or 2 && n.Tool is not ("Look" or "WASD") && Layers[n.Layer - 1] != "");

    public void SetLayerKey(int number, string key)
    {
        if (number is < 1 or > 2 || key != Layers[number - 1] && (Uses(key) || !LayerKeys.Contains(key)))
            throw new InvalidDataException("Chọn một phím giữ còn trống.");
        Layers[number - 1] = key;
    }

    public void ToLayer(int index, int layer)
    {
        var n = Nodes[index];
        if (layer is < 0 or > 2 || n.Tool is "Look" or "WASD" || Modifier(n.Key) || Blocked(n.Key) ||
            SwitchKey == n.Key || Has("WASD") && Pad.Contains(n.Key))
            throw new InvalidDataException("Gán lại phím trước khi chuyển lớp.");
        if (Nodes.Any(b => !ReferenceEquals(b, n) && !b.Disabled && b.Layer == layer && b.Key == n.Key))
            throw new InvalidDataException("Lớp đã có phím này.");
        if (layer != 0 && Layers[layer - 1] == "")
            SetLayerKey(layer, LayerKeys.FirstOrDefault(k => k != n.Key && !Uses(k)) ?? throw new InvalidDataException("Hết phím giữ."));
        Nodes[index] = n with { Layer = layer, Disabled = false, Together = false };
        FreeEmptyLayers();
    }

    public void FreeEmptyLayers()
    {
        for (int i = 0; i < Layers.Length; i++)
            if (!Nodes.Any(n => n.Layer == i + 1)) Layers[i] = "";
    }

    public string LayerName(int layer) => layer == 0 ? "Gốc" : $"Lớp {layer} · {Layers[layer - 1]}";
}

public sealed partial class TouchEngine
{
    readonly Dictionary<string, Binding> latched = [];
    public int Layer => layout.Layers[1] != "" && pressed.Contains(layout.Layers[1]) ? 2 : layout.Layers[0] != "" && pressed.Contains(layout.Layers[0]) ? 1 : 0;
    Binding? Match(string key, int layer) => layout.Nodes.Find(b => !b.Disabled && b.Key == key && b.Layer == layer);
    Binding? BindingFor(string key) => latched.GetValueOrDefault(key) ?? Match(key, Layer) ?? Match(key, 0);
    public bool Visible(Binding n) => !n.Disabled && (n.Tool is "Look" or "WASD" || BindingFor(n.Key)?.Layer == n.Layer);
}
