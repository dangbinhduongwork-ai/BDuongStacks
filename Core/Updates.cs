using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace BDuong;

// Do not follow URLs, commands or file names supplied by release notes.
public sealed partial record ReleaseInfo(Version Version)
{
    public string Notes { get; init; } = "";
    public const string Repository = "dangbinhduongwork-ai/BDuongStacks";
    public string Tag => "v" + Version.ToString(3);
    public string Asset(bool portable) => "BDuongStacks-" + Version.ToString(3) + "-win-x64" + (portable ? ".zip" : "-Setup.exe");
    public string Page => $"https://github.com/{Repository}/releases/tag/{Tag}";
    internal string Url(string name) => $"https://github.com/{Repository}/releases/download/{Tag}/{name}";

    public static ReleaseInfo? Newer(string metadata, Version installed)
    {
        using var doc = JsonDocument.Parse(metadata, new() { MaxDepth = 32 });
        var root = doc.RootElement;
        if (root.GetProperty("draft").GetBoolean() || root.GetProperty("prerelease").GetBoolean()) return null;
        string? tag = root.GetProperty("tag_name").GetString();
        if (tag == null || !Regex.IsMatch(tag, @"\Av[0-9]{1,5}\.[0-9]{1,5}\.[0-9]{1,5}\z") ||
            !Version.TryParse(tag.AsSpan(1), out var version) || tag != "v" + version)
            throw new InvalidDataException("Tên phiên bản không hợp lệ.");
        if (version <= new Version(installed.Major, installed.Minor, Math.Max(0, installed.Build))) return null;
        string body = root.TryGetProperty("body", out var notes) && notes.ValueKind == JsonValueKind.String ? notes.GetString() ?? "" : "";
        return new(version) { Notes = UpdatePolicy.PlainNotes(body) };
    }

    internal byte[] VerifyManifest(byte[] manifest, byte[] signature, bool portable, ECDsa trust)
        => VerifyAsset(manifest, signature, Asset(portable), trust);

    internal byte[] VerifyAsset(byte[] manifest, byte[] signature, string asset, ECDsa trust)
    {
        if (signature.Length != 64 || !trust.VerifyData(manifest, signature, HashAlgorithmName.SHA256))
            throw new InvalidDataException("Chữ ký bản cập nhật không hợp lệ.");
        var lines = Encoding.ASCII.GetString(manifest).Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries);
        var suffix = "  " + asset;
        var matches = lines.Where(l => l.Length == 64 + suffix.Length && l.EndsWith(suffix, StringComparison.Ordinal)).ToArray();
        if (matches.Length != 1 || !matches[0][..64].All(char.IsAsciiHexDigit))
            throw new InvalidDataException("Không tìm được mã kiểm tra cho đúng phiên bản.");
        return Convert.FromHexString(matches[0][..64]);
    }
}

public sealed partial class UpdateClient(HttpClient http)
{
    const int MaxPayload = 256 * 1024 * 1024;
    internal static ECDsa OpenKey()
    {
        using var reader = new StreamReader(typeof(UpdateClient).Assembly.GetManifestResourceStream("BDuong.UpdateTrust.pem")!);
        var key = ECDsa.Create();
        key.ImportFromPem(reader.ReadToEnd());
        return key;
    }

    public async Task<ReleaseInfo?> Check(Version current, CancellationToken token)
    {
        var url = $"https://api.github.com/repos/{ReleaseInfo.Repository}/releases/latest";
        return ReleaseInfo.Newer(Encoding.UTF8.GetString(await Small(url, 1024 * 1024, token)), current);
    }

    async Task<byte[]> Small(string url, int limit, CancellationToken token)
    {
        using var data = new MemoryStream();
        await Transfer(url, data, limit, null, token);
        return data.ToArray();
    }

