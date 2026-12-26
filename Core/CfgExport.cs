using System.Text.Json;

namespace BDuong;

public record CfgPreview(string Text, int Written, int Skipped, string Message);

public static partial class LayoutImport
{
    static string? ExportKey(string key)
    {
        var name = key switch
        {
            "Mouse1" => "MouseLButton",
            "Mouse2" => "MouseRButton",
            "Mouse3" => "MouseMButton",
            "Mouse4" => "MouseXButton1",
            "Mouse5" => "MouseXButton2",
            "LeftShift" => "Shift",
            "LeftCtrl" => "Ctrl",
            "Capital" => "CapsLock",
            "Return" => "Enter",
            "Oem3" => "QuoteLeft",
            "F2" or "F3" or "F5" or "F6" or "F7" => key,
            _ => key.Length == 2 && key[0] == 'D' && char.IsAsciiDigit(key[1]) ? key[1..] : key
        };
        return Name(name) == key || name is "F2" or "F3" or "F5" or "F6" or "F7" ? name : null;
    }

    public static CfgPreview ExportCfg(Layout layout, string name)
    {
        Layout.Validate(layout);
        List<Dictionary<string, object>> controls = [];
        List<Binding> expected = [];
        foreach (var n in layout.Nodes)
        {
            if (n.Disabled || n.Fire || n.Layer != 0 || n.Together || n.Pulse || n.When != TapMode.Press || n.ContactMs != 0) continue;
            string type = n.Tool switch { "Tap" => "Tap", "WASD" => "Dpad", "Look" => "Pan", "Repeat" => "TapRepeat", _ => "" };
            if (type == "") continue;
            var c = new Dictionary<string, object>
            {
                ["$type"] = type + ", Bluestacks",
                ["Type"] = type,
                ["X"] = n.X * 100,
                ["Y"] = n.Y * 100,
                ["ShowOnOverlay"] = layout.ShowKeys,
                ["Guidance"] = new { },
                ["StartCondition"] = "",
                ["EnableCondition"] = ""
            };
            if (type == "Dpad")
            {
                string?[] keys = layout.Pad.Select(ExportKey).ToArray();
                if (keys.Any(k => k == null)) continue;
                c["KeyUp"] = keys[0]!; c["KeyLeft"] = keys[1]!; c["KeyDown"] = keys[2]!; c["KeyRight"] = keys[3]!;
                var fps=layout.Fps;
                c["KeySpeedModifier1"]=ExportKey(fps.WalkKey)??"";
                c["KeySpeedModifier2"]=ExportKey(fps.SprintKey)??"";
                c["XRadius1"]=fps.WalkKey==""?0:Math.Min(30,layout.Radius*fps.WalkScale*100);
                c["XRadius2"]=fps.SprintKey==""?0:Math.Min(30,layout.Radius*fps.SprintScale*100);
                c["ActivationTime"]=fps.ActivationMs;
                c["Speed"]=fps.SteeringMs>0 ? Math.Round(1000d/fps.SteeringMs) : 0;
                c["ActivationSpeed"]=fps.StartSwipeMs>0 ? Math.Round(1000d/fps.StartSwipeMs) : 0;
                c["XRadius"] = layout.Radius * 100; c["DeadzoneRadius"] = layout.Radius * 100 * layout.Deadzone;
            }
            else if (type == "Pan")
            {
                var a = layout.Aim;
                c["KeyStartStop"] = layout.Shortcuts?.Toggle is {Length:>0} hotkey ? hotkey : "F1";
                c["KeySuspend"] = !a.Suspend ? "" : layout.Shortcuts?.Suspend is {Length:>0} pause ? pause : "Ctrl"; c["Sensitivity"] = layout.SensitivityX;
                c["SensitivityRatioY"] = layout.SensitivityY / layout.SensitivityX;
                c["IsCrosshairEnabled"] = a.Cross; c["CrosshairX"] = a.X * 100; c["CrosshairY"] = a.Y * 100;
                c["CrosshairSize"] = a.Size; c["CrosshairOpacity"] = a.Opacity * 100; c["CrosshairColor"] = a.Color;
                c["MouseAcceleration"] = false; c["IsShootOnClickEnabled"] = false;
            }
            else
            {
                if (ExportKey(n.Key) is not string key) continue;
                c["Key"] = key;
                if (type == "TapRepeat")
                {
                    c["Count"] = n.Count; c["Delay"] = n.Duration; c["RepeatUntilKeyUp"] = n.UntilUp;
                }
            }
            expected.Add(n);
            controls.Add(c);
        }
        if (controls.Count == 0) throw new InvalidDataException("Không có nút CFG tương thích. Hãy xuất JSON để giữ nguyên bộ.");
        var output = JsonSerializer.Serialize(new
        {
            MetaData = new { ParserVersion = 17, UpdateVersion = 1 },
            ControlSchemes = new[] { new { Name = name, BuiltIn = false, Selected = true, GameControls = controls, Images = Array.Empty<object>() } },
            Strings = new { }
        }, new JsonSerializerOptions { WriteIndented = true });
        var check = Parse(output).Map;
        if (check.Nodes.Count != controls.Count || check.Nodes.Where((m, i) => m.Disabled ||
            m.Tool != expected[i].Tool || m.Key != expected[i].Key || Math.Abs(m.X - expected[i].X) > 1e-8 || Math.Abs(m.Y - expected[i].Y) > 1e-8).Any() ||
            check.Has("WASD") && !check.Pad.SequenceEqual(layout.Pad))
            throw new InvalidDataException("Không thể kiểm tra lại ánh xạ CFG. Dùng JSON để tránh sai nút.");
        int skipped = layout.Nodes.Count - controls.Count;
        return new(output, controls.Count, skipped, $"Xuất {controls.Count} nút, bỏ qua {skipped} nút. CFG chỉ giữ Tap, TapRepeat, Dpad và Pan cơ bản. Nút bắn, lớp, nhóm chạm, nút tắt, script, macro, DPI và vùng lia riêng không được chuyển. Chưa kiểm chứng trên BlueStacks. JSON giữ nguyên bộ.");
    }
}
