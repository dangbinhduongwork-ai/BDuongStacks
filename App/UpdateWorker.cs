using BDuong;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace BDuongStacks;

internal static class UpdateWorker
{
    const string Exe = "BDuongStacks.exe";
    internal static readonly Version Current = typeof(App).Assembly.GetName().Version!;
    internal static string Cache(ReleaseInfo target) => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "BDuongStacks", "updates", Current.ToString(3), target.Tag);

    static Process Start(string root, params string[] args)
    {
        var start = new ProcessStartInfo(Path.Combine(root, Exe)) { UseShellExecute = false, WorkingDirectory = root };
        foreach (var arg in args) start.ArgumentList.Add(arg);
        return Process.Start(start) ?? throw new IOException("Không mở được trình cập nhật.");
    }

    static string Folder(string root, Guid id) => Path.Combine(root, ".bd-update-" + id.ToString("N"));
    static string Signal(Guid id) => @"Local\BDuongStacks-" + id.ToString("N");
    static bool RuntimeFile(string file) => Path.GetFileName(file) is Exe or "BDuongStacks.deps.json" or "BDuongStacks.runtimeconfig.json"
        || file.EndsWith(".dll", StringComparison.OrdinalIgnoreCase);

    internal static async Task Begin(ReleaseInfo target, bool full, CancellationToken token)
    {
        // Copy the local runtime, not the Android engine or user data. The helper
        // must not map a DLL that it is about to replace.
        string root = AppContext.BaseDirectory;
        var id = Guid.NewGuid();
        string folder = Folder(root, id);
        bool started = false;
        try
        {
            using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, Signal(id));
            await Task.Run(() =>
            {
                Directory.CreateDirectory(folder);
                foreach (var file in Directory.EnumerateFiles(root).Where(RuntimeFile))
                {
                    token.ThrowIfCancellationRequested();
                    File.Copy(file, Path.Combine(folder, Path.GetFileName(file)));
                }
            }, token);
            token.ThrowIfCancellationRequested();
            using var worker = Start(folder, "--apply-update", Environment.ProcessId.ToString(), id.ToString("N"), target.Version.ToString(3), full ? "full" : "patch");
            started = true;
            if (!await Task.Run(() => ready.WaitOne(TimeSpan.FromSeconds(25))))
                throw new IOException("Trình cập nhật chưa sẵn sàng. Hãy thử lại.");
        }
        finally { if (!started) Cleanup(root, id); }
    }

    static bool Probe(string root, ReleaseInfo target)
    {
        var info = FileVersionInfo.GetVersionInfo(Path.Combine(root, Exe));
        if (info.ProductMajorPart != target.Version.Major || info.ProductMinorPart != target.Version.Minor ||
            info.ProductBuildPart != target.Version.Build) return false;
        using var test = Start(root, "--update-probe");
        if (test.WaitForExit(30000)) return test.ExitCode == 0;
        // Only this off-screen probe, never the user's player or an ADB process.
        if (!test.HasExited) test.Kill();
        test.WaitForExit(5000);
        return false;
    }

    static string Confirmed(Guid id) => Signal(id) + "-confirmed";

    // Only launch the real window after the offline probe. Keep the rollback
    // copies until WPF acknowledges that the window rendered and accepts input.
    static bool OpenUpdated(string root, Guid id)
    {
        using var ready = new EventWaitHandle(false, EventResetMode.AutoReset, Confirmed(id));
        using var app = Start(root, "--confirm-update", id.ToString("N"));
        for (int i = 0; i < 400; i++)
        {
            if (ready.WaitOne(100)) return true;
            if (app.HasExited) return false;
        }
        if (ready.WaitOne(0)) return true;
        // This is the dedicated, still-disabled confirmation process.
        if (!app.HasExited) app.Kill();
        app.WaitForExit(5000);
        return false;
    }

    internal static void Confirm(Guid id)
    {
        using var ready = EventWaitHandle.OpenExisting(Confirmed(id));
        ready.Set();
    }

    internal static int Run(string[] args)
    {
        if (args is not ["--apply-update", var pid, var nonce, var version, "patch" or "full"] || !int.TryParse(pid, out int parentId)
            || !Guid.TryParseExact(nonce, "N", out var id) || !Version.TryParse(version, out var newer)
            || newer.Build < 0 || newer.Revision != -1 || newer <= Current) return 2;
        string folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        string root = Directory.GetParent(folder)!.FullName;
        if (!string.Equals(folder, Folder(root, id), StringComparison.OrdinalIgnoreCase)) return 2;
        string result = "failed";
        try
        {
            using var parent = Process.GetProcessById(parentId);
            if (!string.Equals(parent.MainModule?.FileName, Path.Combine(root, Exe), StringComparison.OrdinalIgnoreCase)) return 2;
            var target = new ReleaseInfo(newer);
            string cache = Cache(target);
            var bundle = UpdateBundle.Load(cache, target, Current);
            if (args[4] == "full") bundle = bundle.Full();
            using var guard = new FileStream(Path.Combine(root, ".bd-update.lock"), FileMode.OpenOrCreate,
                FileAccess.ReadWrite, FileShare.None, 1, FileOptions.DeleteOnClose);
            using var ready = EventWaitHandle.OpenExisting(Signal(id));
            ready.Set();
            if (!parent.WaitForExit(40000)) return 3;
            try
            {
                UpdateFiles.Apply(bundle, cache, root, Path.Combine(folder, "stage"),
                    () => Probe(root, target) && OpenUpdated(root, id));
                try { CleanupCache(cache, bundle); }
                catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
                return 0;
            }
            catch (UpdateFiles.RecoveryException)
            {
                MessageBox.Show($"Không thể khôi phục đủ tệp. Đã giữ bản sao trong {folder}. Đóng các phiên còn lại và chạy bộ cài để sửa.",
                    "BDuongStacks", MessageBoxButton.OK, MessageBoxImage.Error);
                return 4;
            }
            catch (Exception e)
            {
                result = e is InvalidDataException ? "invalid" : e is UnauthorizedAccessException ? "denied" : "failed";
            }
            using var reopened = Start(root, "--after-update", nonce, result);
            return 1;
        }
        catch (Exception) { return 2; }
    }

    static void CleanupCache(string cache, UpdateBundle bundle)
    {
        if (File.GetAttributes(cache).HasFlag(FileAttributes.ReparsePoint)) return;
        foreach (var name in new[] { bundle.Name, bundle.Release.Inventory, "SHA256SUMS.txt", "SHA256SUMS.sig" })
            File.Delete(Path.Combine(cache, name));
        if (!Directory.EnumerateFileSystemEntries(cache).Any()) Directory.Delete(cache);
    }

    internal static void RefreshInstalledVersion()
    {
        // Only the existing per-user Inno entry belonging to this exact installation.
        // Portable copies must never change the installed application's metadata.
        const string uninstall = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\{4E755BB2-93E1-45F6-B66A-F4155CF6E1A9}_is1";
        try
        {
            using var entry = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(uninstall, writable: true);
            if (entry?.GetValue("InstallLocation") is not string location ||
                !string.Equals(Path.TrimEndingDirectorySeparator(location), Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory),
                    StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(location, "unins000.exe")) ||
                entry.GetValue("DisplayVersion") is not string old || !Version.TryParse(old, out var previous) || previous >= Current) return;
            string version = Current.ToString(3);
            if (entry.GetValue("DisplayName") is string name && name == "BDuongStacks version " + old)
                entry.SetValue("DisplayName", "BDuongStacks version " + version);
            entry.SetValue("DisplayVersion", version);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Security.SecurityException) { }
    }

    internal static void Cleanup(string root, Guid id)
    {
        try
        {
            var path = Folder(root, id);
            if (!Directory.Exists(path) || File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint)) return;
            var stage = Path.Combine(path, "stage");
            if (Directory.Exists(stage))
            {
                if (File.GetAttributes(stage).HasFlag(FileAttributes.ReparsePoint)) return;
                foreach (var file in Directory.EnumerateFiles(stage))
                    if (int.TryParse(Path.GetFileNameWithoutExtension(file), out _) && Path.GetExtension(file) is ".bak" or ".new") File.Delete(file);
                Directory.Delete(stage);
            }
            foreach (var file in Directory.EnumerateFiles(path).Where(RuntimeFile)) File.Delete(file);
            Directory.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
