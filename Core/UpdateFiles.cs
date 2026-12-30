using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BDuong;

// Only the Windows worker owns the per-user sealed journal.
public interface IUpdateJournal
{
    void Prepare(byte[] plan);
    byte[] Read();
    byte[] ExpectedAfterConfirmation() => Read();
    void Confirm();
    bool Confirmed { get; }
    void Complete();
}

// The helper runs outside the live payload. No caller-supplied executable,
// extraction directory or command from GitHub is interpreted as an instruction.
public static class UpdateFiles
{
    static readonly StringComparer Names = StringComparer.OrdinalIgnoreCase;
    static InvalidDataException Bad() => new("Gói cập nhật thiếu tệp hoặc có đường dẫn không hợp lệ.");
    internal static string Resolve(string root, string relative)
    {
        if (relative.Length is 0 or > 240 || relative.Any(c => !char.IsAsciiLetterOrDigit(c) && !"._- +()/".Contains(c))) throw Bad();
        string path = Path.GetFullPath(root);
        foreach (var part in relative.Split('/'))
        {
            if (part.Length == 0 || part[0] is '.' or ' ' || part[^1] is '.' or ' ' ||
                part.StartsWith("unins", StringComparison.OrdinalIgnoreCase)) throw Bad();
            string stem = part.Split('.')[0].TrimEnd().ToUpperInvariant();
            if (stem is "AUX" or "NUL" or "PRN" or "CON" || stem.Length == 4 &&
                (stem.StartsWith("COM") || stem.StartsWith("LPT")) && char.IsAsciiDigit(stem[3])) throw Bad();
            path = Path.Combine(path, part);
            try
            {
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw Bad();
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }
        return path;
    }

    static Dictionary<string,string> Index(string text)
    {
        var table = new Dictionary<string,string>(Names);
        foreach (string line in text.Split(['\r','\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            if (line.Length < 67 || line[64..66] != "  " || !line[..64].All(char.IsAsciiHexDigit) ||
                !table.TryAdd(line[66..], line[..64].ToUpperInvariant()) || table.Count > 4096) throw Bad();
        }
        return table;
    }

    static string Hash(string file)
    {
        using var stream = File.OpenRead(file);
        return Convert.ToHexString(SHA256.HashData(stream));
    }

    sealed record Change(string Live, string? Staged, string? Old, string? New, string Backup);
    sealed record Entry(string File, string? Old, string? New);

    // Preflight the entire authenticated plan before changing a single file.
    // Repeating a rollback after another interruption is safe. Never replace
    // an unrelated user edit or recover from a different work directory.
    public sealed record Conflict(string File, string? Current);

    // A confirmed transaction may only discard its backups when every
    // changed file (including removals) still matches the new installation.
    public static bool MatchesConfirmed(string root, IUpdateJournal journal)
    {
        if (!journal.Confirmed) return false;
        return Matches(root,Entries(journal.ExpectedAfterConfirmation()));
    }

    static Entry[] Entries(byte[] plan)
    {
        var entries = JsonSerializer.Deserialize<Entry[]>(plan) ?? throw Bad();
        if (entries.Length > 8192) throw Bad();
        return entries;
    }

    static bool Matches(string root, Entry[] entries)
    {
        foreach (var e in entries)
        {
            string file = Resolve(root,e.File);
            if (Directory.Exists(file) || (File.Exists(file) ? Hash(file) : null) != e.New) return false;
        }
        return true;
    }

    // Never rewrite the rollback plan. Only advance expectations for files
    // in the older receipt when the new transaction started at those hashes.
    public static byte[]? FollowConfirmed(string root, IUpdateJournal older, byte[] confirmedSuccessor)
    {
        if (!older.Confirmed) return null;
        var prior = Entries(older.ExpectedAfterConfirmation());
        var next = Entries(confirmedSuccessor);
        var changes = new Dictionary<string,Entry>(Names);
        foreach (var entry in next)
            if (!changes.TryAdd(entry.File,entry)) throw Bad();
        bool overlap = false;
        for (int i=0;i<prior.Length;i++)
        {
            if (!changes.TryGetValue(prior[i].File,out var step)) continue;
            if (prior[i].New!=step.Old) return null;
            prior[i]=prior[i] with { New=step.New };
            overlap=true;
        }
        return overlap && Matches(root,next) && Matches(root,prior)
            ? JsonSerializer.SerializeToUtf8Bytes(prior) : null;
    }

    static List<Change> Plan(string root, string work, IUpdateJournal journal, List<Conflict> conflicts)
    {
        if (journal.Confirmed) throw Bad();
        var entries = JsonSerializer.Deserialize<Entry[]>(journal.Read()) ?? throw Bad();
        if (entries.Length > 8192) throw Bad();
        var seen = new HashSet<string>(Names);
        var todo = new List<Change>();
        for (int i=0;i<entries.Length;i++)
        {
            var e = entries[i];
            if (!seen.Add(e.File) || e.New == e.Old) throw Bad();
            var live = Resolve(root,e.File);
            var backup = Resolve(work,i+".bak");
            if (Directory.Exists(live)) throw Bad();
            string? current = File.Exists(live) ? Hash(live) : null;
            if (current == e.Old) continue;
            if (e.Old != null && Hash(backup) != e.Old) throw Bad();
            if (current != e.New) conflicts.Add(new(e.File,current));
            todo.Add(new(live,null,e.Old,e.New,backup));
        }
        return todo;
    }

    public static IReadOnlyList<Conflict> Inspect(string root, string work, IUpdateJournal journal)
    {
        var conflicts = new List<Conflict>();
        Plan(root,work,journal,conflicts);
        return conflicts;
    }

    // Only after explicit confirmation. Re-read the sealed plan and never
    // take a path from the UI. Keep edits outside the disposable helper.
    public static string PreserveEdits(string root, string work, IUpdateJournal journal, IReadOnlyList<Conflict> approved)
    {
        var conflicts = new List<Conflict>();
        var todo = Plan(root,work,journal,conflicts);
        if (conflicts.Count == 0 || !conflicts.SequenceEqual(approved)) throw Bad();
        var byPath = todo.ToDictionary(c=>c.Live,Names);
        string saved = Path.Combine(root,"BDuongStacks-saved-"+Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(saved);
        foreach (var conflict in conflicts)
        {
            string live = Resolve(root,conflict.File);
            var change = byPath[live];
            string copy = Resolve(saved,conflict.File);
            Directory.CreateDirectory(Path.GetDirectoryName(copy)!);
            if (conflict.Current != null && Hash(live) != conflict.Current) throw Bad();
            if (change.Old == null)
            {
                File.Move(live,copy);
                continue;
            }
            // Replace atomically, leaving either a conflict or an already
            // restored entry if interrupted. Never overwrite a later edit.
            string temp = change.Backup+"."+Guid.NewGuid().ToString("N")+".restore";
            File.Copy(change.Backup,temp);
            try
            {
                if (Hash(temp)!=change.Old) throw Bad();
                if (conflict.Current==null) File.Move(temp,live);
                else File.Replace(temp,live,copy);
            }
            finally { File.Delete(temp); }
        }
        return saved;
    }

    public static void Recover(string root, string work, IUpdateJournal journal)
    {
        if (journal.Confirmed)
        {
            if (!MatchesConfirmed(root,journal)) throw Bad();
            journal.Complete();
            return;
        }
        var conflicts = new List<Conflict>();
        var todo = Plan(root,work,journal,conflicts);
        if (conflicts.Count > 0) throw Bad();
        foreach (var change in Enumerable.Reverse(todo))
        {
            var current = File.Exists(change.Live) ? Hash(change.Live) : null;
            if (current!=change.New || !Restore(change)) throw new RecoveryException(Bad());
        }
        journal.Complete();
    }

    // Check the untouched part of the installation before the app exits.
    // The worker performs its own independent checks after handoff.
    public static bool MatchesBase(UpdateBundle bundle, string cache, string root, CancellationToken token)
    {
        if (!bundle.IsPatch) return true;
        byte[] data = UpdateBundle.Limited(Path.Combine(cache, bundle.Release.Inventory), 1024 * 1024);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(data), bundle.InventoryHash)) throw Bad();
        using var input = File.OpenRead(Path.Combine(cache, bundle.Name));
        UpdateBundle.Verify(input, bundle.PackageHash);
        using var zip = new ZipArchive(input, ZipArchiveMode.Read);
        var prefix = bundle.Release.Asset(true)[..^4] + "/";
        foreach (var (name, expected) in Index(Encoding.ASCII.GetString(data)))
        {
            token.ThrowIfCancellationRequested();
            string path = Resolve(root, name);
            if (zip.GetEntry(prefix + name) == null && (!File.Exists(path) || Hash(path) != expected)) return false;
        }
        return true;
    }

    public sealed class RecoveryException(Exception cause) : IOException("Một số tệp chưa khôi phục được. Đã giữ lại bản sao.", cause);

    static bool Restore(Change change)
    {
        // A scanner may briefly hold a replaced DLL. Continue restoring other
        // files if one cannot be recovered. Preserve every backup on failure.
        for (int attempt = 0; attempt < 6; attempt++)
        {
            try
            {
                if (change.Old == null)
                {
                    if (!File.Exists(change.Live)) return true;
                    if (Hash(change.Live) != change.New) return false;
                    File.Delete(change.Live);
                    return true;
                }
                if (File.Exists(change.Live))
                {
                    string current = Hash(change.Live);
                    if (current == change.Old) return true;
                    if (current != change.New) return false;
                }
                else if (change.New != null) return false;
                if (Hash(change.Backup) != change.Old) return false;
                string temp = change.Backup + "." + Guid.NewGuid().ToString("N") + ".restore";
                File.Copy(change.Backup, temp);
                try { File.Move(temp, change.Live, true); }
                finally { File.Delete(temp); }
                if (Hash(change.Live) == change.Old) return true;
            }
            catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
            if (attempt < 5) Thread.Sleep(60 << attempt);
        }
        return false;
    }

    public static int Apply(UpdateBundle bundle, string cache, string root, string work, Func<bool> healthy,
        IUpdateJournal? journal = null)
    {
        byte[] data = UpdateBundle.Limited(Path.Combine(cache, bundle.Release.Inventory), 1024 * 1024);
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(data), bundle.InventoryHash)) throw Bad();
        var files = Index(Encoding.ASCII.GetString(data));
        if (!files.ContainsKey("BDuongStacks.exe") || !files.ContainsKey("BDuongStacks.dll") || !files.ContainsKey("Core.dll")) throw Bad();
        using var input = File.OpenRead(Path.Combine(cache, bundle.Name));
        UpdateBundle.Verify(input, bundle.PackageHash);
        using var archive = new ZipArchive(input, ZipArchiveMode.Read);
        var prefix = bundle.Release.Asset(true)[..^4] + "/";
        var entries = new Dictionary<string,ZipArchiveEntry>(Names);
        var removed = new Dictionary<string,string>(Names);
        long size = 0;
        bool hasRemoval = false;
        foreach (var e in archive.Entries)
        {
            if (e.Length > 256L << 20 || (size += e.Length) > 768L << 20) throw Bad();
            if (e.FullName == "removed.sha256" && bundle.IsPatch && !hasRemoval)
            {
                hasRemoval = true;
                if (e.Length > 1024 * 1024) throw Bad();
                using var reader = new StreamReader(e.Open());
                removed = Index(reader.ReadToEnd());
                continue;
            }
            if (!e.FullName.StartsWith(prefix, StringComparison.Ordinal)) throw Bad();
            string name = e.FullName[prefix.Length..];
            if (!files.ContainsKey(name) || !entries.TryAdd(name, e)) throw Bad();
        }

