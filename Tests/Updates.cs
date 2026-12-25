using BDuong;
using System.Security.Cryptography;
using System.Text;

internal sealed class UpdateChecks : HttpMessageHandler
{
    readonly Dictionary<string, byte[]> files = [];
    bool interrupt, ignoreRange, badRange;
    long? resumed;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.RequestUri is not { Scheme: "https", Host: "github.com" or "api.github.com" } uri ||
            !uri.AbsolutePath.Contains("/dangbinhduongwork-ai/BDuongStacks/releases/")) throw new Exception("Unexpected update origin");
        if (uri.Host == "api.github.com" && request.Headers.CacheControl?.NoCache != true) throw new Exception("Stale release metadata");
        var data = files[uri.Segments[^1]];
        if (interrupt && uri.AbsolutePath.EndsWith(".zip"))
        {
            interrupt = false;
            var partial = new ByteArrayContent(data[..4]);
            partial.Headers.ContentLength = data.Length;
            return Task.FromResult(new HttpResponseMessage { Content = partial });
        }
        if (request.Headers.Range?.Ranges.Single().From is long from)
        {
            resumed = from;
            if (!ignoreRange)
            {
                var partial = new ByteArrayContent(data[(int)from..]);
                partial.Headers.ContentRange = new System.Net.Http.Headers.ContentRangeHeaderValue(
                    badRange ? from - 1 : from, data.Length - 1, data.Length);
                return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.PartialContent) { Content = partial });
            }
        }
        return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent(data) });
    }

    public static async Task Run(Action<bool, string> check)
    {
        check(!UpdatePolicy.MayCheck(UpdateMode.Auto, true) && !UpdatePolicy.MayCheck(UpdateMode.Manual, false) &&
              UpdatePolicy.MayCheck(UpdateMode.Notify, false), "idle update schedule opt-out");
        check(UpdatePolicy.MayPrefetch(UpdateMode.Auto, false, true) && !UpdatePolicy.MayPrefetch(UpdateMode.Auto, true, true) &&
              !UpdatePolicy.MayPrefetch(UpdateMode.Auto, false, false) && !UpdatePolicy.MayPrefetch(UpdateMode.Notify, false, true),
              "only download patches automatically when idle");
        check(UpdatePolicy.PlainNotes("## BDuongStacks 1.0\r\n### Đổi mới\n- **Nội dung**\u202e") == "Đổi mới\n- Nội dung" &&
            UpdatePolicy.PlainNotes(new string('x', 6000)).Length <= 1800, "bounded plain release text without direction override");
        const string metadata = """{"draft":false,"prerelease":false,"tag_name":"v0.10.0"}""";
        var current = new Version(0, 4, 0, 0);
        var feed = new UpdateChecks();
        feed.files["latest"] = Encoding.UTF8.GetBytes(metadata);
        using var client = new HttpClient(feed);
        var updates = new UpdateClient(client);
        var r = await updates.Check(current, default) ?? throw new Exception("No release");
        check(r.Version == new Version(0, 10, 0), "numeric version ordering");
        const string major="""{"draft":false,"prerelease":false,"tag_name":"v1.0.0"}""";
        check(ReleaseInfo.Newer(major,new Version(0,105,0))?.Tag=="v1.0.0","Next major after three digit minor");
        check(ReleaseInfo.Newer(major.Replace("prerelease\":false","prerelease\":true"),new Version(0,105,0))==null,
            "Public prerelease must never be offered on the stable feed");
        check(ReleaseInfo.Newer(metadata.Replace("v0.10.0","v0.105.0"),new Version(1,0,0))==null,
            "Do not offer older stable to a candidate user");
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
            string zip = Path.Combine(dir.FullName, r.Asset(true));
            feed.files[r.Asset(true)] = payload;
            feed.interrupt = true;
            await updates.DownloadTrusted(r, true, zip, null, key, default);
            check(feed.resumed == 4 && File.ReadAllBytes(zip).SequenceEqual(payload), "resume network interruption from first missing byte");
            File.Delete(zip);
            string part = zip + "." + hash + ".part";
            File.WriteAllBytes(part, payload[..3]);
            feed.ignoreRange = true;
            await updates.DownloadTrusted(r, true, zip, null, key, default);
            check(feed.resumed == 3 && File.ReadAllBytes(zip).SequenceEqual(payload), "restart on a full 200 response to Range");
            File.Delete(zip);
            feed.ignoreRange = false; feed.badRange = true;
            File.WriteAllBytes(part, payload[..4]);
            try { await updates.DownloadTrusted(r, true, zip, null, key, default); throw new Exception("accepted mismatched range"); }
            catch (InvalidDataException) { check(!File.Exists(part) && !File.Exists(zip), "invalid resume offset rejected"); }
            feed.badRange = false;
            File.WriteAllBytes(part, [0, 1, 2]);
            try { await updates.DownloadTrusted(r, true, zip, null, key, default); throw new Exception("accepted damaged prefix"); }
            catch (InvalidDataException) { check(!File.Exists(part) && !File.Exists(zip), "signed digest covers resumed prefix"); }
            feed.files[r.Patch(current)] = payload;
            feed.files[r.Inventory] = "files"u8.ToArray();
            string inventoryHash = Convert.ToHexString(SHA256.HashData(feed.files[r.Inventory]));
            byte[] patchSums = Encoding.ASCII.GetBytes($"{hash}  {r.Patch(current)}\n{inventoryHash}  {r.Inventory}\n");
            var patch = UpdateBundle.Read(r, current, patchSums, key.SignData(patchSums, HashAlgorithmName.SHA256), key);
            feed.files.Remove(r.Asset(true)); feed.files.Remove(r.Asset(false));
            feed.resumed = null; feed.interrupt = true;
            await updates.Prepare(patch, dir.FullName, null, default);
            check(feed.resumed == 4 && File.ReadAllBytes(Path.Combine(dir.FullName, patch.Name)).SequenceEqual(payload),
                "resume only the selected delta after connection loss");
            feed.files.Remove(patch.Name); feed.files.Remove(r.Inventory);
            await updates.Prepare(patch, dir.FullName, null, default);
            check(File.Exists(Path.Combine(dir.FullName, "SHA256SUMS.sig")), "verified cache ready without a second download");
            try { new ReleaseInfo(new(9, 0, 0)).VerifyManifest(sums, signature, false, key); throw new Exception("wrong release"); }
            catch (InvalidDataException) { check(true, "signature bound to version"); }
        }
        finally { dir.Delete(true); }
    }
}
