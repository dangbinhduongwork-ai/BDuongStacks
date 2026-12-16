using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BDuongStacks;

// Render the same components as playback, with a bundled illustration instead of any user's screen.
internal static class GlassSmoke
{
    internal static async Task Check(string target)
    {
        int clicks = 0;
        void Count() => clicks++;
        var rail = new PlaybackToolbar(Count, Count, Count, Count, Count);
        var scene = new Grid();
        var surface = new Surface { Preview = true };
        surface.Load(new BDuong.Layout(), false);
        var badge = new PlaybackBadge { Text = "F1  Khóa chuột     •     Ctrl + Shift + A  Sửa phím" };
        scene.Children.Add(new Landscape());
        scene.Children.Add(surface);
        scene.Children.Add(badge);
        scene.Children.Add(rail);
        var host = new Window
        {
            Content = scene,
            ShowInTaskbar = false,
            ShowActivated = false,
            Left = -5000,
            Top = -5000,
            WindowStartupLocation = WindowStartupLocation.Manual,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStyle = WindowStyle.None,
            ResizeMode = ResizeMode.NoResize
        };
        scene.Width = 1120; scene.Height = 560;
        host.Show();
        foreach (var size in new[] { new Size(1120, 560), new Size(480, 180), new Size(320, 620) })
        {
            scene.Width = size.Width; scene.Height = size.Height;
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            scene.UpdateLayout();
            var buttons = ((StackPanel)((Border)rail.Child).Child).Children.OfType<Button>().ToArray();
            if (buttons.Length != 5 || badge.IsHitTestVisible) throw new InvalidOperationException("Playback chrome");
            foreach (var b in buttons)
            {
                Point center = b.TranslatePoint(new Point(b.ActualWidth / 2, b.ActualHeight / 2), scene);
                if (!new Rect(size).Contains(center) || b.Focusable ||
                    scene.InputHitTest(center) is not DependencyObject hit || hit != b && !b.IsAncestorOf(hit))
                    throw new InvalidOperationException($"Missed toolbar target in {size}: {b.ToolTip} at {center}, hit={scene.InputHitTest(center)?.GetType().Name}, shown={b.IsVisible}, size={scene.ActualWidth}x{scene.ActualHeight}");
                b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            }
            if (size.Width == 1120) Capture(scene, Path.Combine(target, "playback.png"));
            rail.Indicate(true, true, true); rail.Indicate(false, false, false);
        }
        host.Close();
        if (clicks != 15 || surface.Engine.Count != 0) throw new InvalidOperationException("Toolbar action dispatch");
        var input = new TextBox { Text = "Bộ phím mẫu" };
        var prompt = new GlassDialog("Đổi tên bộ phím", "Tên hiển thị trong danh sách bộ phím", "Lưu tên", input)
        { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
        prompt.Show();
        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
        if (!prompt.Cancel.IsCancel || !prompt.Accept.IsDefault || input.ActualWidth < 180)
            throw new InvalidOperationException("Rename action layout");
        Capture(prompt, Path.Combine(target, "dialog.png"));
        prompt.Close();
        var destructive = new GlassDialog("Đặt lại", "Xác nhận đặt lại?", "Đặt lại", destructive: true);
        if (destructive.Accept.IsDefault || !destructive.Cancel.IsCancel) throw new InvalidOperationException("Unsafe default action");
        destructive.Close();
    }

    static void Capture(FrameworkElement root, string file)
    {
        var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(root);
        var image = new PngBitmapEncoder();
        image.Frames.Add(BitmapFrame.Create(bitmap));
        using var output = File.Create(file);
        image.Save(output);
    }
}
