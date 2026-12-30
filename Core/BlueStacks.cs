using System.Text.Json;

namespace BDuong;

public static partial class LayoutImport
{
    internal static Imported ParseBlue(JsonElement root, JsonElement schemes, int? index = null)
    {
        var scheme = index.HasValue ? schemes[index.Value] : schemes.EnumerateArray().FirstOrDefault(s => s.Child("Selected").ValueKind == JsonValueKind.True);
        if (scheme.ValueKind == JsonValueKind.Undefined) scheme = schemes[0];
        var controls = scheme.Child("GameControls");
        if (controls.ValueKind != JsonValueKind.Array || controls.GetArrayLength() is 0 or > 128)
            throw new InvalidDataException("Cần từ 1 đến 128 mục trong GameControls.");
        var vietnamese = root.Child("Strings").Child("vi-VN");
        static string Clean(string text, int max = 96) => new(text.Where(c => !char.IsControl(c)).Take(max).ToArray());
        string Local(string name) => Clean(vietnamese.Child(name).ToString() is { Length: > 0 } v ? v : name);
        Layout map = new() { Scheme = Clean(scheme.Child("Name").ToString()), Nodes = [], GameFunctions = true };
        static double? Position(JsonElement c, string name) => c.Number(name) / 100 is >= 0 and <= 1 and var d ? d : null;
        bool Enabled(JsonElement c) => string.IsNullOrWhiteSpace(c.Child("StartCondition").ToString()) &&
            string.IsNullOrWhiteSpace(c.Child("EnableCondition").ToString());
        var pad = controls.EnumerateArray().FirstOrDefault(c => c.Child("Type").ToString() is "Dpad" or "DPad" &&
            Enabled(c) && Position(c, "X") != null && Position(c, "Y") != null);
        var directions = new[] { "KeyUp", "KeyLeft", "KeyDown", "KeyRight" }.Select(k => Name(pad.Child(k).ToString())).ToArray();
        if (directions.All(k => k.Length > 0) && directions.Distinct().Count() == 4) map.Pad = directions;
        int ignored = 0;
        foreach (var c in controls.EnumerateArray())
        {
            int id = map.Items.Count + 1;
            string type = Clean(c.Child("Type").ToString()), raw = Clean(c.Child("Key").ToString());
            string key = raw switch { "F2" or "F3" or "F5" or "F6" or "F7" => raw, "Alt" => "LeftAlt", _ => Name(raw) };
            var x = Position(c, "X"); var y = Position(c, "Y");
            string note = "";
            string[] commands = [];
            int count = (int)Math.Clamp(c.Number("Count", 3), 0, 1000000), delay = (int)Math.Clamp(c.Number("Delay", 200), 0, 1000000);
            bool hold = c.Child("RepeatUntilKeyUp").ValueKind == JsonValueKind.True;
            int before = map.Nodes.Count;
            void Add(Binding b)
            {
                if (map.Nodes.Count >= 64) throw new InvalidDataException("Bộ phím vượt 64 điểm chỉnh sửa.");
                bool disable = map.Blocked(b.Key) || map.Has(b.Key) || (pad.ValueKind != JsonValueKind.Undefined && map.Pad.Contains(b.Key));
                map.Nodes.Add(b with { SourceId = id, Disabled = disable });
            }
            if (!Enabled(c)) note = "Có điều kiện kích hoạt chưa hỗ trợ.";
            else if (type == "Script")
            {
                note = "Đã tắt. Không thực thi mã từ CFG.";
                var lines = c.Child("Commands");
                if (lines.ValueKind == JsonValueKind.Array && lines.GetArrayLength() <= 64 &&
                    lines.EnumerateArray().All(l => l.ValueKind == JsonValueKind.String && l.ToString().Length <= 160))
                    commands = lines.EnumerateArray().Select(l => l.ToString()).ToArray();
            }
            else if (x == null || y == null) note = "Tọa độ ngoài khung hình.";
            else switch (type)
                {
                    case "Tap" or "TapRepeat" or "RepeatedTap":
                        if (key == "") { note = "Chưa hỗ trợ phím này."; break; }
                        if (type == "Tap") Add(new(key, x.Value, y.Value));
                        else
                        {
                            Add(new(key, x.Value, y.Value, "Repeat", Count: Math.Clamp(count, 2, 20), Duration: Math.Clamp(delay, 40, 1500)) { UntilUp = hold });
                            if (!hold && count is < 2 or > 20 || delay is < 40 or > 1500)
                                note = hold ? $"Giữ để lặp. Nhịp yêu cầu {delay} ms, áp dụng {Math.Clamp(delay, 40, 1500)} ms." : $"Gốc {count} × {delay} ms → {Math.Clamp(count, 2, 20)} × {Math.Clamp(delay, 40, 1500)} ms.";
                        }
                        break;
                    case "Dpad" or "DPad":
                        if (map.Has("WASD")) { note = "Chỉ hỗ trợ một cần di chuyển."; break; }
                        Add(new("WASD", x.Value, y.Value));
                        map.ImportedStick = ReadStick(c);
                        // Optional local round-trip hint. Only a literal JSON
                        // false overrides the default on third-party schemes.
                        map.KeepPadCenter = c.Child("BDuongStacksKeepPadCenter").ValueKind != JsonValueKind.False;
                        map.Radius = Math.Clamp(c.Number("XRadius", 10) / 100, .03, .30);
                        map.Deadzone = Math.Clamp(c.Number("DeadzoneRadius", map.Radius * 10) / (100 * map.Radius), 0, .50);
                        if (!directions.SequenceEqual(map.Pad)) note = "Dùng hướng WASD mặc định.";
                        break;
                    case "Pan":
                        if (map.Has("Look")) { note = "Chỉ hỗ trợ một vùng lia."; break; }
                        Add(new("Look", x.Value, y.Value));
                        map.ImportedPan = ReadPan(c);
                        map.SensitivityX = Math.Clamp(c.Number("Sensitivity", 1), .1, 5);
                        map.SensitivityY = Math.Clamp(map.SensitivityX * c.Number("SensitivityRatioY", 1), .1, 5);
                        string color = c.Child("CrosshairColor").ToString();
                        map.Aim = new Aim(Cross: c.Child("IsCrosshairEnabled").ValueKind == JsonValueKind.True,
                            X: Position(c, "CrosshairX") ?? .5, Y: Position(c, "CrosshairY") ?? .5,
                            Size: Math.Clamp(c.Number("CrosshairSize", 1), .25, 4),
                            Opacity: Math.Clamp(c.Number("CrosshairOpacity", 75) / 100, 0, 1),
                            Color: Aim.IsColor(color) ? color : "#FFFFFF");
                        if (Aim.Edge(x.Value, y.Value)) { map.Aim = map.Aim.Balanced(); note = "Điểm gốc sát biên. Đề xuất vùng lia cân bằng."; }
                        if (c.Child("MouseAcceleration").ValueKind == JsonValueKind.True) note += " CFG bật tăng tốc.";
                        if (c.Child("IsShootOnClickEnabled").ValueKind == JsonValueKind.True)
                        {
                            if (Position(c, "LButtonX") is double lx && Position(c, "LButtonY") is double ly) Add(new("Mouse1", lx, ly));
                            else note = "Thiếu tọa độ chuột trái.";
                        }
                        break;
                    default: note = "Loại điều khiển chưa hỗ trợ."; break;
                }
            if (map.Nodes.Count == before) ignored++;
            string field = type switch { "Pan" => "KeyStartStop", "Dpad" or "DPad" => "DpadTitle", _ => "Key" };
            map.Items.Add(new(id, type, raw, x, y, Local(c.Child("Guidance").Child(field).ToString()),
                Local(c.Child("GuidanceCategory").ToString()), Clean(c.Child(field + "_alt1").ToString()), note, commands, count, delay, hold));
        }
        return new(Layout.Read(map.Export()), ignored, "BlueStacks");
    }
}
