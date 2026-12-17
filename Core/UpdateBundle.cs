using System.Security.Cryptography;
using System.Text;

namespace BDuong;

public sealed partial record ReleaseInfo
{
    public string Inventory => $"Files-{Tag}.sha256";
    public string Patch(Version installed) => $"BDuongStacks-{Version.ToString(3)}-from-{installed.ToString(3)}.zip";
}

public sealed record UpdateBundle(ReleaseInfo Release, Version From, string Name, byte[] PackageHash,
    byte[] InventoryHash, byte[] Manifest, byte[] Signature)
{
    public bool IsPatch => Name == Release.Patch(From);

    internal static UpdateBundle Read(ReleaseInfo target, Version installed, byte[] sums, byte[] signature, ECDsa key)
    {
        if (target.Version <= new Version(installed.Major, installed.Minor, installed.Build) || sums.Length > 4096)
            throw new InvalidDataException("Phiên bản cập nhật không hợp lệ.");
        byte[] inventory = target.VerifyAsset(sums, signature, target.Inventory, key);
        var patch = target.Patch(installed);
        string name = Encoding.ASCII.GetString(sums).Split(['\n','\r']).Any(line => line.EndsWith("  " + patch, StringComparison.Ordinal))
            ? patch : target.Asset(true);
        return new(target, installed, name, target.VerifyAsset(sums, signature, name, key), inventory, sums, signature);
    }

    public UpdateBundle Full()
    {
        using var key = UpdateClient.OpenKey();
        var name = Release.Asset(true);
        return this with { Name = name, PackageHash = Release.VerifyAsset(Manifest, Signature, name, key) };
    }

    internal static byte[] Limited(string file, int limit)
    {
        using var input = File.OpenRead(file);
        if (input.Length > limit) throw new InvalidDataException("Siêu dữ liệu quá lớn.");
        byte[] bytes = new byte[input.Length];
        input.ReadExactly(bytes);
        return bytes;
    }

    public static UpdateBundle Load(string cache, ReleaseInfo target, Version installed)
    {
        using var key = UpdateClient.OpenKey();
        return Read(target, installed, Limited(Path.Combine(cache, "SHA256SUMS.txt"), 4096),
            Limited(Path.Combine(cache, "SHA256SUMS.sig"), 64), key);
    }

    internal static void Verify(Stream data, byte[] expected)
    {
        if (!CryptographicOperations.FixedTimeEquals(SHA256.HashData(data), expected))
            throw new InvalidDataException("SHA-256 của gói đã lưu không khớp.");
        data.Position = 0;
    }
}

public sealed partial class UpdateClient
{
    public async Task<UpdateBundle> Select(ReleaseInfo target, Version installed, CancellationToken token)
    {
        using var key = OpenKey();
        var sums = await Small(target.Url("SHA256SUMS.txt"), 4096, token).ConfigureAwait(false);
        var sig = await Small(target.Url("SHA256SUMS.sig"), 64, token).ConfigureAwait(false);
        return UpdateBundle.Read(target, installed, sums, sig, key);
    }

    public async Task Prepare(UpdateBundle bundle, string cache, IProgress<int>? progress, CancellationToken token)
    {
        Directory.CreateDirectory(cache);
        var target = bundle.Release;
        async Task Get(string name, byte[] hash, IProgress<int>? meter)
        {
            string path = Path.Combine(cache, name);
            if (File.Exists(path))
            {
                await using var old = File.OpenRead(path);
                if (old.Length <= MaxPayload && CryptographicOperations.FixedTimeEquals(
                    await SHA256.HashDataAsync(old, token).ConfigureAwait(false), hash)) return;
            }
            await Fetch(target.Url(name), hash, path, meter, token).ConfigureAwait(false);
        }
        await Get(target.Inventory, bundle.InventoryHash, null).ConfigureAwait(false);
        await Get(bundle.Name, bundle.PackageHash, progress).ConfigureAwait(false);
        await File.WriteAllBytesAsync(Path.Combine(cache, "SHA256SUMS.txt"), bundle.Manifest, token).ConfigureAwait(false);
        await File.WriteAllBytesAsync(Path.Combine(cache, "SHA256SUMS.sig"), bundle.Signature, token).ConfigureAwait(false);
    }
}
