using BDuong;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace BDuongStacks;

public partial class MainWindow
{
    internal static IReadOnlyList<SchemeChoice> PickSchemes(Window owner, SchemeFile source)
    {
        if (source.Choices.Count == 1) return source.Choices;
        var (dialog, checks) = BuildPicker(owner, source);
        return dialog.ShowDialog() == true ? source.Choices.Where(c => checks[c.Index].IsChecked == true).ToList() : [];
    }
    internal static (GlassDialog Dialog, List<CheckBox> Checks) BuildPicker(Window owner, SchemeFile source)
    {
        var list = new StackPanel();
        var scroll = new ScrollViewer { MaxHeight = 320, Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Margin = new Thickness(0, 12, 0, 0) };
        var dialog = new GlassDialog("Chọn bộ phím", "Nhập thành bản sao. Các bộ đang có sẽ được giữ nguyên.", "Tiếp tục", extra: scroll) { Owner = owner, Width = 510 };
        var checks = new List<CheckBox>();
        void Update()
        {
            int number = checks.Count(c => c.IsChecked == true);
            dialog.Accept.IsEnabled = number > 0;
            dialog.Accept.Content = $"Nhập {number} bộ";
        }
        var selectAll = new Button { Content = "Chọn tất cả", HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 7) };
        selectAll.Click += (_, _) => { bool mark = checks.Any(c => c.IsChecked != true); foreach (var c in checks) c.IsChecked = mark; Update(); };
        list.Children.Add(selectAll);
        foreach (var entry in source.Choices)
        {
            var label = new TextBlock { Text = entry.Name + (entry.Items > 0 ? $"   ·   {entry.Items} mục" : ""), TextWrapping = TextWrapping.Wrap, MaxWidth = 340 };
            var option = new CheckBox { Content = label, IsChecked = entry.Selected };
            option.Click += (_, _) => Update();
            checks.Add(option);
            list.Children.Add(option);
        }
        Update();
        return (dialog, checks);
    }

    void BackupMaps(object sender, RoutedEventArgs e)
    {
        var dialog = new SaveFileDialog { Filter = "Thư viện BDuongStacks (*.json)|*.json", FileName = "BDuongStacks-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") };
        if (dialog.ShowDialog(this) != true) return;
        try
        {
            string text = SchemeFile.Backup(prefs);
            File.WriteAllText(dialog.FileName, text);
            MapTip.Text = $"Đã sao lưu {prefs.Maps.Count} bộ. Dùng Nhập để phục hồi. Liên kết ứng dụng chỉ lưu trên PC này.";
        }
        catch (Exception ex) { MapTip.Text = "Không sao lưu được. " + ex.Message; }
    }

    async void LinkActive(object sender, RoutedEventArgs e)
    {
        if (device is not { Online: true } current || session != null || measurement != null)
        { MapTip.Text = "Kết nối điện thoại, mở ứng dụng cần gắn và dừng phiên chiếu trước."; return; }
        var profile = prefs;
        var name = prefs.Selected;
        try
        {
            var package = ForegroundApp.Parse(await Android.Adb(life.Token, "-s", current.Serial, "shell", "dumpsys window | grep mCurrentFocus="));
            if (life.IsCancellationRequested || device != current || profile != prefs || prefs.Selected != name || session != null || measurement != null) return;
            if (package == null) { MapTip.Text = "Chưa đọc được ứng dụng đang mở."; return; }
            bool remove = prefs.AppMaps.GetValueOrDefault(package) == name;
            if (!GlassDialog.Confirm(this, remove ? "Bỏ liên kết" : "Tự đổi bộ phím",
                (remove ? "Bỏ liên kết với " : "Tự chọn bộ “" + name + "” khi mở ") + package + "?", remove ? "Bỏ liên kết" : "Gắn bộ phím")) return;
            if (device != current || profile != prefs || prefs.Selected != name || session != null || measurement != null) return;
            if (remove) prefs.AppMaps.Remove(package); else prefs.AppMaps[package] = name;
            if (!Save()) return;
            MapTip.Text = remove ? "Đã bỏ liên kết." : "Đã gắn bộ phím cho ứng dụng trên điện thoại này.";
        }
        catch (Exception) { if (!closing) MapTip.Text = "Không đọc được ứng dụng đang mở. Kiểm tra lại kết nối."; }
    }
}
