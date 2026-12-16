using System.Buffers.Binary;
using System.Text;

namespace BDuong;

// Keep finishing touches through focus loss, but never release a suppressed DOWN.
public sealed class ContactGate
{
    readonly Dictionary<long, (int X, int Y)> sent = [];
    public bool Accept(Contact c, bool focused, int width = 65535, int height = 65535)
    {
        if (c.Action == 1) return sent.Remove(c.Id);
        if (!focused) return false;
        var pixel = (Contact.Pixel(c.X, width), Contact.Pixel(c.Y, height));
        if (c.Action == 0) return sent.TryAdd(c.Id, pixel);
        if (c.Action != 2 || !sent.TryGetValue(c.Id, out var prior) || prior == pixel) return false;
        sent[c.Id] = pixel;
        return true;
    }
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
