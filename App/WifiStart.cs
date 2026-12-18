using BDuong;
using System.IO;
using Windows.Networking.Connectivity;

namespace BDuongStacks;

internal static class WifiStart
{
    // Ambiguous route (Ethernet + Wi-Fi, VPN, unnamed profile, etc.) means
    // no reuse. Neither the label nor the phone serial goes into history.
    internal static string? LinkKey(string? phoneKey)
    {
        if (phoneKey == null) return null;
        try
        {
            var active = NetworkInformation.GetConnectionProfiles()
                .Where(p => p.GetNetworkConnectivityLevel() != NetworkConnectivityLevel.None)
                .Take(2).ToArray();
            if (active.Length != 1 || active[0].NetworkAdapter is not { } adapter ||
                adapter.IanaInterfaceType is not (6 or 71) || string.IsNullOrWhiteSpace(active[0].ProfileName)) return null;
            return Profiles.Key($"{phoneKey}/{adapter.NetworkAdapterId}/{active[0].ProfileName}");
        }
        catch (Exception) { return null; }
    }

    internal static async Task<(Plan Plan, string? Key)> Pick(Device d, Phone phone, Plan plan, Options o,
        string? phoneKey, Action<string> note, CancellationToken token)
    {
        using var budget = CancellationTokenSource.CreateLinkedTokenSource(token);
        budget.CancelAfter(TimeSpan.FromSeconds(8));
        try
        {
            note("Đang đo Wi-Fi trước khi chiếu · 2 đợt, mỗi đợt 31 mẫu. Bấm Dừng chiếu để hủy.");
            var key = await Task.Run(() => LinkKey(phoneKey), budget.Token).WaitAsync(budget.Token);
            var a = await Diagnostics.Echo(d.Serial, budget.Token);
            var b = await Diagnostics.Echo(d.Serial, budget.Token);
            if (WifiGuide.Choose(a, b, o.WifiHistory, key, DateTimeOffset.UtcNow) is int level)
            {
                var selected = WifiGuide.Start(plan, o, level, phone);
                note($"Khứ hồi ADB p95 {a!.P95:0.#} và {b!.P95:0.#} ms · {selected.Size} px · trần {selected.Fps} FPS · {selected.Mbps} Mbps." +
                    (key == null ? " Không lưu vì chưa xác định được một mạng duy nhất." : ""));
                return (selected, key);
            }
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or TimeoutException or System.ComponentModel.Win32Exception)
        { token.ThrowIfCancellationRequested(); }
        note("Chưa đủ mẫu Wi-Fi. Giữ thiết lập ban đầu.");
        return (plan, null);
    }
}
