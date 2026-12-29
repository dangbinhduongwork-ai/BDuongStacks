using BDuong;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BDuongStacks;

// The journal is local to one installation, attempt and Windows user. It
// contains relative names and digests only. No actions come from a release.
internal sealed class UpdateRecovery(string folder) : IUpdateJournal
{
    internal string Stage => Path.Combine(folder,"stage");
    string Marker => Path.Combine(Stage,"pending.bin");
    internal bool Pending => File.Exists(Marker);
    byte[] Context => Encoding.UTF8.GetBytes("BDuongStacks/rollback/v1/"+Path.GetFullPath(folder).ToUpperInvariant());
    sealed record Record(byte[] Plan, string Runtime);

    static void CheckPath(string path)
    {
        if (File.GetAttributes(path).HasFlag(FileAttributes.ReparsePoint))
            throw new InvalidDataException("Đường dẫn phục hồi không hợp lệ.");
    }

    // Bind the exact set of runtime files and reject added DLLs before
    // launching a helper left by a previous invocation.
    string Fingerprint()
    {
        CheckPath(folder);
        CheckPath(Stage);
        if (Directory.EnumerateDirectories(folder).Any(d=>!StringComparer.OrdinalIgnoreCase.Equals(d,Stage)))
            throw new InvalidDataException("Thư mục hỗ trợ đã thay đổi.");
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in Directory.EnumerateFiles(folder).Order(StringComparer.Ordinal))
        {
            CheckPath(file);
            using var input = File.OpenRead(file);
            hash.AppendData(Encoding.UTF8.GetBytes(Path.GetFileName(file)+"\0"));
            hash.AppendData(SHA256.HashData(input));
        }
        return Convert.ToHexString(hash.GetHashAndReset());
    }

    public void Prepare(byte[] plan)
    {
        var plain = JsonSerializer.SerializeToUtf8Bytes(new Record(plan,Fingerprint()));
        var sealedData = ProtectedData.Protect(plain,Context,DataProtectionScope.CurrentUser);
        if (sealedData.Length > 8*1024*1024) throw new InvalidDataException("Kế hoạch phục hồi quá lớn.");
        string temp = Marker+".writing";
        using (var output = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            output.Write(sealedData);
            output.Flush(true);
        }
        File.Move(temp,Marker);
    }

    public byte[] Read()
    {
        CheckPath(folder);
        CheckPath(Stage);
        CheckPath(Marker);
        using var input = File.OpenRead(Marker);
        if (input.Length is <=0 or > 8*1024*1024) throw new InvalidDataException();
        byte[] data = new byte[input.Length];
        input.ReadExactly(data);
        var record = JsonSerializer.Deserialize<Record>(
            ProtectedData.Unprotect(data,Context,DataProtectionScope.CurrentUser));
        if (record == null || record.Runtime!=Fingerprint())
            throw new InvalidDataException("Trình phục hồi đã thay đổi.");
        return record.Plan;
    }

    public void Complete()
    {
        for (int i=0;;i++)
        {
            try { File.Delete(Marker); return; }
            catch (IOException) when (i<5) { Thread.Sleep(50 << i); }
        }
    }
}
