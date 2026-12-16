using System.Text.Json;
using System.Globalization;
namespace BDuong;

public record Imported(Layout Map, int Ignored, string Source);

public static class LayoutImport
{
    static JsonElement Child(this JsonElement el, string name) =>
        el.ValueKind == JsonValueKind.Object && el.TryGetProperty(name, out var item) ? item : default;
    static double Number(this JsonElement el, string name, double fallback = double.NaN) =>
        double.TryParse(el.Child(name).ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var d) && double.IsFinite(d) ? d : fallback;

    static string Name(string key)
    {
        if (key.StartsWith("Key_")) key = key[4..];
        if (key.Length == 1 && char.IsAsciiDigit(key[0])) return "D" + key;
        if (key.Length == 1 && char.IsAsciiLetter(key[0])) return key.ToUpperInvariant();
        return key switch
        {
            "LeftButton" or "MouseLButton" => "Mouse1",
            "RightButton" or "MouseRButton" => "Mouse2",
            "MiddleButton" or "MouseMButton" => "Mouse3",
            "QuoteLeft" => "Oem3",
            "Shift" => "LeftShift",
            "Ctrl" or "Control" => "LeftCtrl",
            "Enter" => "Return",
            "Space" or "Return" or "LeftShift" or "LeftCtrl" or "RightShift" or "RightCtrl"
            or "Up" or "Down" or "Right" or "Left" or "Back" or "F4" or "F8" or "F9" or "F10" or "F12" => key,
            _ => ""
        };
    }

