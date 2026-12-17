using BDuong;
using System.Buffers.Binary;

static class PacketChecks
{
    public static void Run(Action<bool, string> check)
    {
        byte[] packet = new byte[48];
        packet[4] = 48;
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(36), -377);
        BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(40), 139);
        check(RelativePackets.TryRead(packet, out int x, out int y) && x == -377 && y == 139, "signed raw deltas");
        foreach (int offset in new[] { 0, 4, 16, 24 })
        {
            packet[offset]++;
            check(!RelativePackets.TryRead(packet, out _, out _), "reject non-mouse, malformed, background and absolute input");
            packet[offset]--;
        }
        check(!RelativePackets.TryRead(packet[..47], out _, out _), "reject truncated input");
        foreach (int poll in new[] { 125, 500, 1000, 2000, 4000, 8000 })
        foreach (int rate in new[] { 60, 90, 120, 144, 240 })
        {
            var frames = new LookFrames(rate, poll);
            var output = new List<Contact>();
            var layout = new Layout { Fps = new() { Feel = MouseFeel.Competitive } };
            var engine = new TouchEngine(layout, output.Add);
            long stamp = 0;
            void Add(int dx, int dy) => frames.AddTimed(dx, dy, layout.Aim, ++stamp, 800, MouseFeel.Competitive);
            Add(14, 0); Add(0, 14); Add(-14, 0); Add(0, -14);
            frames.Flush(engine);
            check(output.Any(p => p.X > output[0].X && p.Y > output[0].Y) &&
                Math.Abs(output[^1].X - output[0].X) < 1e-8 && Math.Abs(output[^1].Y - output[0].Y) < 1e-8, "four-leg micro path");
            output.Clear();
            for (int i = 0; i < poll; i++)
            {
                Add(i % 2 == 0 ? 1 : -1, 0);
                if ((i + 1) * rate / poll != i * rate / poll) frames.Flush(engine);
            }
            frames.Flush(engine);
            Add(8, 0); Add(-8, 0); Add(9, 0); Add(-9, 0);
            frames.Clear();
            int before = output.Count;
            frames.Flush(engine);
            check(output.Count == before && !frames.HasTail && engine.Count == 1 && engine.ClippedSweeps == 0, "bounded synthetic polling and cancellation");
        }
    }
}
