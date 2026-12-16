using BDuong;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace BDuongStacks;

internal sealed record FrameStats(string Package, AndroidFrames Data)
{
    internal static async Task<FrameStats?> Read(Device d, CancellationToken token, FrameStats? baseline = null)
    {
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
        limit.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            var package = ForegroundApp.Parse(await Android.Adb(limit.Token, "-s", d.Serial, "shell",
                "dumpsys window | grep mCurrentFocus=").ConfigureAwait(false));
            if (package == null || !ForegroundApp.Valid(package) || baseline != null && baseline.Package != package) return null;
            var dump = await Android.Adb(limit.Token, "-s", d.Serial, "shell", "dumpsys", "gfxinfo", package, "framestats")
                .ConfigureAwait(false);
            var data = AndroidFrames.Read(dump, baseline?.Data.Latest ?? 0);
            return data.Durations.Length == 0 ? null : new(package, data);
        }
        catch (Exception e) when (e is IOException or TimeoutException or OperationCanceledException or System.ComponentModel.Win32Exception)
        {
            token.ThrowIfCancellationRequested();
            return null;
        }
    }
}

public partial class MainWindow
{
    FramePacing? lastPacing;
    async Task<Latency?> ShowFrames(Device d, FrameStats? baseline, CancellationToken token)
    {
        var end = baseline == null ? null : await FrameStats.Read(d, token, baseline);
        token.ThrowIfCancellationRequested();
        lastPacing = end?.Data.Pacing;
        var latency = PlotFrames(end?.Data.Durations ?? []);
        if (lastPacing != null) FrameInfo.Text += "\n" + lastPacing.Summary();
        return latency;
    }

    Latency? PlotFrames(double[] values)
    {
        var stats = values.Length >= 2 ? Latency.Measure(values) : null;
        FrameChart.Visibility = stats == null ? Visibility.Collapsed : Visibility.Visible;
        FrameInfo.Text = stats == null ? "Không đủ mẫu dựng giao diện Android (HWUI) cho lần đo này." :
            $"Dựng giao diện Android · HWUI gần nhất · {stats}";
        if (stats != null)
        {
            var points = new PointCollection(values.Length);
            double max = Math.Max(1, values.Max());
            for (int i = 0; i < values.Length; i++)
                points.Add(new(i * 600d / (values.Length - 1), 44 - 42 * values[i] / max));
            FrameLine.Points = points;
        }
        return stats;
    }
}
