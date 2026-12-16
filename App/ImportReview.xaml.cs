using System.IO;
using System.Windows;
using System.Windows.Controls;
using BDuong;
using Node = BDuong.Binding;

namespace BDuongStacks;

public partial class ImportReview : Window
{
    readonly Layout draft;
    static readonly string[] States = ["Tất cả", "Đã nhận", "Cần xem lại", "Chưa hỗ trợ"];
    internal ImportReview(Layout map)
    {
        InitializeComponent();
        draft = map;
        Heading.Text = string.IsNullOrWhiteSpace(map.Scheme) ? "Xem trước bộ phím" : map.Scheme;
        Diagram.Preview = true; Diagram.Load(map, true);
        Filter.ItemsSource = States; Filter.SelectedIndex = 0;
        Keys.ItemsSource = "ABCDEFGHIJKLMNOPQRSTUVWXYZ".Select(k => k.ToString()).Concat(Enumerable.Range(0, 10).Select(i => "D" + i))
            .Concat(["Space", "Mouse1", "Mouse2", "Mouse3", "Mouse4", "Mouse5", "Oem3", "Capital", "Return", "LeftShift", "F2", "F3", "F4", "F8", "F9", "F10", "F12"]).Where(k => !map.Blocked(k)).ToArray();
        Filter.SelectionChanged += (_, _) => Refresh();
        Rows.SelectionChanged += (_, _) => Describe();
        Refresh();
    }
    Node[] Points(CfgItem i) => draft.Nodes.Where(n => n.SourceId == i.Id).ToArray();
    int Status(CfgItem item)
    {
        var nodes = Points(item);
        return nodes.Length == 0 ? 3 : item.Note != "" || nodes.Any(n => n.Disabled || draft.Near(n)) ? 2 : 1;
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
            string key = nodes.Length > 0 ? string.Join(" + ", nodes.Select(n => n.Key)) : item.Key;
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
    void PickAim(object sender, RoutedEventArgs e)
    {
        draft.Aim = ((Button)sender).Tag == null ? draft.Aim with { UseZone = false } : draft.Aim.Balanced();
        Describe();
    }
    void Describe()
    {
        var item = Current;
        ZoneOptions.Visibility = item?.Type == "Pan" && Points(item).Any(n => n.Key == "Look") ? Visibility.Visible : Visibility.Collapsed;
        Diagram.Highlight = item?.Id ?? 0; Diagram.Redraw();
        Actions.Visibility = Remap.Visibility = item != null && Target(item) >= 0 ? Visibility.Visible : Visibility.Collapsed;
        Warning.Text = Detail.Text = "";
        TitleLine.Text = "Không có mục phù hợp.";
        if (item == null) return;
        var nodes = Points(item);
        TitleLine.Text = $"{item.Id:00}    {item.Type}    {item.Key}    {item.Label}";
        var lines = new List<string>();
        if (item.Category != "") lines.Add(item.Category);
        foreach (var n in nodes) lines.Add($"{n.Key}   {n.X:P2} × {n.Y:P2}   {(n.Disabled ? "Tạm tắt" : n.Together ? "Đồng thời" : "Đang bật")}");
        if (nodes.Length == 0 && item.X != null) lines.Add($"Vị trí gốc   {item.X:P2} × {item.Y:P2}");
        if (item.Alternate != "") lines.Add($"Tham khảo tay cầm    {item.Alternate}");
        if (item.Type == "Pan") lines.Add((draft.Aim.UseZone ? "Đã chọn vùng lia" : "Dùng điểm gốc") + " • Số lần nhả mô phỏng ← → ↑ ↓   " + string.Join(" / ", draft.Trial()));
        if (item.Note != "") lines.Add(item.Note);
        if (nodes.Any(n => n.Disabled)) lines.Add("Phím trùng hoặc dành cho Windows. Hãy chọn điểm chính hoặc gán phím khác.");
        if (nodes.Any(draft.Near)) lines.Add("Hai điểm rất gần nhau. Kiểm tra trên HUD trước khi chơi.");
        Detail.Text = string.Join("    ·    ", lines);
        Keys.SelectedItem = Keys.Items.Cast<string>().FirstOrDefault(k => !draft.Uses(k));
    }
    void Resolve(object sender, RoutedEventArgs e)
    {
        if (Current is not { } item || Target(item) < 0) return;
        try { draft.Resolve(Target(item), (string)((Button)sender).Tag, Keys.SelectedItem as string ?? ""); Refresh(); }
        catch (InvalidDataException ex) { Warning.Text = ex.Message; }
    }
    void Save(object sender, RoutedEventArgs e)
    {
        try { Layout.Read(draft.Export()); DialogResult = true; }
        catch (Exception ex) { Warning.Text = ex.Message; }
    }
}
