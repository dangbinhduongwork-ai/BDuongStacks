using System.Diagnostics;
using System.Globalization;
using System.Text;

namespace BDuong;

// Local only, written when something fails. Exception messages can carry a
// serial, an address or a personal path, so only types, codes and frames are kept.
public sealed class ErrorLog(string folder, string version, long maxBytes = 256 * 1024)
{
    const int PerSignature = 5, PerRun = 200;
    readonly System.Threading.Lock gate = new();
    readonly Dictionary<string, int> repeated = [];
    int written;
    public string Current => Path.Combine(folder, "errors.log");
    public string Previous => Path.Combine(folder, "errors.previous.log");

    public void Write(string source, Exception error) => Append(source, Describe(error));

    // Fixed labels and a counter only. Never pass user or device text here.
    public void Event(string source, string state, int count) =>
        Append(source, state + " " + count.ToString(CultureInfo.InvariantCulture));

    public static string Describe(Exception error)
    {
        var text = new StringBuilder();
        Add(error, 0);
        return text.ToString().TrimEnd();

        void Add(Exception e, int depth)
        {
            text.Append(depth == 0 ? "" : "caused by ").Append(e.GetType().FullName)
                .Append(CultureInfo.InvariantCulture, $" 0x{e.HResult:X8}\n");
            foreach (var frame in new StackTrace(e, true).GetFrames().Take(40))
            {
                if (frame.GetMethod() is not { } method) continue;
                text.Append("  at ").Append(method.DeclaringType?.FullName).Append('.').Append(method.Name);
                if (Path.GetFileName(frame.GetFileName()) is { Length: > 0 } file)
                    text.Append(CultureInfo.InvariantCulture, $" ({file}:{frame.GetFileLineNumber()})");
                text.Append('\n');
            }
            if (depth >= 4) return;
            if (e is AggregateException many) foreach (var inner in many.InnerExceptions.Take(4)) Add(inner, depth + 1);
            else if (e.InnerException is { } inner) Add(inner, depth + 1);
        }
    }

    // Logging must never replace the failure it reports.
    void Append(string source, string body)
    {
        try
        {
            lock (gate)
            {
                int count = repeated.GetValueOrDefault(source + body);
                if (count >= PerSignature || written >= PerRun) return;
                repeated[source + body] = count + 1;
                written++;
                Directory.CreateDirectory(folder);
                if (new FileInfo(Current) is { Exists: true } file && file.Length >= maxBytes)
                    File.Move(Current, Previous, true);
                File.AppendAllText(Current, string.Create(CultureInfo.InvariantCulture,
                    $"{DateTimeOffset.UtcNow:yyyy-MM-ddTHH:mm:ssZ} · {version} · Windows {Environment.OSVersion.Version} · {source}\n{body}\n\n"));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or NotSupportedException or System.Security.SecurityException) { }
    }
}
