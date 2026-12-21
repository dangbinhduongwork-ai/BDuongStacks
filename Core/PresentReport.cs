using System.Globalization;
using Microsoft.VisualBasic.FileIO;

namespace BDuong;

// Only a user-selected trace, one scrcpy process and one swap chain. Ignore other applications.
public record PresentReport(Latency FrameMs, double Longest, double? Low, int LongGaps, double Seconds)
{
    public LateIntervals? Slow { get; init; }
    public static PresentReport? Read(TextReader source)
    {
        using var csv = new TextFieldParser(source) { HasFieldsEnclosedInQuotes = true, TrimWhiteSpace = true };
        csv.SetDelimiters(",");
        var header = csv.ReadFields();
        if (header == null) return null;
        int Field(string name) => Array.FindIndex(header, h => h.TrimStart('\uFEFF').Equals(name, StringComparison.OrdinalIgnoreCase));
        int app = Field("Application"), pid = Field("ProcessID"), swap = Field("SwapChainAddress");
        int ms = Field("DisplayedTime"), dropped = Field("Dropped");
        if (ms < 0) ms = Field("MsBetweenDisplayChange");
        if (app < 0 || pid < 0 || swap < 0 || ms < 0) return null;
        var durations = new List<double>();
        (int Process, string Chain)? stream = null;
        while (!csv.EndOfData)
        {
            var row = csv.ReadFields();
            if (row == null || row.Length != header.Length) return null;
            if (!row[app].Equals("scrcpy.exe", StringComparison.OrdinalIgnoreCase) &&
                !row[app].Equals("BDSharp.exe", StringComparison.OrdinalIgnoreCase)) continue;
            if (dropped >= 0 && row[dropped] is "1" or "True" or "true") continue;
            if (row[ms] is "NA" or "N/A" or "" or "0") continue;
            if (!int.TryParse(row[pid], out int id) || id <= 0 || string.IsNullOrWhiteSpace(row[swap]) ||
                !double.TryParse(row[ms], NumberStyles.Float, CultureInfo.InvariantCulture, out double duration) ||
                !double.IsFinite(duration) || duration < 0) return null;
            if (duration == 0) continue;
            stream ??= (id, row[swap]);
            if (stream != (id, row[swap]) || durations.Count >= 1_000_000) return null;
            durations.Add(duration);
        }
        if (durations.Count < 30 || durations.Sum() < 1000) return null;
        var sorted = durations.ToArray();
        Array.Sort(sorted);
        var stats = Latency.FromSorted(sorted)!;
        double? low = sorted.Length >= 100 ? 1000 / sorted.TakeLast((sorted.Length + 99) / 100).Average() : null;
        return new(stats, sorted[^1], low, durations.Count(d => d > stats.Median * 2), durations.Sum() / 1000)
        { Slow = LateIntervals.Measure(durations, stats.Median) };
    }

    public string Summary() => $"PresentMon · scrcpy · {Seconds:0.0} giây hiển thị · {FrameMs} · dài nhất {Longest:0.00} ms" +
        $" · {LongGaps} khoảng trên 2× trung vị" + (Low is double low ? $" · 1% Low hiển thị {low:0.#} FPS" : "") + Slow?.Summary();
}
