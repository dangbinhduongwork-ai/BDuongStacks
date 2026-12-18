using System.IO;

namespace BDuongStacks;

// The Community updater targets GitHub Latest. A preview must never consume that feed
// or write into the Community installation, even when both programs run on one PC.
internal static class ProductBuild
{
    internal const string CommunityTag = "v0.42.1";
    internal const string Folder = "BDuongStacks Preview";
    internal static string DataRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Folder);
    internal static bool CanUpdate => false;
    internal static string Title => $"BDuongStacks Preview {UpdateWorker.Current.ToString(3)}";
}
