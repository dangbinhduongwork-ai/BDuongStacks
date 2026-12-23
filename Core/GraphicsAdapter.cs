namespace BDuong;

public sealed record GraphicsAdapter(string Model, string Hardware, string Luid)
{
    public string Key => Hardware + "/" + Luid;
    public override string ToString() => Model;

    // Reuse an Auto trial only on the measured board. Old Auto profiles
    // don't identify a GPU and must be measured again.
    public static GraphicsAdapter? ForTrial(IReadOnlyList<GraphicsAdapter> devices, string? requested, string? measured)
    {
        var board=Resolve(devices,measured ?? requested);
        return board!=null && (requested==null || Resolve(devices,requested)==board) ? board : null;
    }

    // DXGI LUIDs can change on reboot. Don't guess when two identical boards are installed.
    public static GraphicsAdapter? Resolve(IReadOnlyList<GraphicsAdapter> devices, string? key)
    {
        if (key is not { Length: 49 } || key[32] != '/') return null;
        var exact = devices.FirstOrDefault(x => x.Key == key);
        if (exact != null) return exact;
        var same = devices.Where(x => x.Hardware == key[..32]).Take(2).ToArray();
        return same.Length == 1 ? same[0] : null;
    }
}
