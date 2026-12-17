using System.Globalization;

namespace BDuong;

public enum UpdateMode { Auto, Notify, Manual }

public static class UpdatePolicy
{
    public static bool MayCheck(UpdateMode mode, bool busy) => !busy && mode is UpdateMode.Auto or UpdateMode.Notify;
    public static bool MayPrefetch(UpdateMode mode, bool busy, bool patch) => !busy && mode == UpdateMode.Auto && patch;

    // Plain text only. GitHub release notes do not control URLs, filenames or actions.
    public static string PlainNotes(string body)
    {
        string safe = new(body.Take(4000).Where(c => c == '\n' ||
            !char.IsControl(c) && char.GetUnicodeCategory(c) != UnicodeCategory.Format).ToArray());
        string notes = string.Join("\n", safe.Split('\n', StringSplitOptions.RemoveEmptyEntries |
            StringSplitOptions.TrimEntries).Where(line => !line.StartsWith("## BDuongStacks ", StringComparison.Ordinal))
            .Select(line => line.TrimStart('#',' ').Replace("**","").Replace("\x60","")).Take(15));
        return notes.Length <= 1800 ? notes : notes[..1799] + "…";
    }
}
