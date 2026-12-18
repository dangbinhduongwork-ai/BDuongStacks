using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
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
        foreach (double width in new[] { MinWidth, 997, 998, 1097, 1098, 1327, 1328, 1600 })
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

            var targets = new List<DropShape>();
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
                targets.Add(TabLens.Shape);
            }
            CheckFlow(targets);
            TabLens.Reflect(new Point(TabLens.Shape.Center, 5));
            Check(TabLens.LightStrength > 0, "Missing reflection");
            TabLens.Reflect(new Point(-1, 0));
            Check(TabLens.LightStrength == 0, "Lingering reflection");

            foreach (var phase in Enum.GetValues<UpdatePhase>())
            {
                SetUpdateAction(phase, 63);
                TitleBar.UpdateLayout();
                CheckHit(UpdateButton);
                CheckHit(MaxButton);
                var hint = System.Windows.Automation.AutomationProperties.GetName(UpdateButton);
                Check(Math.Abs(UpdateButton.ActualWidth - 34) < 1 && UpdateButton.Content is Grid && UpdateSymbol.Data != null &&
                      !string.IsNullOrEmpty(hint) && Equals(UpdateButton.ToolTip, hint), "Missing compact updater or label");
                Check(UpdateRing.IsVisible == (phase is UpdatePhase.Checking or UpdatePhase.Downloading), "Updater ring state");
                if (phase == UpdatePhase.Downloading)
                {
                    Check(hint.Contains("63%") && UpdateRing.StrokeDashOffset > 0, "Missing download progress");
                    SetUpdateAction(phase, 100);
                    Check(UpdateRing.StrokeDashOffset == 0, "Incomplete progress circle");
                }
            }
        }
        offered = new(new Version(9,1,2)) { Notes = "Giữ nguyên bộ phím.\nChỉ tải tệp thay đổi." };
        prepared = true;
        SetUpdateAction();
        Check(UpdateDot.IsVisible && UpdateButton.ToolTip?.ToString()?.Contains("v9.1.2") == true, "missing ready badge");
        var preview = ReleaseDialog(offered, true);
        preview.ShowActivated = false; preview.ShowInTaskbar = false; preview.Show(); preview.UpdateLayout();
        Check(preview.Accept.IsEnabled && preview.ActualHeight is > 120 and < 630, "update dialog layout");
        preview.Close();
        offered = null; prepared = false; SetUpdateAction();
        using var test = new CancellationTokenSource();
        updating = test;
        SetUpdateAction(UpdatePhase.Checking);
        UpdateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        Check(test.IsCancellationRequested, "Cannot cancel from caption");
        updating = null;
        SetUpdateAction();
        if (!ProductBuild.CanUpdate)
        {
            Nav.SelectedIndex = 0;
            UpdateButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Nav.SelectedIndex == 4 && !updateTimer.IsEnabled && updating == null &&
                  UpdatePreference.Visibility == Visibility.Collapsed && BuildLabel.Text.Contains(Title) &&
                  ProductBuild.Folder != "BDuongStacks", "Preview must stay off Community feed");
        }
        Width = originalWidth;
        Nav.SelectedIndex = originalPage;
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);

        double LeftOf(FrameworkElement e) => e.TranslatePoint(new Point(), TitleBar).X;
        void Check(bool valid, string message)
        {
            if (!valid) throw new InvalidOperationException($"{message} at {ActualWidth} DIP");
        }
        void CheckFlow(List<DropShape> tabs)
        {
            Check(!TabLens.IsHitTestVisible, "Drop intercepts clicks");
            foreach (var start in tabs)
                foreach (var end in tabs)
                {
                    if (start == end) continue;
                    var middle = start.Towards(end, .43);
                    Check(middle.Width > Math.Max(start.Width, end.Width) && middle.Neck > 8 &&
                        Math.Sign(middle.Flow) == Math.Sign(end.Center - start.Center), "No liquid bridge");
                    for (int step = 0; step <= 64; step++)
                    {
                        var s = start.Towards(end, step / 64d);
                        Check(s.Left >= -2 && s.Right <= TabTrack.ActualWidth + 2 &&
                            s.Width is > 40 and < 270 && s.Neck is >= 0 and < 14, "Invalid contour");
                    }
                }
            // Seek the actual WPF clocks without sleeping or depending on the display refresh rate.
            var origin = tabs[^1];
            var move = TabLens.MoveTo(tabs[0], true)!;
            move.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(158), TimeSeekOrigin.BeginTime);
            var interrupted = TabLens.Shape;
            Check(interrupted.Neck > 6, "No animation");
            var turn = TabLens.MoveTo(origin, true)!;
            Check(TabLens.Shape == interrupted, "Jump when reversing direction");
            turn.Controller!.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(510), TimeSeekOrigin.BeginTime);
            Check(TabLens.Shape == origin, "Drop did not settle");
            TabLens.MoveTo(tabs[1], true);
            Check(TabLens.MoveTo(origin, false) == null && TabLens.Shape == origin, "Resize or reduced motion did not snap");
        }
        void CheckHit(FrameworkElement e)
        {
            var center = e.TranslatePoint(new Point(e.ActualWidth / 2, e.ActualHeight / 2), TitleBar);
            var hit = TitleBar.InputHitTest(center) as DependencyObject;
            Check(hit == e || hit != null && e.IsAncestorOf(hit), "Missed hit target " + e.Name);
        }
    }
}
