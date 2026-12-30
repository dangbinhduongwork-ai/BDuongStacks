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

    const string Prefix = ".bd-update-";
    static string Folder(string root, Guid id) => Path.Combine(root, Prefix + id.ToString("N"));
    static bool Helper(string path, out Guid id)
    {
        id = default;
        string name = Path.GetFileName(path);
        return name.StartsWith(Prefix,StringComparison.Ordinal) && Guid.TryParseExact(name[Prefix.Length..],"N",out id);
    }

    static FileStream Guard(string root) => new(Path.Combine(root,".bd-update.lock"),FileMode.OpenOrCreate,
        FileAccess.ReadWrite,FileShare.None,1,FileOptions.DeleteOnClose);

    static bool ReadyToRecover(string root, UpdateRecovery journal)
    {
        while (true)
        {
            try
            {
                var edits = UpdateFiles.Inspect(root,journal.Stage,journal);
                if (edits.Count == 0) return true;
                var files = string.Join("\n",edits.Take(5).Select(e=>e.File));
                if (MessageBox.Show($"Có {edits.Count} tệp đã đổi hoặc bị thiếu sau khi cập nhật gián đoạn.\n{files}\n\n"+
                    "Lưu riêng các tệp đã sửa trong thư mục BDuongStacks-saved bên cạnh ứng dụng rồi khôi phục bản cũ? "+
                    "Chọn Không để dừng và giữ nguyên dữ liệu.",
                    "Cần sửa bản cài",MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)!=MessageBoxResult.Yes)
                    return false;
                string saved = UpdateFiles.PreserveEdits(root,journal.Stage,journal,edits);
                MessageBox.Show($"Đã xử lý xung đột. Thư mục lưu tệp riêng\n{saved}","BDuongStacks");
                return UpdateFiles.Inspect(root,journal.Stage,journal).Count==0;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or InvalidDataException)
            {
                if (MessageBox.Show("Chưa thể khôi phục. Đóng ứng dụng đang dùng tệp rồi nhấn OK để thử lại. "+
                    "Nếu vẫn lỗi, nhấn Hủy và dùng gói ZIP đã xác minh trong thư mục mới. "+
                    "Các bản sao được giữ lại.\n"+e.Message,"Cần sửa bản cài",MessageBoxButton.OKCancel,
                    MessageBoxImage.Warning,MessageBoxResult.Cancel)!=MessageBoxResult.OK) return false;
            }
        }
    }

    // Invoked on a normal launch only. The worker must run outside the live
    // folder so that Windows releases the old DLLs before restoration.
    internal static int? Resume()
    {
        string current = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        try
        {
            if (Helper(current,out Guid id))
            {
                var journal = new UpdateRecovery(current);
                if (!journal.Pending) return 2;
                string root = Directory.GetParent(current)!.FullName;
                using var guard = Guard(root);
                if (journal.Confirmed)
                {
                    UpdateFiles.Recover(root,journal.Stage,journal);
                    return 0;
                }
                if (!ReadyToRecover(root,journal)) return 4;
                UpdateFiles.Recover(root,journal.Stage,journal);
                using var app = Start(root,"--after-update",id.ToString("N"),"recovered");
                return 0;
            }
            foreach (var folder in Directory.EnumerateDirectories(current,Prefix+"*"))
            {
                if (!Helper(folder,out var ticket)) continue;
                var journal = new UpdateRecovery(folder);
                if (!journal.Pending) continue;
                using (Guard(current))
                {
                    try
                    {
                        if (journal.Confirmed)
                        {
                            if (!UpdateFiles.MatchesConfirmed(current,journal))
                            {
                                MessageBox.Show("Bản cập nhật đã chạy nhưng một số tệp đã thay đổi. Đã giữ bản sao và không tự hoàn tác. Nếu thiếu tệp, dùng Setup để sửa.",
                                    "BDuongStacks",MessageBoxButton.OK,MessageBoxImage.Warning);
                                continue;
                            }
                            try { journal.Complete(); Cleanup(current,ticket); }
                            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { /* retry cleanup next launch */ }
                            continue;
                        }
                        _ = journal.Read();
                    }
                    catch (Exception error) when (error is InvalidDataException or System.Security.Cryptography.CryptographicException
                        or System.Text.Json.JsonException)
                    {
                        // A stale or damaged journal must never run a helper,
                        // or block a repaired installation on every startup.
                        MessageBox.Show("Không xác minh được bản sao cũ. Đã bỏ qua phục hồi tự động. Nếu ứng dụng thiếu tệp, hãy dùng Setup để sửa.",
                            "BDuongStacks",MessageBoxButton.OK,MessageBoxImage.Warning);
                        continue;
                    }
                    if (!ReadyToRecover(current,journal)) return 4;
                }
                using var worker = Start(folder,"--recover-update",Environment.ProcessId.ToString());
                return 0;
            }
            return null;
        }
        catch (Exception)
        {
            MessageBox.Show("Cập nhật chưa hoàn tất. Đóng các phiên khác và mở lại. Nếu vẫn lỗi, dùng Setup để sửa. Các bản sao được giữ lại.",
                "BDuongStacks",MessageBoxButton.OK,MessageBoxImage.Warning);
            return 4;
        }
    }

    internal static int WaitAndResume(string parentId)
    {
        string folder = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory);
        if (!Helper(folder,out _) || !int.TryParse(parentId,out int pid)) return 2;
        try
        {
            using var parent = Process.GetProcessById(pid);
            if (!parent.HasExited && (!string.Equals(parent.MainModule?.FileName,Path.Combine(Directory.GetParent(folder)!.FullName,Exe),
                StringComparison.OrdinalIgnoreCase) || !parent.WaitForExit(40000))) return 3;
        }
        catch (ArgumentException) { } // The launcher already exited.
        catch (InvalidOperationException) { }
        catch (System.ComponentModel.Win32Exception)
        {
            // The parent can finish between HasExited and MainModule.
            try { using var remaining = Process.GetProcessById(pid); if (!remaining.HasExited) return 3; }
            catch (ArgumentException) { }
        }
        return Resume() ?? 2;
    }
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

    internal static byte[]? Confirm(Guid id)
    {
        using var ready = EventWaitHandle.OpenExisting(Confirmed(id));
        // The source worker may predate receipts. Record success from the
        // new WPF window before signalling it. Older workers had no journal.
        var journal = new UpdateRecovery(Folder(AppContext.BaseDirectory,id));
        var plan=journal.Pending ? journal.ConfirmPlan() : null;
        ready.Set();
        return plan;
    }

    internal static void FinishConfirmed(string root, Guid ticket, byte[]? plan)
    {
        Cleanup(root,ticket);
        if (plan==null) return;
        // A slow source worker may still be clearing its own journal.
        FileStream WaitForWorker()
        {
            for(int i=0;;i++)
            {
                try { return Guard(root); }
                catch(IOException) when (i<20) { Thread.Sleep(250); }
            }
        }
        try
        {
            using var guard=WaitForWorker();
            foreach (var folder in Directory.EnumerateDirectories(root,Prefix+"*"))
            {
                if (!Helper(folder,out var id) || id==ticket) continue;
                var older=new UpdateRecovery(folder);
                try
                {
                    if (!older.Pending || !older.Advance(root,plan)) continue;
                    older.Complete();
                    Cleanup(root,id);
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException or InvalidDataException
                    or System.Security.Cryptography.CryptographicException or System.Text.Json.JsonException)
                { /* Leave backups for normal recovery on next launch. */ }
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException) { }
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
            using var guard = Guard(root);
            using var ready = EventWaitHandle.OpenExisting(Signal(id));
            ready.Set();
            if (!parent.WaitForExit(40000)) return 3;
            bool confirmed = false;
            try
            {
                var journal = new UpdateRecovery(folder);
                UpdateFiles.Apply(bundle, cache, root, journal.Stage,
                    () => confirmed = Probe(root, target) && OpenUpdated(root, id), journal);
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
                if (confirmed)
                {
                    MessageBox.Show("Bản mới đã chạy. Ứng dụng sẽ thử dọn bản sao phục hồi khi mở lại.",
                        "BDuongStacks",MessageBoxButton.OK,MessageBoxImage.Warning);
                    return 4;
                }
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
            if (new UpdateRecovery(path).Pending) return;
            if (Directory.Exists(stage))
            {
                if (File.GetAttributes(stage).HasFlag(FileAttributes.ReparsePoint)) return;
                foreach (var file in Directory.EnumerateFiles(stage))
                    if (Path.GetFileName(file) is "confirmed.bin" or "confirmed.bin.writing" or "successor.bin" ||
                        int.TryParse(Path.GetFileNameWithoutExtension(file), out _) && Path.GetExtension(file) is ".bak" or ".new") File.Delete(file);
                Directory.Delete(stage);
            }
            foreach (var file in Directory.EnumerateFiles(path).Where(RuntimeFile)) File.Delete(file);
            Directory.Delete(path);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
}
