using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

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
        Wordmark.Visibility = width < 1010 ? Visibility.Collapsed : Visibility.Visible;
        double inset = width < 1100 ? 8 : width < 1300 ? 15 : 20;
        foreach (ListBoxItem item in Nav.Items) item.Padding = new Thickness(inset, 0, inset, 0);
        PositionDrop(false);
    }

    static bool AllowMotion => SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast && !SystemParameters.IsRemoteSession;

    void ReflectLight(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!AllowMotion || TabLens.ActualWidth < 1 || TabLens.ActualHeight < 1) return;
        SetReflection(e.GetPosition(TabLens));
    }

    void SetReflection(Point p)
    {
        var x = p.X / TabLens.ActualWidth;
        // The reflection fades at both ends. No polling or animation runs while idle.
        Reflection.Opacity = Math.Clamp(Math.Min(x, 1 - x) * 6, 0, 1);
        if (Reflection.Opacity > 0)
            LensLight.Center = LensLight.GradientOrigin = new Point(x, .12 + .35 * p.Y / TabLens.ActualHeight);
    }

    void ClearReflection(object sender, System.Windows.Input.MouseEventArgs e) => Reflection.Opacity = 0;

    void PositionDrop(bool animate)
    {
        if (Nav.SelectedItem is not ListBoxItem tab || tab.ActualWidth <= 0) return;
        double left = tab.TranslatePoint(new Point(), TabTrack).X;
        Reflection.Opacity = 0;
        bool motion = animate && !smoke && IsLoaded && AllowMotion && TabLens.ActualWidth > 0;
        Set(Canvas.LeftProperty, left);
        Set(WidthProperty, tab.ActualWidth);

        void Set(DependencyProperty property, double target)
        {
            double start = (double)TabLens.GetValue(property);
            TabLens.BeginAnimation(property, null);
            TabLens.SetValue(property, target);
            if (!motion || !double.IsFinite(start) || Math.Abs(start - target) < 1) return;
            TabLens.BeginAnimation(property, new DoubleAnimation(start, target, TimeSpan.FromMilliseconds(205))
            {
                FillBehavior = FillBehavior.Stop,
                EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
            });
        }
    }
}
