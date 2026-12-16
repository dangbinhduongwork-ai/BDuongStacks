using BDuong;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace BDuongStacks;

// Windows x64. Poll only in the background. The GPU counter may be missing,
// localized or denied. In that case report a missing value and keep the CPU data.
internal sealed class PcSampler : IAsyncDisposable
{
    readonly CancellationTokenSource stop = new();
    readonly Task worker;
    readonly Stopwatch time = Stopwatch.StartNew();
    readonly List<(double At, PcLoad Load)> samples = [];
    internal PcSampler(int pid) => worker = Task.Run(() => Poll(pid, stop.Token));

    public PcLoad? Latest
    {
        get
        {
            lock (samples) return samples.Count == 0 || time.Elapsed.TotalSeconds - samples[^1].At > 3 ? null : samples[^1].Load;
        }
    }

    public PcLoad? Mean(double seconds = 60)
    {
        var cutoff = time.Elapsed.TotalSeconds - seconds;
        lock (samples) return PcLoad.Mean(samples.Where(s => s.At >= cutoff).Select(s => s.Load));
    }

    async Task Poll(int pid, CancellationToken token)
    {
        try
        {
            using var app = Process.GetCurrentProcess();
            using var stream = Process.GetProcessById(pid);
            using var gpu = new GpuCounter(app.Id, pid);
            var cpu = app.TotalProcessorTime + stream.TotalProcessorTime;
            long before = Stopwatch.GetTimestamp();
            while (!token.IsCancellationRequested)
            {
                await Task.Delay(1000, token).ConfigureAwait(false);
                if (stream.HasExited) break;
                var wall = Stopwatch.GetTimestamp();
                var current = app.TotalProcessorTime + stream.TotalProcessorTime;
                double load = (current - cpu).TotalSeconds / Stopwatch.GetElapsedTime(before, wall).TotalSeconds
                    * 100 / Environment.ProcessorCount;
                cpu = current;
                before = wall;
                var reading = new PcLoad(Math.Clamp(load, 0, 100), gpu.Read(), 1);
                lock (samples)
                {
                    if (samples.Count >= 60) samples.RemoveAt(0);
                    samples.Add((time.Elapsed.TotalSeconds, reading));
                }
            }
        }
        catch (Exception e) when (e is OperationCanceledException or InvalidOperationException or ArgumentException or System.ComponentModel.Win32Exception) { }
    }

    public async ValueTask DisposeAsync()
    {
        stop.Cancel();
        await worker.ConfigureAwait(false);
        stop.Dispose();
    }

    sealed class GpuCounter : IDisposable
    {
        [DllImport("pdh.dll", ExactSpelling = true)]
        static extern uint PdhOpenQueryW(nint source, nuint data, out nint query);
        [DllImport("pdh.dll", ExactSpelling = true, CharSet = CharSet.Unicode)]
        static extern uint PdhAddEnglishCounterW(nint query, string path, nuint data, out nint counter);
        [DllImport("pdh.dll")] static extern uint PdhCollectQueryData(nint query);
        [DllImport("pdh.dll")] static extern uint PdhCloseQuery(nint query);
        [DllImport("pdh.dll", ExactSpelling = true)]
        static extern uint PdhGetFormattedCounterArrayW(nint counter, uint format, ref uint size, out uint count, nint buffer);

        nint query, counter, buffer;
        uint capacity;
        readonly string app, stream;
        readonly Dictionary<string, double> engines = new();
        public GpuCounter(int appPid, int streamPid)
        {
            app = $"pid_{appPid}_";
            stream = $"pid_{streamPid}_";
            try
            {
                if (PdhOpenQueryW(0, 0, out query) == 0 &&
                    PdhAddEnglishCounterW(query, @"\GPU Engine(*)\Utilization Percentage", 0, out counter) == 0 &&
                    PdhCollectQueryData(query) == 0) return;
            }
            catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
            counter = 0;
        }

        internal double? Read()
        {
            if (counter == 0 || PdhCollectQueryData(query) != 0) return null;
            uint bytes = capacity;
            var result = PdhGetFormattedCounterArrayW(counter, 0x200, ref bytes, out uint count, buffer);
            if (result == 0x800007D2 && bytes is > 0 and < 16_000_000)
            {
                buffer = buffer == 0 ? Marshal.AllocHGlobal((int)bytes) : Marshal.ReAllocHGlobal(buffer, (nint)bytes);
                capacity = bytes;
                result = PdhGetFormattedCounterArrayW(counter, 0x200, ref bytes, out count, buffer);
            }
            // PDH_FMT_COUNTERVALUE_ITEM_W on Windows x64: name, status, padding, double.
            if (result != 0 || count > capacity / 24) return null;
            engines.Clear();
            for (int i = 0; i < count; i++)
            {
                nint item = buffer + 24 * i;
                if (Marshal.ReadInt32(item, 8) is not (0 or 1)) continue;
                string? id = Marshal.PtrToStringUni(Marshal.ReadIntPtr(item));
                if (id == null || !(id.StartsWith(app, StringComparison.Ordinal) || id.StartsWith(stream, StringComparison.Ordinal))) continue;
                var value = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, 16));
                if (!double.IsFinite(value) || value < 0) continue;
                string engine = id[(id.IndexOf('_', 4) + 1)..];
                engines[engine] = value + engines.GetValueOrDefault(engine);
            }
            return engines.Count == 0 ? null : Math.Min(100, engines.Values.Max());
        }

        public void Dispose()
        {
            if (buffer != 0) Marshal.FreeHGlobal(buffer);
            if (query != 0) PdhCloseQuery(query);
        }
    }
}
