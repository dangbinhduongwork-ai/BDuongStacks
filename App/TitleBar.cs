using System.Windows;
using System.Windows.Controls;

namespace BDuongStacks;

public partial class MainWindow
{
    void UpdateCaption()
    {
        bool maximized = WindowState == WindowState.Maximized;
        Shell.Margin = new Thickness(maximized ? 8 : 0);
        MaxButton.Content = maximized ? "\uE923" : "\uE922";
        MaxButton.ToolTip = maximized ? "Khôi phục" : "Phóng to";
    }

    void TitleBarResized(object sender, SizeChangedEventArgs e)
    {
        if (!e.WidthChanged) return;
        // Keep the tab names and the update action visible at the minimum window size.
        var width = e.NewSize.Width;
        Wordmark.Visibility = width < 1050 ? Visibility.Collapsed : Visibility.Visible;
        double inset = width < 1050 ? 5 : width < 1160 ? 7 : width < 1300 ? 12 : 18;
        foreach (ListBoxItem item in Nav.Items) item.Padding = new Thickness(inset, 0, inset, 0);
        PositionDrop(false);
    }

    void ReflectLight(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (Glass.Motion) TabLens.Reflect(e.GetPosition(TabLens));
    }

    void ClearReflection(object sender, System.Windows.Input.MouseEventArgs e) => TabLens.Reflect(null);

    void PositionDrop(bool animate)
    {
        if (Nav.SelectedItem is not ListBoxItem tab || tab.ActualWidth <= 0) return;
        double left = tab.TranslatePoint(new Point(), TabTrack).X;
        TabLens.MoveTo(new(left, left + tab.ActualWidth), animate && !smoke && IsLoaded && Glass.Motion);
    }
}
