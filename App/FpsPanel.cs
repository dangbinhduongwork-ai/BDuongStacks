using BDuong;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace BDuongStacks;

internal sealed partial class ToolsPanel
{
    void ChooseShortcut(string label, string current, Action<string> use)
    {
        var keys = new[] { "" }.Concat(FpsControls.Keys.Where(k => k == current || !target.Map.Uses(k))).ToArray();
        var combo = new ComboBox { ItemsSource = keys.Select(k => k == "" ? "Tắt" : Surface.Caption(k)), SelectedIndex = Array.IndexOf(keys, current), MinWidth = 110 };
        combo.SelectionChanged += (_, _) =>
        {
            if (combo.SelectedIndex < 0) return;
            use(keys[combo.SelectedIndex]);
            target.Change();
            target.FocusBoard();
        };
        options.Children.Add(Pair(Text(label), combo));
    }

    void GameCamera(Layout map)
    {
        void Apply(FpsControls value) { map.Fps = value; target.Change(); }
        Explain("Hệ số dưới đây nhân với độ nhạy X/Y. Mức 1× giữ nguyên.");
        Range("Giữ chuột phải", map.Fps.RightScale, .1, 3, .01, v => Apply(map.Fps with { RightScale = v }), "×");
        Range("Giữ lớp 1", map.Fps.Layer1, .1, 3, .01, v => Apply(map.Fps with { Layer1 = v }), "×");
        Range("Giữ lớp 2", map.Fps.Layer2, .1, 3, .01, v => Apply(map.Fps with { Layer2 = v }), "×");
        Range("Làm mượt", map.Fps.Smooth * 100, 0, 50, 1, v => Apply(map.Fps with { Smooth = v / 100 }), "%");
        Explain("0% phản hồi ngay. Tăng để chuyển một phần chuyển động sang nhịp kế tiếp.");
        ChooseShortcut("Đổi bù DPI", map.Fps.DpiKey, key => map.Fps = map.Fps with { DpiKey = key });
        Range("DPI thứ hai", map.Fps.AlternateDpi, 100, 32000, 50, v => Apply(map.Fps with { AlternateDpi = (int)v }));
        Explain("Phím này chỉ đổi mức bù trong ứng dụng. Đổi DPI trên chuột riêng nếu cần.");
    }

    void PointTiming(BDuong.Binding node)
    {
        var picker = new ComboBox
        {
            ItemsSource = new[] { "Khi nhấn", "Giữ đủ lâu", "Khi nhả", "Nhấn hai lần" },
            SelectedIndex = (int)node.When
        };
        picker.SelectionChanged += (_, _) =>
        {
            if (target.Selected == null || picker.SelectedIndex < 0) return;
            target.Replace(target.Selected with { When = (TapMode)picker.SelectedIndex, Pulse = false });
            Details();
        };
        options.Children.Add(Pair(Text("Kích hoạt"), picker));
        if (node.When is TapMode.Double or TapMode.Hold)
            Range(node.When == TapMode.Double ? "Khoảng nhấn đôi" : "Ngưỡng giữ", node.TriggerMs, 50, 1500, 10,
                v => target.Replace(target.Selected! with { TriggerMs = (int)v }), " ms");
        Flag("Thời gian chạm riêng", node.ContactMs > 0, on =>
        {
            target.Replace(target.Selected! with { ContactMs = on ? 100 : 0, Pulse = false });
            Details();
        });
        if (node.ContactMs > 0)
            Range("Thời gian chạm", node.ContactMs, 16, 5000, 4, v => target.Replace(target.Selected! with { ContactMs = (int)v }), " ms");
        else Explain(node.When == TapMode.Release ? "Chạm 32 ms khi nhả." : "Điểm đang giữ sẽ nhả theo phím.");
    }
}
