using BDuong;
using System.IO;
using System.Windows.Threading;

namespace BDuongStacks;

// Installed by the interactive app only. Smoke tests, update probes and the
// updater must keep failing with a non-zero exit code.
internal sealed class CrashGuard(ErrorLog log, Action release, Func<string, Task> tell)
{
    // Null in tests and tools, so they never write to the user's folder.
    internal static ErrorLog? Log { get; private set; }
    internal static ErrorLog Open() => Log ??= new(Path.Combine(Environment.GetFolderPath(
        Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "logs"), UpdateWorker.Current.ToString(3));

    bool stopping;
    internal void Attach(Dispatcher ui)
    {
        ui.UnhandledException += (_, e) =>
        {
            log.Write("ui", e.Exception);
            e.Handled = true;
            if (stopping) return;
            stopping = true;
            // Lift every finger before showing anything.
            try { release(); }
            catch (Exception ex) { log.Write("release", ex); }
            // The failing frame may be in the middle of layout. Prompt afterwards.
            ui.BeginInvoke(async () =>
            {
                try { await tell(log.Current); }
                catch (Exception ex) { log.Write("prompt", ex); }
                finally { stopping = false; }
            });
        };
    }

    internal void AttachProcess()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        { if (e.ExceptionObject is Exception ex) log.Write("process", ex); };
        TaskScheduler.UnobservedTaskException += (_, e) => log.Write("task", e.Exception);
    }
}
