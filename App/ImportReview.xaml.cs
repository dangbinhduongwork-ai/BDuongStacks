using System.IO;
using System.Windows;
using System.Windows.Controls;
using BDuong;
using Node = BDuong.Binding;

namespace BDuongStacks;

public partial class ImportReview : Window
{
    sealed record TriggerChoice(string Key, string Value)
    {
        public override string ToString() => Value;
    }
    readonly Layout draft;
    static readonly string[] States = ["Tất cả", "Đã nhận", "Cần xem lại", "Chưa hỗ trợ"];
    internal ImportReview(Layout map)
    {
        InitializeComponent();
        SourceInitialized += (_, _) => Glass.Enable(this);
        StateChanged += (_, _) => PaneRoot.Margin = new Thickness(WindowState == WindowState.Maximized ? 8 : 0);
        draft = map;
        Compatibility.IsEnabled = map.ImportedPan != null || map.ImportedStick != null;
        Units.ItemsSource = new[] { "Chọn đơn vị WAIT", "Mili giây", "Giây" };
        Heading.Text = string.IsNullOrWhiteSpace(map.Scheme) ? "Xem trước bộ phím" : map.Scheme;
        Diagram.Preview = true; Diagram.Load(map, true);
        Filter.ItemsSource = States; Filter.SelectedIndex = 0;
        Keys.DisplayMemberPath = "Value";
        Keys.SelectedValuePath = "Key";
        var choices = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(k => k.ToString()).Concat(Enumerable.Range(0, 10).Select(i => "D" + i))
            .Concat(["Space", "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5", "Oem3", "Capital", "Return", "LeftShift", "F2", "F3", "F4", "F8", "F9", "F10", "F12"]).Where(k => !map.Blocked(k)).ToArray();
        Keys.ItemsSource = choices.Select(k => new TriggerChoice(k, k switch
        {
            "Mouse1" => "Chuột trái",
            "Mouse2" => "Chuột phải",
            "Mouse3" => "Chuột giữa",
            "Mouse4" => "Chuột X1",
            "Mouse5" => "Chuột X2",
            _ => Surface.Caption(k)
        })).ToArray();
        Filter.SelectionChanged += (_, _) => Refresh();
        Rows.SelectionChanged += (_, _) => Describe();
        Refresh();
    }
    Node[] Points(CfgItem i) => draft.Nodes.Where(n => n.SourceId == i.Id).ToArray();
    int Status(CfgItem item)
    {
        var nodes = Points(item);
        if (item.Type == "Script" && nodes.Length == 0)
        {
            if (SequenceImport.Propose(item, false).Length > 0) return 2;
            try { MacroPlan.Parse("CFG", string.Join("\n", item.Commands)); return 2; }
            catch (InvalidDataException) { return 3; }
        }
        return nodes.Length == 0 ? 3 : item.Type != "Script" && item.Note != "" || nodes.Any(n => n.Disabled || draft.Near(n)) ? 2 : 1;
    }
    CfgItem? Current => (Rows.SelectedItem as TextBlock)?.Tag as CfgItem;
    void Refresh()
    {
        int? selected = Current?.Id;
        Rows.Items.Clear();
        int[] counts = new int[4];
        TextBlock? focus = null;
        foreach (var item in draft.Items)
        {
            var nodes = Points(item);
            int status = Status(item);
            counts[status]++;
            if (Filter.SelectedIndex > 0 && status != Filter.SelectedIndex) continue;
            string key = nodes.Length > 0 ? string.Join(" + ", nodes.Select(n => n.Layer == 0 ? Surface.Caption(n.Key) : draft.Layers[n.Layer - 1] + "+" + Surface.Caption(n.Key))) : item.Key;
            string caption = item.Label.Length > 0 ? item.Label : item.Type;
            var row = new TextBlock
            {
                Tag = item,
                Text = $"{item.Id:00}     {key}    ·    {caption}\n        {States[status]}{(nodes.Any(n => n.Disabled) ? "    × Tạm tắt" : nodes.Any(n => n.Together) ? "    • Đồng thời" : "")}",
                TextTrimming = TextTrimming.CharacterEllipsis,
                Foreground = Surface.Ink(status switch { 1 => "#99F4DA", 2 => "#FFD394", _ => "#CFBCFE" })
            };
            Rows.Items.Add(row);
            if (selected == item.Id) focus = row;
        }
        Summary.Text = $"{draft.Items.Count} mục gốc     •     {counts[1]} đã nhận     •     {counts[2]} cần xem lại     •     {counts[3]} chưa hỗ trợ     /     {draft.Nodes.Count(n => !n.Disabled)} điểm đang bật";
        Accept.IsEnabled = draft.Nodes.Any(n => !n.Disabled);
        Rows.SelectedIndex = focus != null ? Rows.Items.IndexOf(focus) : Rows.Items.Count > 0 ? 0 : -1;
        if (Rows.SelectedItem != null) Rows.ScrollIntoView(Rows.SelectedItem);
        Describe();
    }
    int Target(CfgItem i) => draft.Nodes.FindIndex(n => n.SourceId == i.Id && n.Tool is not ("WASD" or "Look"));
    void PickLayer(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item || Target(item) < 0) return;
        try { draft.ToLayer(Target(item), int.Parse((string)((Button)sender).Tag)); Refresh(); }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; SettingsScroll.ScrollToEnd(); }
    }
    void ShowSteps(object sender, SelectionChangedEventArgs e)
    {
        if (Current is not { } item || item.Type != "Script") return;
        var points = SequenceImport.Propose(item, Units.SelectedIndex == 2);
        ConvertSteps.IsEnabled = Units.SelectedIndex > 0 && points.Length > 0;
        Steps.Text = Units.SelectedIndex < 1 ? "Xác nhận đơn vị trước khi chuyển. Chạm giữ tối thiểu 20 ms." : points.Length == 0 ? "Giá trị chờ ngoài phạm vi 0–5000 ms." :
            string.Join("\n", points.Select((p, i) => $"{i + 1:00}    Chờ {p.Delay} ms    •    {p.X:P2} × {p.Y:P2}"));
    }
    void MakeMacro(object sender, RoutedEventArgs e)
    {
        if (Current is not { Type: "Script" } item || Points(item).Length != 0) return;
        if (Keys.SelectedValue is not string key || draft.Uses(key) || draft.Nodes.Count >= 64)
        { Warning.Text = "Chọn phím trống và kiểm tra giới hạn 64 nút."; return; }
        var editor = new MacroDialog(script: string.Join("\n", item.Commands)) { Owner = this };
        if (editor.ShowDialog() != true || editor.Plan is not { } plan) return;
        var first = plan.Steps[0];
        draft.Nodes.Add(new(key, first.X, first.Y, "Macro") { Macro = plan, SourceId = item.Id });
        Refresh();
    }
    void MakeSequence(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item || Units.SelectedIndex < 1 || Keys.SelectedValue is not string key) return;
        try { draft.ConvertToSequence(item.Id, key, Units.SelectedIndex == 2); Refresh(); }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; SettingsScroll.ScrollToEnd(); }
    }
    void UseCfg(object sender, RoutedEventArgs e)
    {
        Result.Text = draft.ApplyCfgControls();
        Compatibility.IsEnabled = false;
        Refresh();
    }
    void GroupTaps(object sender, RoutedEventArgs e)
    {
        Result.Text = $"Đã ghép {draft.GroupCfgTaps()} nhóm chạm. Kiểm tra trước khi lưu.";
        Refresh();
    }
    void Optimize(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item) return;
        try
        {
            draft.QuickCfgFps(item.Id, Compatibility.IsEnabled);
            Compatibility.IsEnabled = false;
            var origin = draft with { Aim = draft.Aim with { UseZone = false, Camera = CameraMode.Classic } };
            Result.Text = $"Nhấc ngón mô phỏng {origin.Trial().Sum()} → {draft.Trial().Sum()} · Dành 4 điểm FPS, còn 6 điểm khác.";
            Refresh();
        }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; SettingsScroll.ScrollToEnd(); }
    }
    void SwapRoles(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item || !draft.CanPairCfgMouse(item.Id)) return;
        try
        {
            bool right = !draft.Fps.PairedMouse || draft.FireButton != "Mouse2";
            draft.PairMouse(right);
            Result.Text = right ? "Đã chọn chuột phải bắn, trái ngắm." : "Đã chọn chuột trái bắn, phải ngắm.";
            Refresh();
        }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; SettingsScroll.ScrollToEnd(); }
    }
    void PickAim(object sender, RoutedEventArgs e)
    {
        draft.Aim = ((Button)sender).Tag == null ? draft.Aim with { UseZone = false } : draft.Aim.Balanced();
        Describe();
    }
    void Describe()
    {
        SettingsScroll.ScrollToHome();
        var item = Current;
        ZoneOptions.Visibility = item?.Type == "Pan" && Points(item).Any(n => n.Key == "Look") ? Visibility.Visible : Visibility.Collapsed;
        SwapMouse.Visibility = item != null && draft.CanPairCfgMouse(item.Id) ? Visibility.Visible : Visibility.Collapsed;
        QuickFps.Visibility = draft.Has("WASD") ? SwapMouse.Visibility : Visibility.Collapsed;
        SwapMouse.Content = draft.Fps.PairedMouse && draft.FireButton == "Mouse2" ? "Đổi sang trái bắn" : "Phải bắn, trái ngắm";
        Diagram.Highlight = item?.Id ?? 0; Diagram.Redraw();
        Actions.Visibility = Remap.Visibility = item != null && Target(item) >= 0 ? Visibility.Visible : Visibility.Collapsed;
        ActionTarget.Visibility = Visibility.Collapsed;
        if (item != null && Target(item) is int index && index >= 0)
        {
            var target = draft.Nodes[index];
            if (item.Type == "Pan")
            {
                ActionTarget.Visibility = Visibility.Visible;
                ActionTarget.Text = "Các nút dưới đây chỉnh riêng điểm bấm " + Surface.Caption(target.Key);
            }
            bool conflict = draft.Nodes.Any(n => !ReferenceEquals(n, target) && n.Key == target.Key && n.Layer == target.Layer && !n.Disabled);
            Only.IsEnabled = !draft.Blocked(target.Key) && (conflict || target.Disabled);
            int total = draft.AvailableTouches(target);
            bool expand = target.Tool == "Tap" && total >= 2 && total > draft.TouchCount(target);
            Simultaneous.Tag = expand ? "all" : "group";
            Simultaneous.Content = expand ? $"Ghép cả {total} điểm · {Surface.Caption(target.Key)}" : "Chạm đồng thời";
            Simultaneous.IsEnabled = target.Tool == "Tap" && total is >= 2 and <= 10 && !draft.Blocked(target.Key);
        }
        LayerChoices.Visibility = AssignKey.Visibility = Actions.Visibility;
        LayerOne.Content = draft.Layers[0] == "" ? "Lớp 1" : draft.LayerName(1);
        LayerTwo.Content = draft.Layers[1] == "" ? "Lớp 2" : draft.LayerName(2);
        ConvertMacro.Visibility = Proposal.Visibility = ConvertSteps.Visibility = Visibility.Collapsed;
        Warning.Text = Detail.Text = "";
        TitleLine.Text = "Không có mục phù hợp.";
        if (item == null) return;
        var nodes = Points(item);
        TitleLine.Text = $"{item.Id:00}    {item.Type}    {item.Key}    {item.Label}";
        var lines = new List<string>();
        if (item.Type == "Pan" && draft.ImportedPan is { } pan && nodes.Any(n => n.Key == "Look"))
        {
            string gain = draft.Fps.Feel != MouseFeel.Custom ? draft.Fps.Feel.ToString() :
                draft.Aim.Boost > 0 ? $"tăng tốc tối đa {draft.Aim.Boost:P0} (ước lượng)" : "tuyến tính";
            lines.Add($"X {draft.SensitivityX:0.##} · Y {draft.SensitivityY:0.##} · {gain}" + (draft.Aim.Camera == CameraMode.Existing ? "" : $" · {draft.Aim.Camera}"));
            if (SwapMouse.Visibility == Visibility.Visible && draft.Fps.PairedMouse)
                lines.Add(draft.FireButton == "Mouse2" ? "Phải bắn, trái ngắm" : "Trái bắn, phải ngắm");
            lines.Add($"CFG · {pan.ActivationMs} ms · Tweaks {pan.Tweaks} (tham khảo)");
        }
        if (item.Type is "Dpad" or "DPad" && draft.ImportedStick is { } pad && nodes.Any(n => n.Key == "WASD"))
        {
            lines.Add($"Đang dùng · chờ {draft.Fps.ActivationMs} ms · kéo đầu {draft.Fps.StartSwipeMs} ms · đổi hướng {draft.Fps.SteeringMs} ms");
            lines.Add($"CFG · tốc độ {pad.Speed} · kích hoạt {pad.ActivationMs} ms · tốc độ đầu {pad.ActivationSpeed}");
        }
        if (item.Category != "") lines.Add(item.Category);
        foreach (var n in nodes) lines.Add($"{Surface.Caption(n.Key)}   {n.X:P2} × {n.Y:P2}   {(n.Disabled ? "Tạm tắt" : n.Together ? "Đồng thời" : "Đang bật")}");
        if (nodes.Length == 0 && item.X != null) lines.Add($"Vị trí gốc   {item.X:P2} × {item.Y:P2}");
        if (item.Alternate != "") lines.Add($"Tham khảo tay cầm    {item.Alternate}");
        if (item.Type == "Pan") lines.Add((draft.Aim.UseZone ? "Đã chọn vùng lia" : "Dùng điểm gốc") + " • Số lần nhả mô phỏng ← → ↑ ↓   " + string.Join(" / ", draft.Trial()));
        if (item.Type == "Script")
        {
            if (nodes.Length == 0) Remap.Visibility = ConvertMacro.Visibility = Visibility.Visible;
            if (nodes.Length > 0) lines.Add(nodes[0].Macro != null ? "Đã chuyển thành macro. Sửa trong bảng công cụ." : "Đã chuyển sang chuỗi chạm. Sửa từng bước trên sơ đồ.");
            else if (SequenceImport.Propose(item, false).Length > 0)
            {
                Proposal.Visibility = ConvertSteps.Visibility = Remap.Visibility = Visibility.Visible;
                Units.SelectedIndex = -1; Units.SelectedIndex = 0;
                lines.Add("Chưa bật. Chọn đơn vị WAIT cho chuỗi hoặc xem macro theo mili giây.");
                lines.Add(string.Join("  ·  ", item.Commands));
            }
            else lines.Add("Chưa bật. Xem và sửa trước khi lưu macro. Chỉ nhận tap, wait và swipe, thời gian theo ms.");
        }
        else if (item.Note != "") lines.Add(item.Note);
        foreach (var n in nodes.Where(n => n.Layer > 0)) lines.Add(draft.LayerName(n.Layer));
        foreach (var n in nodes.Where(n => n.Tool == "Repeat")) lines.Add((n.UntilUp ? "Giữ để lặp" : $"{n.Count} lần") + $" · {n.Duration} ms");
        foreach (var n in nodes.Where(n => n.Disabled))
        {
            try { draft.CheckTrigger(n.Key); }
            catch (InvalidDataException ex) { lines.Add(ex.Message); continue; }
            if (n.Tool == "Tap" && draft.AvailableTouches(n) >= 2)
                lines.Add("Chọn Ghép cả nhóm để chạm đồng thời hoặc gán phím riêng cho điểm này.");
            else lines.Add("Chọn Chỉ điểm này để bật riêng hoặc gán phím khác.");
        }
        if (nodes.Any(draft.Near)) lines.Add("Hai điểm rất gần nhau. Kiểm tra trên HUD trước khi chơi.");
        Detail.Text = string.Join("    ·    ", lines);
        string preferred = item.Key switch { "CapsLock" => "Capital", _ => item.Key.Length == 1 && char.IsAsciiDigit(item.Key[0]) ? "D" + item.Key : item.Key };
        var available = Keys.Items.Cast<TriggerChoice>().Select(k => k.Key).Where(k => !draft.Uses(k));
        Keys.SelectedValue = available.Contains(preferred) ? preferred : available.FirstOrDefault();
    }
    void Resolve(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item || Target(item) < 0) return;
        try { draft.Resolve(Target(item), (string)((Button)sender).Tag, Keys.SelectedValue as string ?? ""); Refresh(); }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; SettingsScroll.ScrollToEnd(); }
    }
    void Dismiss(object sender, RoutedEventArgs e) => Close();
    void Save(object sender, RoutedEventArgs e)
    {
        try { Layout.Read(draft.Export()); DialogResult = true; }
        catch (Exception ex) { Warning.Text = ex.Message; }
    }
}
