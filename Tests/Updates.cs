using BDuong;
using System.Security.Cryptography;
using System.Text;

internal sealed class UpdateChecks : HttpMessageHandler
{
    readonly Dictionary<string, byte[]> files = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri is not { Scheme: "https", Host: "github.com" or "api.github.com" } uri ||
            !uri.AbsolutePath.Contains("/dangbinhduongwork-ai/BDuongStacks/releases/")) throw new Exception("Unexpected update origin");
        if (uri.Host == "api.github.com" && request.Headers.CacheControl?.NoCache != true) throw new Exception("Stale release metadata");
        return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(files[uri.Segments[^1]]) });
    }

    public static async Task Run(Action<bool, string> check)
    {
        const string metadata = """{"draft":false,"prerelease":false,"tag_name":"v0.10.0"}""";
        var current = new Version(0, 4, 0, 0);
        var feed = new UpdateChecks();
        feed.files["latest"] = Encoding.UTF8.GetBytes(metadata);
        using var client = new HttpClient(feed);
        var updates = new UpdateClient(client);
        var r = await updates.Check(current, default) ?? throw new Exception("No release");
        check(r.Version == new Version(0, 10, 0), "numeric version ordering");
        check(ReleaseInfo.Newer(metadata, new Version(0, 10, 0, 1)) == null && ReleaseInfo.Newer(metadata, new Version(1, 0, 0)) == null, "no reinstall or downgrade");
        check(ReleaseInfo.Newer(metadata.Replace("false", "true"), current) == null, "ignore unpublished versions");
        try { ReleaseInfo.Newer(metadata.Replace("v0.10.0", "../x"), current); throw new Exception("bad tag"); }
        catch (InvalidDataException) { check(true, "reject malformed tag"); }
        using var key = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        byte[] payload = "test payload"u8.ToArray();
        string hash = Convert.ToHexString(SHA256.HashData(payload));
        byte[] sums = Encoding.ASCII.GetBytes($"{hash}  {r.Asset(false)}\r\n{hash}  {r.Asset(true)}\r\n");
        byte[] signature = key.SignData(sums, HashAlgorithmName.SHA256);
        feed.files["SHA256SUMS.txt"] = sums;
        feed.files["SHA256SUMS.sig"] = signature;
        var dir = Directory.CreateTempSubdirectory("BDuong-update-");
        try
        {
            foreach (bool portable in new[] { false, true })
            {
                string target = Path.Combine(dir.FullName, r.Asset(portable));
                feed.files[r.Asset(portable)] = payload;
                try { await updates.Download(r, portable, target, null, default); throw new Exception("accepted unknown key"); }
                catch (InvalidDataException) { check(!File.Exists(target), "unknown publisher rejected"); }
                await updates.DownloadTrusted(r, portable, target, null, key, default);
                check(File.ReadAllBytes(target).SequenceEqual(payload), "signed package");
                File.Delete(target);
                feed.files[r.Asset(portable)] = [0, 1, 2];
                try { await updates.DownloadTrusted(r, portable, target, null, key, default); throw new Exception("accepted corrupted bytes"); }
                catch (InvalidDataException) { check(!dir.EnumerateFiles().Any(), "hash and partial cleanup"); }
            }
            try { new ReleaseInfo(new(9, 0, 0)).VerifyManifest(sums, signature, false, key); throw new Exception("wrong release"); }
            catch (InvalidDataException) { check(true, "signature bound to version"); }
        }
        finally { dir.Delete(true); }
    }
}
