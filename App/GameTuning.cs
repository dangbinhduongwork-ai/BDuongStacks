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

    internal sealed record Choice(Options Settings, string? Package, bool Track, string Hint, Plan? Restore = null, PlayRun[]? History = null);

    internal static async Task<Choice> Resolve(Device d, Phone phone, Options settings, CancellationToken token)
    {
        if (settings.Record || File.Exists(Android.Tool("fixture-only"))) return new(settings, null, false, "");
        bool track = false;
        if (settings.UseHistory && Diagnostics.IsUsb(d))
        {
            try { track = await Diagnostics.PhysicalPhone(d, token); }
            catch (Exception e) when (e is IOException or TimeoutException) { }
        }
        if (!track && !Store.HasDevice(d.Serial)) return new(settings, null, false, "");
        string? package = await Focus(d, token);
        token.ThrowIfCancellationRequested();
        var profile = Store.Resolve(d.Serial, package, phone);
        bool refresh = profile?.NeedsRefresh(phone) == true;
        if (refresh) profile = null;
        var options = profile?.Apply(phone, settings) ?? settings;
        if (profile?.Mode == TuneMode.Competitive) options = options with { Competition = true };
        if (!track || package == null || profile != null && profile.Mode != TuneMode.Auto)
            return new(options, package, track, refresh ? TuningProfile.RefreshHint : "");
        var history = await Task.Run(() => PlayJournal.Store.Read(d.Serial, package), token);
        token.ThrowIfCancellationRequested();
        var now = DateTimeOffset.UtcNow;
        var (adjusted, hint) = PlayPolicy.Choose(phone, options, history, now, profile?.Report.Captured, d);
        if (refresh) hint = (TuningProfile.RefreshHint + " " + hint).TrimEnd();
        // Only use a dedicated game report, never borrow another game's device fallback.
        if (adjusted.SmartFps && profile?.Mode == TuneMode.Auto)
        {
            var scoped = Store.Read(d.Serial, package, phone);
            var trial = PlaybackTrial.Choose(phone, adjusted, scoped, track, history, now);
            return new(trial.Settings, package, track, (hint + " " + trial.Hint).Trim(), trial.Restore, history);
        }
        return new(adjusted, package, track, hint, History: history);
    }
}
