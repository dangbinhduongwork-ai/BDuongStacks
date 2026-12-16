using BDuong;
using System.IO;

namespace BDuongStacks;

internal static class GameTuning
{
    internal static readonly TuningStore Store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "tuning"));

    internal static async Task<string?> Focus(Device d, CancellationToken token)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(2));
        try
        {
            return ForegroundApp.Parse(await Android.Adb(limit.Token, "-s", d.Serial, "shell", "dumpsys window | grep mCurrentFocus="));
        }
        catch (Exception e) when (e is IOException or TimeoutException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
    }

    internal static async Task<Options> Resolve(Device d, Phone phone, Options settings, CancellationToken token)
    {
        if (settings.Record || !Store.HasDevice(d.Serial) || File.Exists(Android.Tool("fixture-only"))) return settings;
        string? package = await Focus(d, token);
        token.ThrowIfCancellationRequested();
        return Store.Resolve(d.Serial, package, phone)?.Apply(phone, settings) ?? settings;
    }
}
