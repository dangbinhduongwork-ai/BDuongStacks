using BDuong;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

static class BundleChecks
{
    static string Digest(byte[] data) => Convert.ToHexString(SHA256.HashData(data));
    static string Line(string name, string content) => $"{Digest(Encoding.UTF8.GetBytes(content))}  {name}\n";
    static void Write(ZipArchive zip, string name, string content)
    {
        using var stream = zip.CreateEntry(name).Open();
        stream.Write(Encoding.UTF8.GetBytes(content));
    }

    public static void Run(Action<bool,string> check)
    {
        foreach (var path in new[] { "../file", "C:/skip", "/escape", "x:ads", @"dir\file", "a//b",
            "a/./b", "file.", "a /b", "aux.txt", "nul", "unins000.exe", "COM1" })
        {
            try { UpdateFiles.Resolve(Path.GetTempPath(), path); throw new Exception(path); }
            catch (InvalidDataException) { check(true, "reject unsafe update path"); }
        }
        var work = Directory.CreateTempSubdirectory("BD-bundle-");
        try
        {
            using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            var target = new ReleaseInfo(new Version(0, 28, 0));
            var from = new Version(0, 27, 1, 0);
            string cache = work.FullName;
            string root = work.CreateSubdirectory("live").FullName;
            string FileAt(string relative) => Path.Combine(root, relative);
            string archive = Path.Combine(cache, target.Patch(from));
            string table = Path.Combine(cache, target.Inventory);
            string exe = FileAt("BDuongStacks.exe");
            string dll = FileAt("Core.dll");
            string keep = FileAt("BDuongStacks.dll");
            File.WriteAllText(exe, "old"); File.WriteAllText(dll, "previous");
            File.WriteAllText(keep, "keep");
            var time = File.GetLastWriteTimeUtc(keep);
            File.WriteAllText(FileAt("user.txt"), "personal");
            File.WriteAllText(FileAt("obsolete"), "owned");
            var inventory = Line("BDuongStacks.exe","new") + Line("Core.dll","next") +
                Line("BDuongStacks.dll","keep") + Line("docs/guide.md","help");
            File.WriteAllText(table, inventory);
            string prefix = target.Asset(true)[..^4] + "/";
            using (var zip = ZipFile.Open(archive, ZipArchiveMode.Create))
            {
                Write(zip, prefix + "BDuongStacks.exe", "new");
                Write(zip, prefix + "Core.dll", "next");
                Write(zip, prefix + "docs/guide.md", "help");
                Write(zip, "removed.sha256", Line("obsolete","owned") + Line("user.txt","unrelated"));
            }
            byte[] manifest = Encoding.ASCII.GetBytes($"{Digest(File.ReadAllBytes(archive))}  {target.Patch(from)}\n" +
                $"{Digest(File.ReadAllBytes(table))}  {target.Inventory}\n");
            var signature = key.SignData(manifest, HashAlgorithmName.SHA256);
            var bundle = UpdateBundle.Read(target, from, manifest, signature, key);
            check(bundle.IsPatch && bundle.Name == "BDuongStacks-0.28.0-from-0.27.1.zip", "bind patch to two versions");
            foreach (var source in new[] { new Version(0,27,0), target.Version })
            {
                try { UpdateBundle.Read(target, source, manifest, signature, key); throw new Exception("wrong source"); }
                catch (InvalidDataException) { check(true, "no downgrade or mismatched base"); }
            }
            int Apply(bool healthy) => UpdateFiles.Apply(bundle, cache, root, work.CreateSubdirectory(Guid.NewGuid().ToString("N")).FullName, () => healthy);
            void Rejected(Action test)
            {
                try { test(); throw new Exception("unexpected commit"); }
                catch (Exception ex) when (ex is InvalidDataException or IOException)
                {
                    check(File.ReadAllText(exe) == "old" && File.ReadAllText(FileAt("obsolete")) == "owned" &&
                        !File.Exists(FileAt("docs/guide.md")), "no partial install after rejection");
                }
            }
            File.AppendAllText(table, "bad");
            Rejected(() => Apply(true));
            File.WriteAllText(table, inventory);
            check(UpdateFiles.MatchesBase(bundle, cache, root, default), "preflight skips files supplied by the patch");
            File.WriteAllText(keep,"broken");
            check(!UpdateFiles.MatchesBase(bundle, cache, root, default), "ask for repair before handoff on damaged base");
            Rejected(() => Apply(true));
            File.WriteAllText(keep,"keep");
            File.SetLastWriteTimeUtc(keep, time);
            using (File.Open(dll, FileMode.Open, FileAccess.Read, FileShare.Read)) Rejected(() => Apply(true));
            Rejected(() => Apply(false));
            check(File.ReadAllText(dll) == "previous", "startup failure rolls DLL back");
            Task? release = null;
            Rejected(() => UpdateFiles.Apply(bundle, cache, root, work.CreateSubdirectory("retry").FullName, () =>
            {
                var locked = File.Open(dll, FileMode.Open, FileAccess.Read, FileShare.Read);
                release = Task.Run(async () => { await Task.Delay(140); locked.Dispose(); });
                return false;
            }));
            release!.GetAwaiter().GetResult();
            check(File.ReadAllText(dll) == "previous", "retry interrupted rollback after transient file lock");
            string broken = work.CreateSubdirectory("incomplete").FullName;
            try
            {
                UpdateFiles.Apply(bundle, cache, root, broken, () =>
                {
                    string corrupt = Directory.GetFiles(broken, "*.bak").Single(path => File.ReadAllText(path) == "previous");
                    File.WriteAllText(corrupt, "damage");
                    return false;
                });
                throw new Exception("accepted incomplete recovery");
            }
            catch (UpdateFiles.RecoveryException)
            {
                check(File.ReadAllText(dll) == "next" && File.ReadAllText(exe) == "old" &&
                    Directory.GetFiles(broken, "*.bak").Length >= 3 && File.Exists(FileAt("obsolete")),
                    "never install a corrupt backup or discard surviving copies");
                File.WriteAllText(dll,"previous");
            }
            using (File.Open(keep, FileMode.Open, FileAccess.Read, FileShare.Read))
                check(Apply(true) == 4 && File.ReadAllText(exe) == "new" && File.ReadAllText(dll) == "next" &&
                    File.ReadAllText(FileAt("docs/guide.md")) == "help" && !File.Exists(FileAt("obsolete")) &&
                    File.ReadAllText(FileAt("user.txt")) == "personal" && File.GetLastWriteTimeUtc(keep) == time,
                    "upgrade skips held DLL and preserves local data");
            File.AppendAllText(archive, "bad");
            try { Apply(true); throw new Exception("tampered package"); }
            catch (InvalidDataException) { check(true, "revalidate archive after handoff"); }
        }
        finally { work.Delete(true); }
    }
}
