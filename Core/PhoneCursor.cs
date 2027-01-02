using System.Buffers.Binary;
using System.Text;

namespace BDuong;

// A virtual pointer on the phone. scrcpy makes it through /dev/uhid, without root and without
// an app, and Android draws its own arrow. It points and never clicks. Presses stay injected
// fingers, because a game may ignore a mouse.
public static class PhoneCursor
{
    // Android 15 puts the arrow at the reported point. Older versions may only add the movement.
    public const int MinimumApi = 35;
    public const string Name = "BDuongStacks";
    const byte Id = 7;
    const int Range = 32768;
    // A digitizer puck with an In Range bit, a tip bit that stays clear and two 15-bit axes.
    // A stylus would show the same arrow, but Android drops every finger while a stylus hovers.
    static readonly byte[] Descriptor = Convert.FromHexString("050D0901A1010921A100" +
        "093209421500250175019502810295068103" + "050109300931150026FF7F751095028102" + "C0C0");

    public static byte[] Create()
    {
        byte[] name = Encoding.ASCII.GetBytes(Name);
        // Vendor and product stay zero.
        return [12, 0, Id, 0, 0, 0, 0, (byte)name.Length, .. name, 0, (byte)Descriptor.Length, .. Descriptor];
    }
    public static byte[] Destroy() => [14, 0, Id];

    // The two low bits of X count the reports. The phone then repeats every one of them, and an
    // old answer cannot pass for a new one. They move the arrow by less than a third of a pixel.
    public static byte[] Report(int x, int y, int turn)
    {
        x = x & ~3 | turn & 3;
        return [13, 0, Id, 0, 5, 1, (byte)x, (byte)(x >> 8), (byte)y, (byte)(y >> 8)];
    }
    // The point inside one report, to compare with CursorEcho.Last.
    public static uint Key(ReadOnlySpan<byte> report) => BinaryPrimitives.ReadUInt32LittleEndian(report[6..]);

    // Android scales both axes by the longer side of the panel and centres a smaller logical
    // screen in it. Stay two pixels inside: a mouse on the very edge opens hidden system bars.
    public static (int X, int Y) Point(double x, double y, int width, int height, (int Width, int Height)? panel = null)
    {
        var (w, h) = panel is not { } p ? (width, height) :
            (p.Width > p.Height) == (width > height) ? p : (p.Height, p.Width);
        double fit = Math.Min((double)w / width, (double)h / height), unit = Range / (double)Math.Max(w, h);
        int Raw(double at, int size, int side) => Math.Clamp(
            (int)Math.Round(((side - size * fit) / 2 + Math.Clamp(at * size, 2, size - 3) * fit) * unit), 0, Range - 1);
        return (Raw(x, width, w), Raw(y, height, h));
    }
}

// The phone repeats each report it has taken in as Linux input_event records.
public sealed class CursorEcho(bool is64Bit)
{
    readonly byte[] record = new byte[is64Bit ? 24 : 16];
    int filled;
    ushort x, y;
    public uint Last { get; private set; }

    // True when this block completed at least one report.
    public bool Read(ReadOnlySpan<byte> data)
    {
        bool complete = false;
        while (data.Length > 0)
        {
            int count = Math.Min(record.Length - filled, data.Length);
            data[..count].CopyTo(record.AsSpan(filled));
            data = data[count..];
            filled += count;
            if (filled < record.Length) break;
            filled = 0;
            // The time comes first and is the only part whose size differs.
            var tail = record.AsSpan(record.Length - 8);
            int value = BinaryPrimitives.ReadInt32LittleEndian(tail[4..]);
            switch ((BinaryPrimitives.ReadUInt16LittleEndian(tail), BinaryPrimitives.ReadUInt16LittleEndian(tail[2..])))
            {
                case (3, 0): x = (ushort)value; break;
                case (3, 1): y = (ushort)value; break;
                case (0, 0): Last = x | (uint)y << 16; complete = true; break;
            }
        }
        return complete;
    }
}
