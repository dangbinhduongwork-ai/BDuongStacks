using System.Buffers.Binary;
using System.Text;

namespace BDuong;

// Keep finishing touches through focus loss, but never release a suppressed DOWN.
public sealed class ContactGate
{
    readonly HashSet<long> sent = [];
    public bool Accept(Contact c, bool focused) => c.Action switch
    {
        0 => focused && sent.Add(c.Id),
        2 => focused && sent.Contains(c.Id),
        1 => sent.Remove(c.Id),
        _ => false
    };
}

public static class ControlMessages
{
    // Two adjacent scrcpy INJECT_KEYCODE messages, dispatched as one write.
    public static byte[] Press(int keycode)
    {
        byte[] data = new byte[28];
        data[15] = 1;
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(2), keycode);
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(16), keycode);
        return data;
    }

    public static byte[] Text(string text)
    {
        int size = Encoding.UTF8.GetByteCount(text);
        if (size is < 1 or > 300) throw new ArgumentOutOfRangeException(nameof(text));
        byte[] data = new byte[5 + size];
        data[0] = 1;
        BinaryPrimitives.WriteInt32BigEndian(data.AsSpan(1), size);
        Encoding.UTF8.GetBytes(text, data.AsSpan(5));
        return data;
    }
}
