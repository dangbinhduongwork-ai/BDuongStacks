using System.Buffers.Binary;

namespace BDuong;

// x64 RAWINPUT only. Ignore absolute pointers, background input and button-only packets.
// Buttons stay on the ordinary focused surface to avoid duplicate edges.
public static class RelativePackets
{
    public static bool TryRead(ReadOnlySpan<byte> packet, out int x, out int y)
    {
        x = y = 0;
        if (packet.Length < 48 || BinaryPrimitives.ReadUInt32LittleEndian(packet) != 0 ||
            BinaryPrimitives.ReadUInt32LittleEndian(packet[4..]) != 48 ||
            BinaryPrimitives.ReadUInt64LittleEndian(packet[16..]) != 0 || (packet[24] & 1) != 0)
            return false;
        x = BinaryPrimitives.ReadInt32LittleEndian(packet[36..]);
        y = BinaryPrimitives.ReadInt32LittleEndian(packet[40..]);
        return x != 0 || y != 0;
    }
}
