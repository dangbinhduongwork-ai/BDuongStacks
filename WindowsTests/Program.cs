using BDuong;
using BDuongStacks;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

// Never accept a path or a command to execute. Both processes use only a
// fresh fixture in the current user's temp directory.
static void Require(bool ok)
{
    if (!ok) throw new InvalidOperationException("Unexpected recovery state");
}
static string Digest(string text) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
static string Scratch(string id) => Path.Combine(Path.GetTempPath(),"BD-check-"+Guid.ParseExact(id,"N").ToString("N"));
static void Interrupt(string id, bool real, bool lockOnSuccess = false)
{
    string folder = Scratch(id);
    if (Directory.Exists(folder)) throw new IOException();
    var test = Directory.CreateDirectory(folder);
    string root = test.CreateSubdirectory("live").FullName;
    string helper = Directory.CreateDirectory(Path.Combine(root,".bd-update-"+id)).FullName;
    File.WriteAllText(Path.Combine(helper,"Core.dll"),"fixture");
    File.WriteAllText(Path.Combine(root,"obsolete"),"retire");
    File.WriteAllText(Path.Combine(root,"personal.txt"),"keep");
    File.WriteAllText(Path.Combine(root,"BDuongStacks.exe"),"old");
    File.WriteAllText(Path.Combine(root,"Core.dll"),"previous");
    File.WriteAllText(Path.Combine(root,"BDuongStacks.dll"),"common");
    if (real)
    {
        var source = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,"../../BDuongStacks/release"));
        foreach (var original in Directory.EnumerateFiles(source,"*",SearchOption.AllDirectories))
        {
            var dest = Path.Combine(root,Path.GetRelativePath(source,original));
            Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
            File.Copy(original,dest,true);
        }
        foreach (var file in Directory.EnumerateFiles(source))
            File.Copy(file,Path.Combine(helper,Path.GetFileName(file)),true);
    }
    var target = new ReleaseInfo(new(1,2,0));
    var from = new Version(1,1,0);
    string archive = Path.Combine(folder,target.Patch(from));
    string inventory = Path.Combine(folder,target.Inventory);
    string manifest = "";
    using (var zip = ZipFile.Open(archive,ZipArchiveMode.Create))
    {
        foreach (var (name,value) in new[] { ("BDuongStacks.exe","updated"),("Core.dll","next"),
                     ("BDuongStacks.dll","common"), ("docs/new.md","added") })
        {
            manifest += $"{Digest(value)}  {name}\n";
            using var entry = zip.CreateEntry(target.Asset(true)[..^4]+"/"+name).Open();
            entry.Write(Encoding.UTF8.GetBytes(value));
        }
        using var removed = zip.CreateEntry("removed.sha256").Open();
        removed.Write(Encoding.UTF8.GetBytes($"{Digest("retire")}  obsolete\n"));
    }
    File.WriteAllText(inventory,manifest);
    // The fixture starts at the file-application boundary. Signature and
    // manifest selection have their own checks in Tests/BundleChecks.
    var bundle = new UpdateBundle(target,from,target.Patch(from),SHA256.HashData(File.ReadAllBytes(archive)),
        SHA256.HashData(File.ReadAllBytes(inventory)),[],[]);
    var journal = new UpdateRecovery(helper);
    if (lockOnSuccess)
    {
        string marker = Path.Combine(journal.Stage,"pending.bin");
        string receipt = Path.Combine(journal.Stage,"confirmed.bin");
        FileStream? hold = null;
        try
        {
            UpdateFiles.Apply(bundle,folder,root,journal.Stage,() =>
            {
                hold=File.Open(marker,FileMode.Open,FileAccess.Read,FileShare.Read);
                // Simulate WPF acknowledgement, including a pre-receipt source worker.
                new UpdateRecovery(helper).Confirm();
                return true;
            },journal);
            throw new Exception("Expected sharing violation");
        }
        catch (IOException e) when ((e.HResult & 65535)==32) { }
        finally { hold?.Dispose(); }
        var reopened=new UpdateRecovery(helper);
        Require(reopened.Pending && UpdateFiles.MatchesConfirmed(root,reopened));
        var saved=File.ReadAllBytes(receipt);
        File.WriteAllText(receipt,"broken");
        try { UpdateFiles.Recover(root,journal.Stage,reopened); throw new Exception("Damaged receipt accepted"); }
        catch (CryptographicException) { }
        File.WriteAllBytes(receipt,saved);
        var module=Path.Combine(root,"Core.dll");
        File.WriteAllText(module,"edited");
        Require(!UpdateFiles.MatchesConfirmed(root,reopened));
        try { UpdateFiles.Recover(root,journal.Stage,reopened); throw new Exception("Changed file accepted"); }
        catch (InvalidDataException) { }
        Require(File.ReadAllText(module)=="edited" && reopened.Pending);
        byte[] Next(string from,string to) => System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(new[]{
            new { File="Core.dll", Old=Digest(from), New=Digest(to) }
        });
        Require(!reopened.Advance(root,Next("next","third")));
        File.WriteAllText(module,"third");
        Require(!reopened.Advance(root,Next("changed","third")));
        using (File.Open(marker,FileMode.Open,FileAccess.Read,FileShare.Read))
        {
            Require(reopened.Advance(root,Next("next","third")));
            Require(UpdateFiles.MatchesConfirmed(root,new UpdateRecovery(helper)));
            File.WriteAllText(module,"fourth");
            Require(reopened.Advance(root,Next("third","fourth")));
        }
        File.WriteAllText(Path.Combine(root,"obsolete"),"personal");
        Require(!UpdateFiles.MatchesConfirmed(root,reopened));
        File.Delete(Path.Combine(root,"obsolete"));
        var successor=Path.Combine(journal.Stage,"successor.bin");
        var evidence=File.ReadAllBytes(successor);
        File.WriteAllText(successor,"broken");
        try { UpdateFiles.Recover(root,journal.Stage,reopened); throw new Exception("Damaged successor accepted"); }
        catch (CryptographicException) { }
        File.WriteAllBytes(successor,evidence);
        UpdateFiles.Recover(root,journal.Stage,reopened);
        Require(!reopened.Pending && !File.Exists(receipt) && !File.Exists(successor) && File.ReadAllText(module)=="fourth" &&
            File.ReadAllText(Path.Combine(root,"BDuongStacks.exe"))=="updated" && !File.Exists(Path.Combine(root,"obsolete")));
        Console.WriteLine("PASS · two confirmed successors while delete-locked, broken chain and user edit retained");
        Console.WriteLine("PASS · locked pending.bin after WPF confirmation, corrupt receipt and later edits never roll back");
        return;
    }
    UpdateFiles.Apply(bundle,folder,root,journal.Stage,() =>
    {
        Environment.Exit(93); // no catch/finally, before startup is confirmed
        return false;
    },journal);
}
if (args is ["--fixture",var child,var mode]) { Interrupt(child,mode=="app"); return; }
bool realApp = args is ["--boot"];
if (!realApp && args.Length!=0) throw new ArgumentException();
if (!realApp)
{
    var id=Guid.NewGuid().ToString("N");
    try { Interrupt(id,false,true); }
    finally { if (Directory.Exists(Scratch(id))) Directory.Delete(Scratch(id),true); }
}
string nonce = Guid.NewGuid().ToString("N");
string area = Scratch(nonce);
try
{
    var start = new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory,"WindowsTests.exe"))
        { UseShellExecute=false, CreateNoWindow=true, ArgumentList={"--fixture",nonce,realApp?"app":"tiny"} };
    using var process = Process.Start(start)!;
    Require(process.WaitForExit(60000) && process.ExitCode==93);
    string root = Path.Combine(area,"live");
    string helper = Path.Combine(root,".bd-update-"+nonce);
    var journal = new UpdateRecovery(helper);
    string FileAt(string name) => Path.Combine(root,name);
    void Restore() => UpdateFiles.Recover(root,journal.Stage,journal);
    void Rejected()
    {
        try { Restore(); throw new Exception("Unverified recovery accepted"); }
        catch (Exception error) when (error is InvalidDataException or IOException or CryptographicException)
        {
            Require(journal.Pending && File.ReadAllText(FileAt("BDuongStacks.exe"))=="updated" &&
                !File.Exists(FileAt("obsolete")) && File.Exists(FileAt("docs/new.md")));
        }
    }
    Require(journal.Pending && File.ReadAllText(FileAt("Core.dll"))=="next");
    if (realApp)
    {
        Restore();
        foreach (string name in new[]{"BDuongStacks.exe","BDuongStacks.dll","Core.dll"})
            Require(File.ReadAllBytes(FileAt(name)).SequenceEqual(File.ReadAllBytes(Path.Combine(helper,name))));
        using var app = Process.Start(new ProcessStartInfo(FileAt("BDuongStacks.exe"),"--update-probe")
            { WorkingDirectory=root,UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden })!;
        if (!app.WaitForExit(40000)) { app.Kill(); app.WaitForExit(); throw new TimeoutException(); }
        Require(app.ExitCode==0 && !journal.Pending);
        Console.WriteLine("PASS · interrupted Windows update restored executable, both DLLs and WPF startup");
        return;
    }
    var marker = Path.Combine(journal.Stage,"pending.bin");
    var bytes = File.ReadAllBytes(marker);
    File.WriteAllText(marker,"damaged");
    Rejected();
    File.WriteAllBytes(marker,bytes);
    var extra = Path.Combine(helper,"extra.dll");
    File.WriteAllText(extra,"change");
    Rejected();
    File.Delete(extra);
    var backup = Directory.GetFiles(journal.Stage,"*.bak").Single(p=>File.ReadAllText(p)=="previous");
    File.WriteAllText(backup,"damaged");
    Rejected();
    File.WriteAllText(backup,"previous");
    var added = FileAt("docs/new.md");
    File.WriteAllText(added,"my notes");
    var edits = UpdateFiles.Inspect(root,journal.Stage,journal);
    Require(edits.Single().File=="docs/new.md");
    for (int i=0;i<3;i++)
    {
        Require(UpdateFiles.Inspect(root,journal.Stage,journal).SequenceEqual(edits));
        Rejected();
    }
    using (File.Open(added,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
    {
        try { UpdateFiles.Inspect(root,journal.Stage,journal); throw new Exception("Locked file accepted"); }
        catch (IOException) { Require(journal.Pending); }
    }
    File.WriteAllText(FileAt("Core.dll"),"user edit");
    Rejected();
    try { UpdateFiles.PreserveEdits(root,journal.Stage,journal,edits); throw new Exception("Stale consent"); }
    catch (InvalidDataException) { Require(File.ReadAllText(added)=="my notes"); }
    Require(File.ReadAllText(FileAt("Core.dll"))=="user edit");
    edits = UpdateFiles.Inspect(root,journal.Stage,journal);
    var saved = UpdateFiles.PreserveEdits(root,journal.Stage,journal,edits);
    Require(File.ReadAllText(Path.Combine(saved,"Core.dll"))=="user edit" &&
        File.ReadAllText(Path.Combine(saved,"docs/new.md"))=="my notes");
    Require(journal.Pending && UpdateFiles.Inspect(root,journal.Stage,journal).Count==0);
    // A second stop may leave some entries already restored.
    Restore();
    Require(!journal.Pending && File.ReadAllText(FileAt("Core.dll"))=="previous" &&
        File.ReadAllText(FileAt("BDuongStacks.exe"))=="old" && File.ReadAllText(FileAt("personal.txt"))=="keep" &&
        File.ReadAllText(FileAt("obsolete"))=="retire" && !File.Exists(FileAt("docs/new.md")));
    Console.WriteLine("PASS · Windows interrupted worker, sealed journal, damaged backups, user edits and resumed rollback");
}
finally
{
    if (Directory.Exists(area) && Path.GetDirectoryName(area)==Path.TrimEndingDirectorySeparator(Path.GetTempPath()) &&
        !File.GetAttributes(area).HasFlag(FileAttributes.ReparsePoint)) Directory.Delete(area,true);
}
