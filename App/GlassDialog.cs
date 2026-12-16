using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shell;

namespace BDuongStacks;

internal sealed class GlassDialog : Window
{
    internal readonly Button Accept, Cancel;
    internal GlassDialog(string title, string message, string submit, TextBox? input = null, bool destructive = false, UIElement? extra = null)
    {
        Title = title;
        WindowStyle = WindowStyle.None;
        ShowInTaskbar = false;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Width = 444;
        SizeToContent = SizeToContent.Height;
        ResizeMode = ResizeMode.NoResize;
        Background = Surface.Ink("#121D35");
        WindowChrome.SetWindowChrome(this, new WindowChrome { CaptionHeight = 52, GlassFrameThickness = new(-1), ResizeBorderThickness = new(0), UseAeroCaptionButtons = false });
        SourceInitialized += (_, _) => Glass.Enable(this);
        var body = new StackPanel { Margin = new Thickness(24, 23, 24, 22) };
        Content = new Border { Background = Glass.Brush("Pane"), BorderBrush = Glass.Brush("Rim"), BorderThickness = new Thickness(1), Child = body };
        body.Children.Add(new TextBlock { Text = title, Foreground = Brushes.White, FontSize = 20, FontWeight = FontWeights.SemiBold });
        body.Children.Add(new TextBlock { Text = message, Foreground = Glass.Brush("Dim"), FontSize = 14, TextWrapping = TextWrapping.Wrap, LineHeight = 22, Margin = new Thickness(0, 10, 0, 0) });
        if (extra != null) body.Children.Add(extra);
        if (input != null)
        {
            input.Margin = new Thickness(0, 14, 0, 0);
            body.Children.Add(input);
            Loaded += (_, _) => { input.Focus(); input.SelectAll(); };
        }
        var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 21, 0, 0) };
        Cancel = new Button { Content = "Hủy", IsCancel = true, MinWidth = 86, Margin = new Thickness(0, 0, 9, 0) };
        Accept = new Button { Content = submit, IsDefault = input != null, Style = Glass.Style("Action"), MinWidth = 110 };
        if (destructive) Accept.Background = Glass.Brush("Coral");
        Accept.Click += (_, _) => DialogResult = true;
        actions.Children.Add(Cancel); actions.Children.Add(Accept); body.Children.Add(new WaterGroup { Child = actions });
        if (input == null) Loaded += (_, _) => Cancel.Focus();
    }
    internal static bool Confirm(Window owner, string title, string message, string submit, bool destructive = false) =>
        new GlassDialog(title, message, submit, destructive: destructive) { Owner = owner }.ShowDialog() == true;
}
