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

    // A fresh retry allowance for the next loss. The identity stays the one
    // captured when the user chose this phone.
    internal WifiResume At(Device device) => new(device.Serial, identity);

    internal static async Task<string?> Identity(string address, CancellationToken token)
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
        if (!device.Online || !device.Wireless) return null;
        string address = device.Serial;
        return new(address, await Identity(address, token));
    }

    public async Task<bool> Matches(CancellationToken token) =>
        identity != null && identity == await Identity(address, token);

    public async Task<Device?> Retry(long now, CancellationToken token)
    {
        if (identity == null || attempts >= 3 || now < retryAt) return null;
        attempts++;
        retryAt = now + 4500;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(2400);
        try
        {
            var services = await MainWindow.DiscoverWifi(timeout.Token);
            var match = WifiService.Remembered(services, Profiles.Key(identity));
            if (match == null && services.Any(s => s.Name == identity && !s.Pairing)) return null;
            if (!LocalEndpoint.TryParse(match?.Endpoint ?? address, out var endpoint)) return null;
            var rows = Device.Parse(await Android.Adb(timeout.Token, "devices", "-l"));
            var result = WifiService.Online(rows, endpoint, match);
            if (result == null)
            {
                if (rows.Any(d => (d.Serial == endpoint || d.Serial == match?.Serial) && d.State != "offline")) return null;
                await Android.Adb(timeout.Token, "connect", endpoint);
                result = WifiService.Online(Device.Parse(await Android.Adb(timeout.Token, "devices", "-l")), endpoint, match);
            }
            if (result != null && await Identity(result.Serial, timeout.Token) == identity) return result;
        }
        catch (Exception ex) when (ex is IOException or TimeoutException or OperationCanceledException)
        {
            token.ThrowIfCancellationRequested();
        }
        return null;
    }
}
