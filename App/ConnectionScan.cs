using BDuong;
using System.IO;

namespace BDuongStacks;

internal sealed record Discovery(List<Device> Devices, bool Retried);
internal static class ConnectionScan
{
    static readonly string[] Required = ["adb.exe", "AdbWinApi.dll", "AdbWinUsbApi.dll", "scrcpy.exe", "scrcpy-server"];

    public static async Task<Discovery> Read(ConnectionRetry retry, bool repair, CancellationToken token)
    {
        if (Required.Any(file => !File.Exists(Android.Tool(file)))) throw new FileNotFoundException();
        async Task<List<Device>> ListDevices() => Device.Parse(await Android.Adb(token, "devices", "-l"));
        var devices = await ListDevices();
        if (!retry.Reconnect(devices, Environment.TickCount64, repair)) return new(devices, false);

        // Confirm the target is still offline immediately before reconnecting it.
        var confirm = await ListDevices();
        if (!devices.SequenceEqual(confirm)) return new(confirm, false);
        var serial = confirm.Single().Serial;
        try { await Android.Adb(token, "-s", serial, "reconnect"); }
        catch (Exception ex) when (ex is IOException or TimeoutException) { /* The device may have dropped already. */ }
        await Task.Delay(700, token);
        return new(await ListDevices(), true);
    }

    public static async Task<Phone> ReadPhone(Device selected, Action retrying, CancellationToken token)
    {
        if (!selected.Online) throw new InvalidOperationException("ADB chưa sẵn sàng.");
        try { return await Android.Probe(selected.Serial, token); }
        catch (Exception ex) when (ex is IOException or TimeoutException)
        {
            token.ThrowIfCancellationRequested();
            retrying();
            await Task.Delay(1200, token);
            return await Android.Probe(selected.Serial, token);
        }
    }

    public static async Task<UsbEvidence> Inventory(CancellationToken token)
    {
        try { return await Task.Run(UsbInventory.Read, token).WaitAsync(TimeSpan.FromSeconds(2), token); }
        catch (Exception e) when (e is not OperationCanceledException) { return UsbEvidence.Unknown; }
    }
}
