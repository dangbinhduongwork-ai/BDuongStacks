using BDuong;
using System.IO;

namespace BDuongStacks;

// For an IP transport the same IP and model can belong to a different phone
// after a lease change. Keep the TLS identity in memory only for this session.
internal sealed class WifiResume
{
    readonly string address;
    readonly string? identity;
    int attempts;
    long retryAt;
    WifiResume(string address, string? identity) => (this.address, this.identity) = (address, identity);

    static async Task<string?> Identity(string address, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(1800);
        try
        {
            string id = await Android.Adb(timeout.Token, "-s", address, "shell", "getprop", "persist.adb.wifi.guid");
            return id.Length is > 4 and <= 128 && id.StartsWith("adb-", StringComparison.Ordinal) &&
                id.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_') ? id : null;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
    }

    public static async Task<WifiResume?> Capture(Device device, CancellationToken token)
    {
        if (!device.Online || !LocalEndpoint.TryParse(device.Serial, out var address)) return null;
        return new(address, await Identity(address, token));
    }

    public async Task<bool> Matches(CancellationToken token) =>
        identity != null && identity == await Identity(address, token);

    public async Task Retry(long now, CancellationToken token)
    {
        if (identity == null || attempts >= 3 || now < retryAt) return;
        attempts++;
        retryAt = now + 4500;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(2400);
        try { await Android.Adb(timeout.Token, "connect", address); }
        catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
        }
    }
}
