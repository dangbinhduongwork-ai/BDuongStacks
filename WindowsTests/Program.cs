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
static void Interrupt(string id, bool real)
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
    UpdateFiles.Apply(bundle,folder,root,journal.Stage,() =>
    {
        Environment.Exit(93); // no catch/finally, before startup is confirmed
        return false;
    },journal);
}
if (args is ["--fixture",var child,var mode]) { Interrupt(child,mode=="app"); return; }
bool realApp = args is ["--boot"];
if (!realApp && args.Length!=0) throw new ArgumentException();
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
    File.WriteAllText(FileAt("Core.dll"),"user edit");
    Rejected();
    Require(File.ReadAllText(FileAt("Core.dll"))=="user edit");
    // A second stop may leave some entries already restored.
    File.WriteAllText(FileAt("Core.dll"),"previous");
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
