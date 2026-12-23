using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using Path = System.Windows.Shapes.Path;

namespace BDuongStacks;

// Only the button stack consumes input. No compositor blur or frame sampling on the video HWND.
internal sealed class PlaybackToolbar : Viewbox
{
    readonly Button[] buttons;
    readonly StackPanel stack = new() { Orientation = Orientation.Horizontal };
    internal IReadOnlyList<Button> Actions => buttons;
    internal WaterGroup Group { get; } = new();

    internal PlaybackToolbar(Action edit, Action typing, Action labels, Action next, Action full, Action details, Action metrics, Action collapse, Action? train = null, Action? sharp = null)
    {
        buttons = new Button[sharp == null ? 8 : 9];
        HorizontalAlignment = HorizontalAlignment.Right;
        VerticalAlignment = VerticalAlignment.Top;
        Stretch = Stretch.Uniform;
        StretchDirection = StretchDirection.DownOnly;
        Margin = new(8, 6, 8, 0);
        Group.Child = stack;
        var glass = new Border
        {
            CornerRadius = new(26),
            BorderThickness = new(1),
            BorderBrush = Glass.Brush("Rim"),
            Background = Glass.Brush("DeepGlass"),
            Padding = new(3, 2, 3, 2),
            Child = Group
        };
        Child = glass;
        Add(0, "M2 4H18Q20 4 20 6V15Q20 17 18 17H2Q0 17 0 15V6Q0 4 2 4Z M4 8h.1 M8 8h.1 M12 8h.1 M16 8h.1 M4 11h.1 M8 11h.1 M12 11h.1 M16 11h.1 M7 14H13",
            "Điều khiển FPS và bộ phím  ·  Ctrl + Shift + A", edit);
        buttons[0].PreviewMouseRightButtonDown += (_, e) => { e.Handled = true; edit(); };
        Add(1, "M3 6V3H17V6 M10 3V17M6 17H14", "Gõ chữ / chơi  ·  Ctrl + Shift + T", typing);
        Add(2, "M1 10Q10 -3 19 10Q10 23 1 10Z M7 10A3 3 0 1 0 13 10A3 3 0 1 0 7 10",
            "Ẩn / hiện nhãn  ·  Ctrl + Shift + H", labels);
        Add(3, "M1 6L10 1L19 6L10 11Z M1 10L10 15L19 10 M1 14L10 19L19 14",
            "Đổi bộ phím  ·  Ctrl + Shift + Q", next);
        Add(5, "M1 10H5L8 3L12 17L15 10H19", "Điểm chạm, đường lia trên PC, FPS và độ trễ  ·  Ctrl + Shift + P", details);
        if (train != null)
        {
            const string hint = "Trái · Điểm chạm, đường lia trên PC, FPS và độ trễ (Ctrl + Shift + P)\nPhải · Bài tập chạy, bắn và lia (Ctrl + Shift + G)";
            buttons[5].ToolTip = hint;
            AutomationProperties.SetName(buttons[5], hint);
            buttons[5].PreviewMouseRightButtonDown += (_, e) => { e.Handled = true; train(); };
        }
        if (sharp != null)
        {
            Add(8, "M8 2Q8 9 1 10Q8 11 8 18Q9 11 16 10Q9 9 8 2Z M16 1V7M13 4H19", "GPU Super Sharp · so sánh hình gốc", sharp);
            Mark(8, true);
        }
        stack.Children.Add(new Border { Height = 18, Width = 1, Margin = new Thickness(5, 0, 5, 0), Background = Glass.Brush("Rim") });
        Add(4, "M8 2H2V8 M12 2H18V8 M2 12V18H8 M12 18H18V12", "Toàn màn hình  ·  F11", full);
        Add(6, "M2 16V9 M7 16V5 M12 16V2 M17 16V7 M1 1L19 19", "Ẩn / hiện thông số đo", metrics);
        Add(7, "M5 3L12 10L5 17 M16 3V17", "Thu thanh công cụ", collapse);
        buttons[0].Foreground = Glass.Brush("Accent");
        buttons[0].Background = Glass.Brush("Choice");
    }

