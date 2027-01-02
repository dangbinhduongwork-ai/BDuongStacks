using System.Text.RegularExpressions;

namespace BDuong;

public static class ForegroundApp
{
    const string Package = @"[A-Za-z][A-Za-z0-9_]*(?:\.[A-Za-z][A-Za-z0-9_]*)+";
    // Free Fire gives the camera to the finger on its right fire button for as long as it stays down.
    public static bool OneThumb(string? package) => package is "com.dts.freefireth" or "com.dts.freefiremax";

    public static bool Valid(string value) => value.Length <= 255 && Regex.IsMatch(value, @"\A" + Package + @"\z", RegexOptions.NonBacktracking);

    public static string? Parse(string dump)
    {
        foreach (string raw in dump.Split('\n'))
        {
            string line = raw.TrimStart();
            if (line.Length > 2048 || !line.StartsWith("mCurrentFocus=Window{", StringComparison.Ordinal)) continue;
            var m = Regex.Match(line, @"\su[0-9]+\s+(" + Package + @")/", RegexOptions.NonBacktracking);
            if (m.Success && m.Groups[1].Length <= 255) return m.Groups[1].Value;
        }
        return null;
    }
}