        Directory.CreateDirectory(work);
        var plan = new List<Change>();
        // Do not remove local additions or modified obsolete files.
        foreach (var (name, old) in removed)
        {
            if (files.ContainsKey(name)) throw Bad();
            string live = Resolve(root, name);
            if (File.Exists(live) && Hash(live) == old) plan.Add(new(live, null, old, null, Path.Combine(work, plan.Count + ".bak")));
        }
        foreach (var (name, expected) in files.OrderBy(f => Names.Equals(f.Key, "BDuongStacks.exe")))
        {
            string live = Resolve(root, name);
            string? previous = File.Exists(live) ? Hash(live) : null;
            if (previous == expected) continue;
            if (!entries.TryGetValue(name, out var entry))
                throw new InvalidDataException("Thiếu hoặc sai tệp gốc. Hãy dùng gói đầy đủ để sửa.");
            string next = Path.Combine(work, plan.Count + ".new");
            using (var source = entry.Open())
            using (var output = new FileStream(next, FileMode.CreateNew, FileAccess.Write))
            {
                source.CopyTo(output);
                if (entry.Length != output.Length) throw Bad();
            }
            if (Hash(next) != expected) throw Bad();
            plan.Add(new(live, next, previous, expected, Path.Combine(work, plan.Count + ".bak")));
        }
        foreach (var change in plan)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(change.Live)!);
            if (change.Old == null) continue;
            using (File.Open(change.Live, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
            using (var source = File.OpenRead(change.Live))
            using (var copy = new FileStream(change.Backup,FileMode.CreateNew,FileAccess.Write))
            {
                source.CopyTo(copy);
                if (journal!=null) copy.Flush(true);
            }
            if (Hash(change.Backup) != change.Old) throw Bad();
        }
        journal?.Prepare(JsonSerializer.SerializeToUtf8Bytes(plan.Select(c=>
            new Entry(Path.GetRelativePath(root,c.Live).Replace('\\','/'),c.Old,c.New)).ToArray()));
        int written = 0;
        try
        {
            foreach (var change in plan)
            {
                if (change.Old != null && Hash(change.Live) != change.Old) throw Bad();
                if (change.Staged == null) File.Delete(change.Live);
                else File.Move(change.Staged, change.Live, change.Old != null);
                written++;
                if (change.New != null && Hash(change.Live) != change.New) throw Bad();
            }
            if (!healthy()) throw new IOException("Bản mới không khởi động được.");
        }
        catch (Exception failure)
        {
            bool restored = true;
            for (int i = written - 1; i >= 0; i--) restored &= Restore(plan[i]);
            if (!restored) throw new RecoveryException(failure);
            journal?.Complete();
            throw;
        }
        journal?.Confirm();
        journal?.Complete();
        return written;
    }
}
