using System.Text.Json;

namespace BDuong;

public record CfgOmission(int Position, string Key, string Reason);
public record CfgPreview(string Text, int Written, int Skipped, string Message)
{
    public IReadOnlyList<CfgOmission> Omissions { get; init; } = [];
    public IReadOnlyList<string> SettingNotes { get; init; } = [];
}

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
        var omissions = new List<CfgOmission>();
        foreach (var n in layout.Nodes)
        {
            void Skip(string reason)
            {
                // No script text, imported labels or commands in the dialog.
                string key = n.Key is { Length:>0 and <=20 } && n.Key.All(char.IsAsciiLetterOrDigit)
                    ? n.Key : "—";
                omissions.Add(new(controls.Count+omissions.Count+1,key,reason));
            }
            string? why = n.Disabled ? "Đang tắt" : n.Fire ? "Nút bắn riêng" :
                n.Layer != 0 ? "Lớp phụ" : n.Together ? "Nhóm nhiều điểm chạm" :
                n.Pulse || n.When != TapMode.Press || n.ContactMs != 0 ? "Kiểu nhấn hoặc thời gian giữ riêng" : null;
            if (why != null) { Skip(why); continue; }
            string type = n.Tool switch { "Tap" => "Tap", "WASD" => "Dpad", "Look" => "Pan", "Repeat" => "TapRepeat", _ => "" };
            if (type == "") { Skip("Công cụ ngoài CFG cơ bản"); continue; }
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
                if (keys.Any(k => k == null)) { Skip("Phím D-pad không tương thích"); continue; }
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
                if (!layout.KeepPadCenter) c["BDuongStacksKeepPadCenter"] = false;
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
                if (ExportKey(n.Key) is not string key) { Skip("Phím không tương thích"); continue; }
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
            check.Has("WASD") && (!check.Pad.SequenceEqual(layout.Pad) || check.KeepPadCenter!=layout.KeepPadCenter))
            throw new InvalidDataException("Không thể kiểm tra lại ánh xạ CFG. Dùng JSON để tránh sai nút.");
        var notes = new List<string>();
        if (check.Has("WASD") && !layout.KeepPadCenter)
            notes.Add("Giữ tâm khi ngược hướng đang tắt. Chỉ BDuongStacks đọc lại tùy chọn riêng này.");
        CfgDifferences.Compare(layout,check,notes);
        for (int i=0;i<expected.Count;i++)
        {
            var before=expected[i];
            var after=check.Nodes[i];
            if (before.StartDelay!=after.StartDelay)
                notes.Add($"{before.Key} · chờ trước khi nhấn {before.StartDelay} → {after.StartDelay} ms.");
            if (before.Tool=="Repeat" && (before.Duration!=after.Duration || before.Count!=after.Count || before.UntilUp!=after.UntilUp))
                notes.Add($"{before.Key} · chạm lặp {Repeat(before)} → {Repeat(after)}.");
        }
        static string Repeat(Binding b) => $"{(b.UntilUp ? "đến khi nhả" : b.Count+" lần")} mỗi {b.Duration} ms";
        int skipped = layout.Nodes.Count - controls.Count;
        return new(output, controls.Count, skipped, $"Giữ {controls.Count}/{layout.Nodes.Count} nút · bỏ qua {skipped}. Có {notes.Count} lưu ý khi nhập lại trong BDuongStacks. CFG chỉ hỗ trợ điều khiển cơ bản. Chưa thử trên BlueStacks. JSON giữ nguyên bộ phím.")
            { Omissions=omissions.AsReadOnly(), SettingNotes=notes.AsReadOnly() };
    }
}