    public static Imported Parse(string text)
    {
        using var doc = JsonDocument.Parse(text, new() { MaxDepth = 32, AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip });
        var root = doc.RootElement;
        if (root.Child("Nodes").ValueKind == JsonValueKind.Array) return new(Layout.Read(text), 0, "BDuongStacks");
        Layout result = new() { Nodes = [] };
        int ignored = 0;
        void Add(string key, double x, double y, string kind = "Tap", int count = 3, int delay = 200, int startDelay = 0, GestureTarget[]? targets = null)
        {
            if (key.Length == 0 || result.Has(key) || !double.IsFinite(x) || !double.IsFinite(y) ||
                x is < 0 or > 1 || y is < 0 or > 1 || result.Nodes.Count >= 64 ||
                (result.Has("WASD") && result.Pad.Contains(key)) ||
                (key == "WASD" && result.Pad.Any(result.Has)))
            { ignored++; return; }
            result.Nodes.Add(new(key, x, y, kind, Count: count, Duration: delay, StartDelay: startDelay, Targets: targets));
        }
        var schemes = root.Child("ControlSchemes");
        var qt = root.Child("keyMapNodes");
        string source;
        if (schemes.ValueKind == JsonValueKind.Array && schemes.GetArrayLength() > 0)
        {
            source = "BlueStacks";
            var scheme = schemes.EnumerateArray().FirstOrDefault(s => s.Child("Selected").ValueKind == JsonValueKind.True);
            if (scheme.ValueKind == JsonValueKind.Undefined) scheme = schemes[0];
            var controls = scheme.Child("GameControls");
            if (controls.ValueKind != JsonValueKind.Array) throw new InvalidDataException("Thiếu GameControls.");
            var pad = controls.EnumerateArray().FirstOrDefault(c => c.Child("Type").ToString() is "Dpad" or "DPad");
            var directions = new[] { "KeyUp", "KeyLeft", "KeyDown", "KeyRight" }.Select(field => Name(pad.Child(field).ToString())).ToArray();
            if (directions.All(k => k.Length > 0) && directions.Distinct().Count() == 4) result.Pad = directions;
            foreach (var c in controls.EnumerateArray())
            {
                double x = c.Number("X") / 100, y = c.Number("Y") / 100;
                switch (c.Child("Type").ToString())
                {
                    case "Tap": Add(Name(c.Child("Key").ToString()), x, y); break;
                    case "TapRepeat":
                    case "RepeatedTap":
                        Add(Name(c.Child("Key").ToString()), x, y, "Repeat", (int)Math.Clamp(c.Number("Count", 3), 2, 20),
                            (int)Math.Clamp(c.Number("Delay", 200), 40, 1500)); break;
                    case "DPad":
                    case "Dpad":
                        Add("WASD", x, y);
                        result.Radius = Math.Clamp(c.Number("XRadius", 10) / 100, .03, .30); break;
                    case "Pan":
                        Add("Look", x, y);
                        result.SensitivityX = Math.Clamp(c.Number("Sensitivity", 1), .1, 5);
                        result.SensitivityY = Math.Clamp(result.SensitivityX * c.Number("SensitivityRatioY", 1), .1, 5);
                        if (c.Child("IsShootOnClickEnabled").ValueKind == JsonValueKind.True)
                            Add("Mouse1", c.Number("LButtonX") / 100, c.Number("LButtonY") / 100);
                        break;
                    default: ignored++; break;
                }
            }
        }
        else if (qt.ValueKind == JsonValueKind.Array)
        {
            source = "QtScrcpy";
            var look = root.Child("mouseMoveMap").Child("startPos");
            if (look.ValueKind == JsonValueKind.Object) Add("Look", look.Number("x"), look.Number("y"));
            foreach (var c in qt.EnumerateArray())
            {
                string type = c.Child("type").ToString();
                string key = Name(c.Child("key").ToString());
                if (type == "KMT_CLICK_MULTI")
                {
                    var list = c.Child("clickNodes");
                    if (list.ValueKind != JsonValueKind.Array || list.GetArrayLength() is < 1 or > 20) { ignored++; continue; }
                    var points = list.EnumerateArray().Select(n => new GestureTarget(n.Child("pos").Number("x"),
                        n.Child("pos").Number("y"), (int)n.Number("delay", 0))).ToArray();
                    if (points.Any(p => !p.Valid())) { ignored++; continue; }
                    Add(key, points[0].X, points[0].Y, "Sequence", startDelay: points[0].Delay, targets: points[1..]);
                    continue;
                }
                if (type == "KMT_DRAG")
                {
                    var start = c.Child("startPos");
                    var end = c.Child("endPos");
                    var target = new GestureTarget(end.Number("x"), end.Number("y"));
                    int wait = (int)c.Number("startDelay", 0);
                    if (!target.Valid() || wait is < 0 or > 5000) { ignored++; continue; }
                    int duration = (int)Math.Round(80 + (1 - Math.Clamp(c.Number("dragSpeed", 1), 0, 1)) * 920);
                    Add(key, start.Number("x"), start.Number("y"), "Drag", delay: duration, startDelay: wait, targets: [target]);
                    continue;
                }
                bool stick = type == "KMT_STEER_WHEEL";
                if (stick && !result.Has("WASD"))
                {
                    string[] fields = ["up", "left", "down", "right"];
                    var pad = fields.Select(s => Name(c.Child(s + "Key").ToString())).ToArray();
                    if (pad.All(k => k.Length > 0) && pad.Distinct().Count() == 4) result.Pad = pad;
                    double radius = fields.Select(s => c.Number(s + "Offset", 0)).Where(r => r > 0).DefaultIfEmpty(result.Radius).Average();
                    result.Radius = Math.Clamp(radius, .03, .30);
                }
                bool twice = c.Child("type").ToString() == "KMT_CLICK_TWICE";
                if (!stick && !twice && c.Child("type").ToString() != "KMT_CLICK") { ignored++; continue; }
                var pos = c.Child(stick ? "centerPos" : "pos");
                Add(stick ? "WASD" : Name(c.Child("key").ToString()), pos.Number("x"), pos.Number("y"), twice ? "Repeat" : "Tap", twice ? 2 : 3);
            }
            string toggle = Name(root.Child("switchKey").ToString());
            if (toggle.Length > 0 && !result.Uses(toggle)) result.SwitchKey = toggle;
            else if (root.Child("switchKey").ValueKind == JsonValueKind.String) ignored++;
        }
        else throw new InvalidDataException("Chọn JSON BDuongStacks, QtScrcpy hoặc CFG BlueStacks tương thích.");
        if (result.Nodes.Count == 0) throw new InvalidDataException("Không có điểm chạm tương thích.");
        return new(Layout.Read(result.Export()), ignored, source);
    }
}
