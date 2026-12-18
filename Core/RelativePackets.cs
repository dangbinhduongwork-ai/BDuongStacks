using System.Buffers.Binary;

namespace BDuong;

// x64 RAWINPUT only. Ignore absolute pointers, background input and button-only packets.
// Buttons stay on the ordinary focused surface to avoid duplicate edges.
public sealed class MotionSource
{
    ulong? owner;
    // GetMessageTime and TickCount both wrap every 2^32 ms. Compare age at
    // dispatch, so a long-running lock does not start rejecting fresh packets.
    public static bool Current(int message, int now, long lockAge) =>
        unchecked((uint)(now - message)) <= lockAge;
    public void Reset() => owner = null;
    public bool Read(ReadOnlySpan<byte> packet, bool single, out int x, out int y)
    {
        if (!RelativePackets.TryRead(packet, out x, out y)) return false;
        if (!single) return true;
        // Only a valid relative movement can claim a lock. Never persist device handles.
        ulong device = BinaryPrimitives.ReadUInt64LittleEndian(packet[8..]);
        owner ??= device;
        if (device == owner) return true;
        x = y = 0;
        return false;
    }
}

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