    internal void SetCollapsed(bool collapsed)
    {
        foreach (UIElement item in stack.Children)
            if (item != buttons[7]) item.Visibility = collapsed ? Visibility.Collapsed : Visibility.Visible;
        buttons[7].RenderTransformOrigin = new(.5, .5);
        buttons[7].RenderTransform = collapsed ? new System.Windows.Media.ScaleTransform(-1, 1) : Transform.Identity;
        string hint = collapsed ? "Hiện thanh công cụ" : "Thu thanh công cụ";
        buttons[7].ToolTip = hint;
        AutomationProperties.SetName(buttons[7], hint);
    }

    internal void SetSharp(SharpControl control)
    {
        string hint = control.Label;
        if (buttons.Length < 9 || Equals(buttons[8].ToolTip, hint)) return;
        buttons[8].ToolTip = hint;
        AutomationProperties.SetName(buttons[8], hint);
        Mark(8, control.Enabled);
    }
    internal void SetMetricsHidden(bool value)
    {
        string hint = value ? "Hiện thông số đo" : "Ẩn thông số đo";
        buttons[6].ToolTip = hint;
        AutomationProperties.SetName(buttons[6], hint);
        Mark(6, value);
    }

    void Add(int index, string geometry, string name, Action invoke)
    {
        var icon = new Path
        {
            Data = Geometry.Parse(geometry),
            Width = 18,
            Height = 18,
            Stretch = Stretch.Uniform,
            StrokeThickness = 1.55,
            StrokeLineJoin = PenLineJoin.Round,
            StrokeStartLineCap = PenLineCap.Round,
            StrokeEndLineCap = PenLineCap.Round
        };
        var button = buttons[index] = new Button
        {
            Width = 32,
            Height = 32,
            Padding = new Thickness(0),
            Margin = new Thickness(2, 0, 2, 0),
            Focusable = false,
            Content = icon,
            ToolTip = name,
            Background = Glass.Brush("Well")
        };
        icon.SetBinding(Path.StrokeProperty, new System.Windows.Data.Binding("Foreground") { Source = button });
        AutomationProperties.SetName(button, name);
        ToolTipService.SetPlacement(button, PlacementMode.Bottom);
        ToolTipService.SetInitialShowDelay(button, 350);
        button.Click += (_, _) => invoke();
        stack.Children.Add(button);
    }

    (bool typing, bool muted, bool full, bool details) state;
    internal void Indicate(bool typing, bool muted, bool full, bool details = false)
    {
        if (state == (typing, muted, full, details)) return;
        state = (typing, muted, full, details);
        Mark(1, typing); Mark(2, muted); Mark(4, full); Mark(5, details);
    }
    void Mark(int index, bool selected)
    {
        var button = buttons[index];
        button.Background = Glass.Brush(selected ? "MintGlass" : "Well");
        button.Foreground = selected ? Glass.Brush("Accent") : Brushes.White;
    }
}

internal sealed class PlaybackBadge : Border
{
    readonly TextBlock label = new()
    {
        FontSize = 12,
        FontWeight = FontWeights.SemiBold,
        Foreground = Brushes.White,
        TextWrapping = TextWrapping.Wrap,
        VerticalAlignment = VerticalAlignment.Center
    };
    public string Text { get => label.Text; set => label.Text = value; }
    internal PlaybackBadge()
    {
        IsHitTestVisible = false;
        HorizontalAlignment = HorizontalAlignment.Left;
        VerticalAlignment = VerticalAlignment.Bottom;
        Padding = new Thickness(13, 6, 14, 6); Margin = new Thickness(10, 0, 10, 9);
        CornerRadius = new CornerRadius(17); BorderThickness = new Thickness(1);
        BorderBrush = Glass.Brush("Rim"); Background = Glass.Brush("DeepGlass");
        var row = new DockPanel();
        row.Children.Add(new System.Windows.Shapes.Ellipse { Width = 7, Height = 7, Fill = Glass.Brush("Jade"), Margin = new Thickness(0, 0, 8, 0) });
        row.Children.Add(label); Child = row;
    }
}
