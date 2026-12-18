using System.IO;

namespace BDuongStacks;

// The Community updater targets GitHub Latest. A preview must never consume that feed
// or write into the Community installation, even when both programs run on one PC.
internal static class ProductBuild
{
    internal const string CommunityTag = "v0.42.1";
#if PRO_PREVIEW
    internal static BDuong.Entitlements Access => BDuong.Entitlements.ProPreview;
    internal const string Folder = "BDuongStacks Preview";
#else
    internal static BDuong.Entitlements Access => BDuong.Entitlements.Free;
    internal const string Folder = "BDuongStacks Free Preview";
#endif
    internal static string Edition => Access.Pro ? "Pro" : "Free";
    internal static string DataRoot { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), Folder);
    internal static bool CanUpdate => false;
    internal static string Title => $"BDuongStacks {Edition} Preview {UpdateWorker.Current.ToString(3)}";
}
