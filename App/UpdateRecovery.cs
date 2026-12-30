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
    string Receipt => Path.Combine(Stage,"confirmed.bin");
    string Successor => Path.Combine(Stage,"successor.bin");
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
        WriteSealed(Marker,sealedData);
    }

    static void WriteSealed(string file, byte[] sealedData)
    {
        string temp = file+".writing";
        using (var output = new FileStream(temp,FileMode.CreateNew,FileAccess.Write,FileShare.None))
        {
            output.Write(sealedData);
            output.Flush(true);
        }
        File.Move(temp,file);
    }

    // Separate from pending.bin so a Windows sharing violation on delete
    // cannot turn a successful startup into a rollback on the next launch.
    byte[] ReceiptContext => Encoding.UTF8.GetBytes("BDuongStacks/confirmed/v1/"+Path.GetFullPath(folder).ToUpperInvariant());

    public bool Confirmed
    {
        get
        {
            try { CheckPath(Receipt); }
            catch (FileNotFoundException) { return false; }
            catch (DirectoryNotFoundException) { return false; }
            using var file = File.OpenRead(Receipt);
            if (file.Length is <=0 or >16384) throw new InvalidDataException();
            byte[] data = new byte[file.Length];
            file.ReadExactly(data);
            byte[] digest = ProtectedData.Unprotect(data,ReceiptContext,DataProtectionScope.CurrentUser);
            if (!CryptographicOperations.FixedTimeEquals(digest,SHA256.HashData(Read())))
                throw new InvalidDataException("Xác nhận không khớp giao dịch.");
            return true;
        }
    }

    public void Confirm() => ConfirmPlan();

    internal byte[] ConfirmPlan()
    {
        bool confirmed=Confirmed;
        var plan=Read();
        if (!confirmed)
            WriteSealed(Receipt,ProtectedData.Protect(SHA256.HashData(plan),ReceiptContext,DataProtectionScope.CurrentUser));
        return plan;
    }

    byte[] SuccessorContext(byte[] plan) => Encoding.UTF8.GetBytes(
        "BDuongStacks/successor/v1/"+Path.GetFullPath(folder).ToUpperInvariant()+"/"+Convert.ToHexString(SHA256.HashData(plan)));

    public byte[] ExpectedAfterConfirmation()
    {
        var plan=Read();
        try { CheckPath(Successor); }
        catch (FileNotFoundException) { return plan; }
        using var input=File.OpenRead(Successor);
        if (input.Length is <=0 or >8*1024*1024) throw new InvalidDataException();
        byte[] bytes=new byte[input.Length];
        input.ReadExactly(bytes);
        return ProtectedData.Unprotect(bytes,SuccessorContext(plan),DataProtectionScope.CurrentUser);
    }

    internal bool Advance(string root, byte[] acknowledgedPlan)
    {
        if (UpdateFiles.FollowConfirmed(root,this,acknowledgedPlan) is not { } expected) return false;
        var data=ProtectedData.Protect(expected,SuccessorContext(Read()),DataProtectionScope.CurrentUser);
        string temporary=Successor+"."+Guid.NewGuid().ToString("N");
        try
        {
            using (var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            {
                stream.Write(data);
                stream.Flush(true);
            }
            File.Move(temporary,Successor,true);
        }
        finally { File.Delete(temporary); }
        return true;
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
            try { File.Delete(Marker); File.Delete(Receipt); File.Delete(Successor); return; }
            catch (IOException) when (i<5) { Thread.Sleep(50 << i); }
        }
    }
}
