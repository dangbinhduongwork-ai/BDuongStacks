using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace BDuongStacks;

public partial class App : Application
{
    void Guard(MainWindow window)
    {
        var guard = new CrashGuard(CrashGuard.Open(), window.AbortSession, window.CloseAfterError);
        guard.AttachProcess();
        guard.Attach(Dispatcher);
    }
    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        if (e.Args.FirstOrDefault() == "--apply-update") { Shutdown(UpdateWorker.Run(e.Args)); return; }
        if (e.Args is ["--recover-update", var parent]) { Shutdown(UpdateWorker.WaitAndResume(parent)); return; }
        if (e.Args.Length == 0 && UpdateWorker.Resume() is int resultCode) { Shutdown(resultCode); return; }
        bool probe = e.Args is ["--update-probe"];
        bool smoke = e.Args is ["--smoke", _] or ["--smoke", _, "--cfg", _];
        try
        {
            var window = new MainWindow(smoke || probe);
            MainWindow = window;
            if (probe)
            {
                window.ShowInTaskbar = window.ShowActivated = false;
                window.WindowStartupLocation = WindowStartupLocation.Manual;
                window.Left = window.Top = -5000;
                window.Show();
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                Shutdown(window.IsLoaded && window.ActualWidth > 0 ? 0 : 1);
                return;
            }
            if (!smoke)
            {
                if (e.Args is ["--confirm-update", var confirm] && Guid.TryParseExact(confirm, "N", out var ticket))
                {
                    window.IsEnabled = false;
                    window.Show();
                    await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                    if (!window.IsLoaded || !window.IsVisible || window.ActualWidth <= 0) { Shutdown(1); return; }
                    var plan=UpdateWorker.Confirm(ticket);
                    // Only after confirmation. A broken update must still crash and roll back.
                    Guard(window);
                    window.IsEnabled = true;
                    window.UpdateResult("ok");
                    await Task.Delay(2000);
                    await Task.Run(() => UpdateWorker.FinishConfirmed(AppContext.BaseDirectory, ticket,plan));
                    return;
                }
                Guard(window);
                window.Show();
                if (e.Args is ["--after-update", var nonce, var result] && Guid.TryParseExact(nonce, "N", out var id))
                {
                    window.UpdateResult(result);
                    await Task.Delay(2000);
                    await Task.Run(() => UpdateWorker.Cleanup(AppContext.BaseDirectory, id));
                }
                return;
            }
            string target = Path.GetFullPath(e.Args[1]);
            Directory.CreateDirectory(target);
            window.ShowInTaskbar = false;
            window.ShowActivated = false;
            window.Left = -5000; window.Top = -5000;
            window.WindowStartupLocation = WindowStartupLocation.Manual;
            window.Show();
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            await window.ExerciseTitleBar();
            await GlassSmoke.Check(target);
            GlassSmoke.PlayerCaption(target);
            for (int i = 0; i < 7; i++)
            {
                window.Nav.SelectedIndex = i < 2 ? i : i < 5 ? i + 1 : 3;
                if (i == 5) { window.Editor.Place("Sequence", .36, .46); window.Editor.ShowInspector(); }
                if (i == 6) { window.Width = 942; window.Height = 640; }
                await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                var root = (FrameworkElement)window.Content;
                root.UpdateLayout();
                GlassSmoke.CheckButtons(root, i == 2);
                var bitmap = new RenderTargetBitmap((int)root.ActualWidth, (int)root.ActualHeight, 96, 96, PixelFormats.Pbgra32);
                bitmap.Render(root);
                if (i == 0)
                {
                    var header = new RenderTargetBitmap(bitmap.PixelWidth, 84, 96, 96, PixelFormats.Pbgra32);
                    header.Render(root);
                    var preview = new PngBitmapEncoder();
                    preview.Frames.Add(BitmapFrame.Create(header));
                    using var capture = File.Create(Path.Combine(target, "titlebar.png"));
                    preview.Save(capture);
                }
                var image = new PngBitmapEncoder();
                image.Frames.Add(BitmapFrame.Create(bitmap));
                using var file = File.Create(Path.Combine(target, (i < 5 ? "page-" + i : i == 5 ? "inspector" : "compact") + ".png"));
                image.Save(file);
            }
            window.ExerciseConnection(target);
            await GlassSmoke.MouseGroups(window, target);
            var sample = BDuong.LayoutImport.Parse("""{"ControlSchemes":[{"Name":"Bộ phím mẫu","GameControls":[{"Type":"Tap","Key":"MouseXButton1","X":24,"Y":80},{"Type":"Tap","Key":"MouseXButton1","X":78,"Y":51},{"Type":"Pan","X":64,"Y":35},{"Type":"Script","Key":"Tab","Commands":["loop"]},{"Type":"Script","Key":"7","Commands":["tap 4 9","WAIT 0.2","TAP 80 56"]}]}]}""");
            if (e.Args.Length == 4) sample = BDuong.LayoutImport.Parse(File.ReadAllText(e.Args[3]));
            var review = new ImportReview(sample.Map) { ShowInTaskbar = false, ShowActivated = false, Left = -5000, Top = -5000, WindowStartupLocation = WindowStartupLocation.Manual };
            review.Show(); review.Rows.SelectedIndex = 1;
            review.UpdateLayout();
            GlassSmoke.CheckButtons(review);
            await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
            var panel = review;
            panel.UpdateLayout();
            var shot = new RenderTargetBitmap((int)panel.ActualWidth, (int)panel.ActualHeight, 96, 96, PixelFormats.Pbgra32);
            shot.Render(panel);
            var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(shot));
            using (var file = File.Create(Path.Combine(target, "review.png"))) encoder.Save(file);
            if (e.Args.Length == 2)
            {
                review.Simultaneous.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (sample.Map.Nodes.Count(n => n.Together && n.Key == "Mouse4") != 2) throw new Exception("Did not join both CFG points");
                review.Rows.SelectedIndex = 1;
                review.LayerOne.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (sample.Map.Nodes[1].Layer != 1) throw new Exception("Missing second layer");
                review.Rows.SelectedIndex = 4;
                review.Units.SelectedIndex = 2;
                if (review.ConvertMacro.Visibility != Visibility.Visible || sample.Map.Has("D7")) throw new Exception("Script requires confirmation");
                if (!review.ConvertSteps.IsEnabled) throw new Exception("Sequence proposal missing");
                review.ConvertSteps.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (sample.Map.Nodes.Last().Tool != "Sequence") throw new Exception("Missing confirmed sequence");
            }
            if (e.Args.Length == 4)
            {
                if (review.Compatibility.IsEnabled)
                    review.Compatibility.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                review.GroupDuplicates.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                if (sample.Map.Items.FirstOrDefault(i => sample.Map.CanPairCfgMouse(i.Id)) is { } pan)
                {
                    review.Rows.SelectedIndex = pan.Id - 1;
                    foreach (string key in new[] { "Mouse2", "Mouse1", "Mouse2" })
                    {
                        if (review.SwapMouse.Visibility != Visibility.Visible) throw new Exception("Missing mouse role choice");
                        review.SwapMouse.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                        if (!sample.Map.Fps.PairedMouse || sample.Map.FireButton != key)
                            throw new Exception("CFG mouse choice did not apply");
                        BDuong.Layout.Read(sample.Map.Export());
                    }
                    if (sample.Map.Has("WASD"))
                    {
                        if (review.QuickFps.Visibility != Visibility.Visible) throw new Exception("Missing quick FPS button");
                        review.QuickFps.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                        if (sample.Map.Aim.Camera != BDuong.CameraMode.Adaptive || sample.Map.Fps.ActivationMs != 0 ||
                            sample.Map.FireButton != "Mouse2") throw new Exception("Quick CFG optimization missing");
                        // Reopen the actual import in the same dialog used by Play FPS.
                        // Capture it separately from the generic demonstration layout.
                        var original = sample.Map.Export();
                        var fps = new CompetitiveDialog(BDuong.Layout.Read(original),20d/9)
                        { ShowInTaskbar=false, ShowActivated=false, Left=-5000, Top=-5000, WindowStartupLocation=WindowStartupLocation.Manual };
                        fps.Show();
                        await Dispatcher.Yield(DispatcherPriority.ApplicationIdle);
                        fps.TryAim.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
                        var actual = fps.Draft;
                        if (!fps.Status.Text.Contains("4 điểm") || !actual.Fps.ReserveCombat ||
                            actual.Fps.Feel!=BDuong.MouseFeel.Custom || actual.Fps.LookHz!=sample.Map.Fps.LookHz ||
                            actual.Aim!=sample.Map.Aim || actual.FireButton!=sample.Map.FireButton ||
                            Math.Abs(actual.SensitivityX-sample.Map.SensitivityX)>1e-9 ||
                            Math.Abs(actual.SensitivityY-sample.Map.SensitivityY)>1e-9 ||
                            !actual.Nodes.SequenceEqual(sample.Map.Nodes))
                            throw new InvalidDataException("FPS dialog changed the imported controls");
                        fps.UpdateLayout();
                        GlassSmoke.Capture(fps,Path.Combine(target,"competitive-cfg.png"));
                        fps.Close();
                    }
                }
                sample.Map.CheckBindings();
                if (sample.Map.Nodes.Any(n=>n.Macro!=null && n.SourceId>0))
                    throw new InvalidDataException("Imported CFG must not enable macros");
                review.UpdateLayout();
                GlassSmoke.CheckButtons(review);
                var preview = new RenderTargetBitmap((int)review.ActualWidth,(int)review.ActualHeight,96,96,PixelFormats.Pbgra32);
                preview.Render(review);
                var grouped=new PngBitmapEncoder();
                grouped.Frames.Add(BitmapFrame.Create(preview));
                using var imageFile=File.Create(Path.Combine(target,"review-grouped.png"));
                grouped.Save(imageFile);
            }
            for (int row = 0; row < review.Rows.Items.Count; row++) { review.Rows.SelectedIndex = row; review.UpdateLayout(); }
            review.Close();
            window.ExerciseTuning(target);
            window.ExerciseHistory(target);
            await window.Exercise(target);
            window.ExerciseStats(target);
            Shutdown(0);
        }
        catch (Exception ex)
        {
            if (probe || e.Args.FirstOrDefault() == "--confirm-update") { Shutdown(1); return; }
            if (smoke) File.WriteAllText(Path.Combine(e.Args[1], "error.log"), ex.ToString());
            else { CrashGuard.Open().Write("startup", ex); MessageBox.Show(ex.Message, "BDuongStacks"); }
            Shutdown(1);
        }
    }
}
