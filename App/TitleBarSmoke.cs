using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class MainWindow
{
    // Called only by the isolated --smoke window. It never opens a network connection.
    internal async Task ExerciseTitleBar()
    {
        if (!smoke) throw new InvalidOperationException("Smoke window required");
        var originalWidth = Width;
        int originalPage = Nav.SelectedIndex;
        foreach (double width in new[] { MinWidth, 1037, 1038, 1127, 1128, 1210, 1328, 1600 })
        {
            Width = width;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            Check(LeftOf(Brand) + Brand.ActualWidth <= LeftOf(TabTrack), "Brand overlap");
            Check(LeftOf(Nav) + Nav.ActualWidth <= LeftOf(Actions), "Actions overlap");
            Check(LeftOf(Actions) + Actions.ActualWidth <= TitleBar.ActualWidth, "Clipped buttons");
            Check(!WindowChrome.GetIsHitTestVisibleInChrome(Brand), "No caption drag region");
            Check(WindowChrome.GetIsHitTestVisibleInChrome(Nav), "Navigation swallowed by caption");
            Check(WindowChrome.GetIsHitTestVisibleInChrome(UpdateButton), "Update swallowed by caption");
            Check(WindowChrome.GetIsHitTestVisibleInChrome(MaxButton), "Window controls swallowed by caption");

            for (int i = 0; i < Nav.Items.Count; i++)
            {
                Nav.SelectedIndex = i;
                TitleBar.UpdateLayout();
                var tab = (ListBoxItem)Nav.Items[i];
                Check(tab.ActualWidth > 40 && LeftOf(tab) + tab.ActualWidth <= LeftOf(Actions), "Clipped tab");
                Check(Math.Abs(LeftOf(tab) - LeftOf(TabLens) - TabLens.Shape.Left) < 1.1 &&
                      Math.Abs(tab.ActualWidth - TabLens.Shape.Width) < 1.1, "Wrong tab highlight");
                Check(Pages.Children[i].Visibility == Visibility.Visible, "Wrong page");
                CheckHit(tab);
            }
            TabLens.Reflect(new Point(TabLens.Shape.Center, 5));
            Check(TabLens.LightStrength > 0, "Missing reflection");
            TabLens.Reflect(new Point(-1, 0));
            Check(TabLens.LightStrength == 0, "Lingering reflection");

            foreach (string label in new[] { "Cập nhật", "Hủy kiểm tra", "Hủy tải · 100%", "Bản mới nhất" })
            {
                SetUpdateAction(label, label.StartsWith("Hủy") ? "Cancel" : label == "Bản mới nhất" ? "Current" : null);
                TitleBar.UpdateLayout();
                CheckHit(UpdateButton);
                CheckHit(MaxButton);
                var symbol = (FrameworkElement)UpdateButton.Template.FindName("Symbol", UpdateButton);
                var line = (StackPanel)VisualTreeHelper.GetParent(symbol);
                Check(line.ActualWidth <= UpdateButton.ActualWidth - 6, "Clipped updater label");
            }
        }
        using var test = new CancellationTokenSource();
        updating = test;
        UpdateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(test.IsCancellationRequested, "Cannot cancel from caption");
        updating = null;
        SetUpdateAction("Cập nhật");
        Width = originalWidth;
        Nav.SelectedIndex = originalPage;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

        double LeftOf(FrameworkElement e) => e.TranslatePoint(new Point(), TitleBar).X;
        void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException($"{message} at {ActualWidth} DIP");
        }
        void CheckHit(FrameworkElement e)
        {
            var center = e.TranslatePoint(new Point(e.ActualWidth / 2, e.ActualHeight / 2), TitleBar);
            var hit = TitleBar.InputHitTest(center) as DependencyObject;
            Check(hit == e || hit != null && e.IsAncestorOf(hit), "Missed hit target " + e.Name);
        }
    }
}
