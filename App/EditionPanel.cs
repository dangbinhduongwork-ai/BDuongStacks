using BDuong;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace BDuongStacks;

public partial class MainWindow
{
    static int AutoTarget => Math.Min(120, ProductBuild.Access.MaxFps);

    void ConfigureEdition()
    {
        var access = ProductBuild.Access;
        EditionButton.Content = ProductBuild.Edition + " · Preview";
        EditionStatus.Text = $"Đang dùng {ProductBuild.Edition}  ·  v{UpdateWorker.Current.ToString(3)}";
        (access.Pro ? ProCard : FreeCard).BorderBrush = new SolidColorBrush(Color.FromRgb(108, 228, 206));
        FreeLimits.Text = $"Tới {Entitlements.Free.MaxFps} FPS  ·  {Entitlements.Free.MaxSize} px";
        ProLimits.Text = $"Auto ưu tiên 120 FPS  ·  trần {Entitlements.ProPreview.MaxFps} FPS";
        RecordingHint.Text = $"Khi ghi MKV, cấu hình đầu phiên được giữ nguyên. Video lưu tại Videos / {ProductBuild.Folder}.";
        if (access.Pro) return;

        PresetRow.Visibility = SmartFps.Visibility = RememberPlays.Visibility = Visibility.Collapsed;
        ExtendedStudy.Visibility = TunePanel.Visibility = Visibility.Collapsed;
        CompetitiveSetup.Content = "Khám phá Pro";
        CompetitiveSetup.ToolTip = "Xem quyền lợi của từng phiên bản";
        OptimizeShooter.ToolTip = "Tạo bản sao với WASD, chuột phải bắn và chuột trái ngắm.";
        ShooterHint.Text = "Free hỗ trợ hai nút chuột và lia X/Y. Tối ưu FPS dùng một bộ phím riêng, giữ nguyên bản gốc.";
    }

    internal void ExerciseFree()
    {
        if (!smoke || ProductBuild.Access.Pro || ProductBuild.Folder == "BDuongStacks Preview")
            throw new InvalidOperationException("Free test must be isolated");
        if (Fps.Items.Count != 4 || Resolution.Items.Count != 3 || PresetRow.Visibility != Visibility.Collapsed ||
            Extended || ExtendedStudy.Visibility != Visibility.Collapsed || SmartFps.IsEnabled)
            throw new InvalidOperationException("Free video limits");
        LoadProfile("default");
        Nav.SelectedIndex = 1;
        Fps.SelectedIndex = 2;
        Resolution.SelectedIndex = 1;
        if (prefs.Options.Fps != 45 || prefs.Options.Size != 960) throw new InvalidOperationException("Free manual picker");
        CompetitiveSetup.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (Nav.SelectedIndex != 4 || !EditionStatus.Text.Contains("Free")) throw new InvalidOperationException("Edition help");
        Nav.SelectedIndex = 1;
        OptimizeShooter.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        if (prefs.Maps.Count != 2 || !prefs.Active.Fps.PairedMouse || prefs.Options.SmartFps)
            throw new InvalidOperationException("Paired shooter on Free");
        CloneMap(this, new());
        if (prefs.Maps.Count != 2) throw new InvalidOperationException("Free duplicate");
        Nav.SelectedIndex = 2;
        Editor.Add("Z");
        Editor.AddLinkedTouch(.2, .4);
        var snapshot = prefs.Active.Export();
        Editor.AddLinkedTouch(.8, .3);
        if (snapshot != prefs.Active.Export() || !MapTip.Text.Contains("2 điểm")) throw new InvalidOperationException("Free grouped rollback");
        Editor.History(false);
        if (prefs.Active.Nodes.Count(n => n.Key == "Z") != 1) throw new InvalidOperationException("Undo after refusal");
        Editor.History(true);
        foreach (var key in new[] { "Q", "B", "T", "P", "O", "I" }) Editor.Add(key);
        if (Editor.Map.Nodes.Count != 15 || !Editor.SavePoint()) throw new InvalidOperationException("Free node limit");
        ShooterProfile.Verify(Editor.Map, 20d / 9);
    }
}