    async Task Transfer(string url, Stream output, int limit, IProgress<int>? progress, CancellationToken token)
    {
        long offset = output.Position;
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (offset > 0) request.Headers.Range = new RangeHeaderValue(offset, null);
        if (request.RequestUri?.Host == "api.github.com")
            request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("BDuongStacks", "1"));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, token).ConfigureAwait(false);
        if (offset > 0 && response.StatusCode == System.Net.HttpStatusCode.RequestedRangeNotSatisfiable)
        {
            output.SetLength(0);
            throw new IOException("Phần tải cũ không còn hợp lệ.");
        }
        response.EnsureSuccessStatusCode();
        var length = response.Content.Headers.ContentLength;
        if (response.StatusCode == System.Net.HttpStatusCode.PartialContent)
        {
            var range = response.Content.Headers.ContentRange;
            if (range?.Unit != "bytes" || range.From != offset || range.Length == null ||
                range.To != range.Length - 1 || length.HasValue && offset + length != range.Length)
                throw new InvalidDataException("Vị trí tải tiếp không khớp.");
            length = range.Length;
        }
        else if (offset > 0)
        {
            // Host ignored Range and returned a full body. Never append that copy.
            output.SetLength(0);
            offset = 0;
        }
        if (length > limit) throw new InvalidDataException("Tệp cập nhật vượt giới hạn.");
        await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
        byte[] buffer = new byte[Math.Min(limit, 65536)];
        int total = checked((int)offset), last = -1;
        while (true)
        {
            int n = await stream.ReadAsync(buffer, token).ConfigureAwait(false);
            if (n == 0) break;
            total += n;
            if (total > limit) throw new InvalidDataException("Tệp cập nhật vượt giới hạn.");
            await output.WriteAsync(buffer.AsMemory(0, n), token).ConfigureAwait(false);
            if (progress != null && length is > 0)
            {
                int percent = (int)(total * 100L / length.Value);
                if (percent != last) progress.Report(last = percent);
            }
        }
        if (total == 0 || length != null && total != length) throw new IOException("Tải chưa đủ dữ liệu.");
    }

    public async Task Download(ReleaseInfo release, bool portable, string output, IProgress<int>? progress, CancellationToken token)
    {
        using var key = OpenKey();
        await DownloadTrusted(release, portable, output, progress, key, token).ConfigureAwait(false);
    }

    internal async Task DownloadTrusted(ReleaseInfo release, bool portable, string output, IProgress<int>? progress, ECDsa key, CancellationToken token)
    {
        var signed = await Small(release.Url("SHA256SUMS.txt"), 4096, token).ConfigureAwait(false);
        var signature = await Small(release.Url("SHA256SUMS.sig"), 64, token).ConfigureAwait(false);
        var expected = release.VerifyManifest(signed, signature, portable, key);
        await Fetch(release.Url(release.Asset(portable)), expected, output, progress, token).ConfigureAwait(false);
    }

    async Task Fetch(string url, byte[] expected, string output, IProgress<int>? progress, CancellationToken token)
    {
        string part = output + "." + Convert.ToHexString(expected) + ".part";
        try
        {
            await using (var file = new FileStream(part, FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None, 65536, true))
            {
                if (file.Length >= MaxPayload) file.SetLength(0);
                for (int retry = 0; ; retry++)
                {
                    token.ThrowIfCancellationRequested();
                    file.Position = file.Length;
                    try
                    {
                        await Transfer(url, file, MaxPayload, progress, token).ConfigureAwait(false);
                        break;
                    }
                    catch (Exception e) when (retry < 3 && !token.IsCancellationRequested &&
                        e is HttpRequestException or IOException or OperationCanceledException)
                    { await Task.Delay(400 << retry, token).ConfigureAwait(false); }
                }
                file.Position = 0;
                var actual = await SHA256.HashDataAsync(file, token).ConfigureAwait(false);
                if (!CryptographicOperations.FixedTimeEquals(expected, actual))
                    throw new InvalidDataException("SHA-256 không khớp. Đã hủy cập nhật.");
            }
            token.ThrowIfCancellationRequested();
            File.Move(part, output, true);
        }
        catch (InvalidDataException)
        {
            File.Delete(part);
            throw;
        }
    }
}
