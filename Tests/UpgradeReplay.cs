using System.Diagnostics;
using System.IO.Compression;
using System.Security.Cryptography;
using BDuong;

static class UpgradeReplay
{
    static void Require(bool ok, string why)
    {
        if (!ok) throw new Exception("Update replay · " + why);
    }

    internal static async Task Run(string sourceDir, string targetDir, string dist, Version from, Version to, bool online)
    {
        var target = new ReleaseInfo(to);
        var area = Directory.CreateTempSubdirectory("BDuong-upgrade-");
        try
        {
            var root = area.CreateSubdirectory("live").FullName;
            foreach (var file in Directory.EnumerateFiles(sourceDir, "*", SearchOption.AllDirectories))
            {
                var dest = Path.Combine(root, Path.GetRelativePath(sourceDir, file));
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                File.Copy(file, dest);
            }
            string user = Path.Combine(root, "local-user-data.txt");
            File.WriteAllText(user, "untouched");
            string cache = dist;
            if (online)
            {
                using var web = new HttpClient();
                using var deadline = new CancellationTokenSource(TimeSpan.FromMinutes(3));
                var client = new UpdateClient(web);
                var plan = await client.Select(target, from, deadline.Token);
                Require(plan.IsPatch, "missing direct patch");
                cache = area.CreateSubdirectory("downloads").FullName;
                await client.Prepare(plan, cache, null, deadline.Token);
                Require(!File.Exists(Path.Combine(cache, target.Asset(true))) && !File.Exists(Path.Combine(cache, target.Asset(false))), "full download");
            }
            var bundle = UpdateBundle.Load(cache, target, from);
            Require(bundle.IsPatch, "wrong asset");
            var archive = Path.Combine(cache, bundle.Name);
            var complete = Directory.GetFiles(targetDir, "*", SearchOption.AllDirectories);
            string Hash(string path)
            {
                using var file = File.OpenRead(path);
                return Convert.ToHexString(SHA256.HashData(file));
            }
            var changed = complete.Where(f =>
            {
                string old = Path.Combine(root, Path.GetRelativePath(targetDir, f));
                return !File.Exists(old) || Hash(old) != Hash(f);
            }).Select(f => Path.GetRelativePath(targetDir, f).Replace('\\','/')).ToHashSet(StringComparer.Ordinal);
            using (var zip = ZipFile.OpenRead(archive))
            {
                var names = zip.Entries.Where(e => e.FullName != "removed.sha256")
                    .Select(e => e.FullName[(e.FullName.IndexOf('/') + 1)..]).ToArray();
                if (changed.Count != names.Length || !changed.SetEquals(names))
                {
                    // Keep local paths out of test logs. Compare these short IDs
                    // with hashes of the relative names in the signed inventory.
                    static string Id(string name) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(name)))[..12];
                    string Sample(IEnumerable<string> values) => string.Join(",", values.Take(8).Select(Id));
                    throw new Exception($"Update replay {from} → {to} expected {changed.Count}, patch {names.Length}, " +
                        $"missing [{Sample(changed.Except(names))}], extra [{Sample(names.Except(changed))}], " +
                        $"duplicates {names.Length - names.Distinct(StringComparer.Ordinal).Count()}");
                }
            }
            bool StartProbe()
            {
                using var p = Process.Start(new ProcessStartInfo(Path.Combine(root,"BDuongStacks.exe"), "--update-probe")
                    { WorkingDirectory = root, UseShellExecute = false, CreateNoWindow = true })!;
                if (p.WaitForExit(30000)) return p.ExitCode == 0;
                if (!p.HasExited) p.Kill();
                return false;
            }
            if (!online)
            {
                bool rejected = false;
                try { UpdateFiles.Apply(bundle, cache, root, Path.Combine(area.FullName, "failed"), () => false); }
                catch (IOException e) when (e is not UpdateFiles.RecoveryException) { rejected = true; }
                Require(rejected, "boot failure must roll back");
                foreach (string original in Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories))
                    Require(Hash(original) == Hash(Path.Combine(root, Path.GetRelativePath(sourceDir, original))), "failed to restore");
                Require(Directory.GetFiles(root, "*", SearchOption.AllDirectories).Length ==
                    Directory.GetFiles(sourceDir, "*", SearchOption.AllDirectories).Length + 1, "orphaned file");
                Console.WriteLine($"PASS · restored {from} after simulated startup failure");
            }
            int count = UpdateFiles.Apply(bundle, cache, root, Path.Combine(area.FullName, "stage"), StartProbe);
            Require(File.ReadAllText(user) == "untouched", "lost local file");
            foreach (string f in complete)
                Require(Hash(f) == Hash(Path.Combine(root, Path.GetRelativePath(targetDir, f))), "mismatch against full ZIP");
            Console.WriteLine($"PASS · {from} -> {to} · {count} changes · {complete.Length} matching files · {new FileInfo(archive).Length} bytes · boot ok · online {online}");
        }
        finally { area.Delete(true); }
    }
}
