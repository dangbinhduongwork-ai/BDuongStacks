using BDuong;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

// The arrow the phone draws in cursor mode: message bytes, where it lands and how the phone answers.
static class PointerChecks
{
    internal static void Run(Action<bool, string> check)
    {
        // These exact bytes made the arrow appear on a real Android 15 phone.
        const string descriptor = "050D0901A1010921A100093209421500250175019502810295068103" +
            "050109300931150026FF7F751095028102C0C0";
        check(Convert.ToHexString(PhoneCursor.Create()) == "0C0007000000000C" +
            Convert.ToHexString(Encoding.ASCII.GetBytes("BDuongStacks")) + "002F" + descriptor, "create the virtual pointer");
        check(Convert.ToHexString(PhoneCursor.Destroy()) == "0E0007", "remove the virtual pointer");
        check(Convert.ToHexString(PhoneCursor.Report(0x1234, 0x5678, 0)) == "0D00070005" + "01" + "3412" + "7856", "one absolute point");

        // Redmi 12: a 1080 x 2340 picture in the middle of a 1080 x 2460 panel.
        (int, int)? panel = (1080, 2460);
        check(PhoneCursor.Point(.5, .5, 1080, 2340, panel) == (7193, 16384), "portrait centre");
        check(PhoneCursor.Point(.5, .5, 2340, 1080, panel) == (16384, 7193), "landscape centre turns the panel");
        check(PhoneCursor.Point(.25, .5, 720, 1600, (1080, 2400)) == (3686, 16384), "a reduced resolution is scaled up");
        foreach (var (w, h, pw, ph) in new[] { (1080, 2340, 1080, 2460), (2340, 1080, 1080, 2460), (1080, 2400, 1080, 2400),
            (2400, 1080, 1080, 2400), (1600, 720, 1080, 2400), (1600, 2560, 1600, 2560) })
        {
            double side = Math.Max(pw, ph), fit = side / Math.Max(w, h);
            // The Redmi case is the one where the picture keeps its size and gains bars instead.
            if ((pw, ph) == (1080, 2460)) fit = 1;
            bool turned = w > h;
            double left = ((turned ? ph : pw) - w * fit) / 2, top = ((turned ? pw : ph) - h * fit) / 2;
            double worst = 0, edge = double.MaxValue;
            for (int i = 0; i <= 40; i++)
                for (int j = 0; j <= 40; j++)
                {
                    var (x, y) = PhoneCursor.Point(i / 40d, j / 40d, w, h, (pw, ph));
                    var report = PhoneCursor.Report(x, y, i * 41 + j);
                    // What Android 15 computes from the report, back in pixels of the picture.
                    double atX = (BinaryPrimitives.ReadUInt16LittleEndian(report.AsSpan(6)) * side / 32768 - left) / fit;
                    double atY = (BinaryPrimitives.ReadUInt16LittleEndian(report.AsSpan(8)) * side / 32768 - top) / fit;
                    worst = Math.Max(worst, Math.Max(Math.Abs(atX - Math.Clamp(i / 40d * w, 2, w - 3)), Math.Abs(atY - Math.Clamp(j / 40d * h, 2, h - 3))));
                    edge = Math.Min(edge, Math.Min(Math.Min(atX, atY), Math.Min(w - 1 - atX, h - 1 - atY)));
                }
            check(worst < .5, $"the arrow stays within half a pixel of the mouse at {w}x{h} on {pw}x{ph}");
            check(edge > 1, $"the arrow never touches an edge at {w}x{h}");
        }
        check(PhoneCursor.Point(-3, 9, 1080, 2340) == PhoneCursor.Point(0, 1, 1080, 2340), "a point outside the picture is held inside");

        var keys = Enumerable.Range(1, 4).Select(i => PhoneCursor.Key(PhoneCursor.Report(900, 700, i))).ToArray();
        check(keys.Distinct().Count() == 4 && !keys.Contains(0u), "a repeated point still gets its own answer");

        foreach (bool wide in new[] { true, false })
        {
            static byte[] Event(bool wide, int kind, int code, int value)
            {
                var record = new byte[wide ? 24 : 16];
                // A time full of line breaks, to prove that only the tail is read.
                record.AsSpan(..^8).Fill(10);
                BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(record.Length - 8), (ushort)kind);
                BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(record.Length - 6), (ushort)code);
                BinaryPrimitives.WriteInt32LittleEndian(record.AsSpan(record.Length - 4), value);
                return record;
            }
            var first = PhoneCursor.Report(5000, 6000, 1);
            var second = PhoneCursor.Report(5000, 6000, 2);
            // In Range appears once. The second report changes X only.
            byte[] stream = [.. Event(wide, 1, 320, 1), .. Event(wide, 3, 0, 5001), .. Event(wide, 3, 1, 6000), .. Event(wide, 0, 0, 0),
                .. Event(wide, 3, 0, 5002), .. Event(wide, 0, 0, 0)];
            var whole = new CursorEcho(wide);
            check(whole.Read(stream) && whole.Last == PhoneCursor.Key(second), "one block ends with the newest point");
            var split = new CursorEcho(wide);
            List<uint> seen = [];
            foreach (byte b in stream) if (split.Read([b])) seen.Add(split.Last);
            check(seen.SequenceEqual([PhoneCursor.Key(first), PhoneCursor.Key(second)]), "answers survive any split of the stream");
        }

        var phone = Phone.Parse("35", "Physical size: 1080x2460\nOverride size: 1080x2340", "", "", "");
        check((phone.Width, phone.Height, phone.Panel) == (1080, 2340, (1080, 2460)), "the panel is kept when Android draws a smaller picture");
        check(Phone.Parse("35", "Physical size: 1080x2400", "", "", "").Panel == null && Phone.Parse("35", "", "", "", "") is { Panel: null, Width: 0 },
            "a normal or unknown panel adds nothing");

        check(JsonSerializer.Deserialize<Options>("{}")!.PhoneCursor, "older profiles use the phone's arrow");
        check(!JsonSerializer.Deserialize<Options>(JsonSerializer.Serialize(new Options { PhoneCursor = false }))!.PhoneCursor, "turning it off is remembered");
    }
}
