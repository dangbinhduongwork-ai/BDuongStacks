using System.Globalization;

namespace BDuong;

public static class SequenceImport
{
    // Read data only. Reject the whole proposal if any token is unrecognized.
    public static GestureTarget[] Propose(CfgItem item, bool seconds)
    {
        if (item.Type != "Script" || item.Commands.Length is < 1 or > 64) return [];
        static bool Number(string s, out double d) => double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out d) && double.IsFinite(d);
        List<GestureTarget> steps = [];
        double delay = 0;
        bool trailing = false;
        foreach (string command in item.Commands)
        {
            string[] words = command.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
            if (words is [var action, var first, var second] && action.Equals("tap", StringComparison.OrdinalIgnoreCase)
                && Number(first, out var x) && Number(second, out var y) && x <= 100 && y <= 100 && steps.Count < 20)
            {
                steps.Add(new(x / 100, y / 100, (int)Math.Ceiling(delay)));
                delay = 0; trailing = false;
            }
            else if (words is [var wait, var time] && wait.Equals("wait", StringComparison.OrdinalIgnoreCase) && Number(time, out var duration))
            {
                delay += duration * (seconds ? 1000 : 1);
                if (delay > 5000) return [];
                trailing = true;
            }
            else return [];
        }
        return trailing ? [] : steps.ToArray();
    }

    public static void ConvertToSequence(this Layout map, int id, string key, bool seconds)
    {
        if (id < 1 || id > map.Items.Count || map.Nodes.Any(n => n.SourceId == id) || map.Nodes.Count >= 64 || map.Uses(key) || map.Blocked(key) ||
            key is "Look" or "WASD" || key.Length is < 1 or > 18 || !key.All(char.IsAsciiLetterOrDigit))
            throw new InvalidDataException("Chọn một phím trống cho chuỗi.");
        var points = Propose(map.Items[id - 1], seconds);
        if (points.Length == 0) throw new InvalidDataException("Chưa thể chuyển chuỗi này.");
        map.Nodes.Add(new(key, points[0].X, points[0].Y, "Sequence", StartDelay: points[0].Delay, Targets: points[1..]) { SourceId = id });
    }
}
