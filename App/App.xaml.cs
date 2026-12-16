using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class App : Application
{
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        bool smoke = e.Args is ["--smoke", _];
        try
        {
            var window = new MainWindow(smoke);
            MainWindow = window;
            if (!smoke) { window.Show(); return; }
            string target = Path.GetFullPath(e.Args[1]);
            Directory.CreateDirectory(target);
            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.Left = -5000; window.Top = -5000;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            for (int i = 0; i < 7; i++)
            {
                window.Nav.SelectedIndex = i < 5 ? i : 2;
                if (i == 5) { window.Editor.Place("Sequence", .36, .46); window.Editor.ShowInspector(); }
                if (i == 6) { window.Width = 942; window.Height = 640; }
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var root = (FrameworkElement)window.Content;
                root.UpdateLayout();
                var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(root);
                var image = new PngBitmapEncoder();
                image.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create(Path.Combine(target, (i < 5 ? "page-" + i : i == 5 ? "inspector" : "compact") + ".png"));
                image.Save(file);
            }
            await window.Exercise();
            Shutdown(0);
        }
        catch (Exception ex)
        {
            if (smoke) File.WriteAllText(Path.Combine(e.Args[1], "error.log"), ex.ToString());
            else MessageBox.Show(ex.Message, "BDuongStacks");
            Shutdown(1);
        }
    }
}
