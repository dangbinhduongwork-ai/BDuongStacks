namespace BDuong;

// No key names, coordinates or sequence of events are retained. One histogram per
// category, fixed memory even for a long game. Times are in milliseconds.
public enum InputPath { Keyboard, Left, Right, Middle, X1, X2, Motion, Queue, Write,
    Release, Steer, Fire, CombatSteer, CombatFire, CombatMotion, LeftUp, RightUp, ScopedMotion,
    ScopedDispatch, ScopedQueue, ScopedWrite }

[Flags]
public enum InputContext : byte { None = 0, Steer = 1, Fire = 2, Combat = 4, MovingShot = 8, ScopedShot = 16 }

public sealed record TailStats(long Count, double P95, double? P99, double Max)
{
    public string Csv() => FormattableString.Invariant($"{Count},{P95:F2},{P99:F2},{Max:F4}");
    public override string ToString() => $"p95 {P95:0.##}" + (P99 is { } high ? $" · p99 {high:0.##}" : "") + $" · đỉnh {Max:0.##} ms ({Count})";
}

public sealed record SessionStats(TailStats?[] Samples)
{
    public static readonly string Header = string.Join(",", Enum.GetNames<InputPath>().SelectMany(name =>
        new[] { "n", "p95_ms", "p99_ms", "max_ms" }.Select(field => $"session_{name.ToLowerInvariant()}_{field}")));
    public static readonly string Blank = new(',', Header.Count(c => c == ','));
    public string Csv() => string.Join(",", Samples.Select(t => t?.Csv() ?? ",,,"));
    public static string FourTouches(SessionStats? session,int rate)
    {
        var samples=session?.Samples;
        if(samples==null || samples.Length<=(int)InputPath.ScopedWrite ||
            samples[(int)InputPath.ScopedMotion] is not {Count:>=30} total)return "";
        bool late=total.Count>=100 && rate is >=60 and <=240 && total.P95>1000d/rate;
        bool tail=!late && total.Count>=100 && rate is >=60 and <=240 && total.P99>2000d/rate;
        double? At(InputPath p)=>samples[(int)p] is {Count:>=30} stage ?
            tail ? stage.Count>=100 ? stage.P99 : null : stage.P95 : null;
        string Stage(InputPath p)=>At(p)?.ToString("0.00")??"—";
        string hint=late || tail ? At(InputPath.ScopedQueue)>=1
            ? " · kiểm tra hàng đợi PC" : At(InputPath.ScopedWrite)>=2
            ? " · kiểm tra thời gian ghi" : At(InputPath.ScopedDispatch)>=1000d/rate
            ? " · kiểm tra xử lý chuột" : " · đối chiếu nhịp nhận chuột" : "";
        return $"\nBốn điểm · cấu hình hiện tại {rate} Hz · chuột đến ghi socket PC · {total}"+
            $"\nTừng khâu p{(tail?99:95)} (ms) · xử lý {Stage(InputPath.ScopedDispatch)} · chờ {Stage(InputPath.ScopedQueue)} · ghi {Stage(InputPath.ScopedWrite)}"+
            (late?" · vượt một nhịp lia":tail?" · p99 vượt hai nhịp":"")+hint;
    }

    public IEnumerable<string> Details()
    {
        string[] names = ["Phím", "Trái", "Phải", "Giữa", "X1", "X2", "Lia", "Hàng đợi", "Ghi",
            "Nhả", "Cần", "Bắn", "Cần khi bắn và lia", "Bắn khi chạy và lia", "Lia khi chạy và bắn", "Nhả trái", "Nhả phải", "Lia khi chạy, bắn và ngắm",
            "Bốn điểm · xử lý đầu vào", "Bốn điểm · đợi ghi", "Bốn điểm · ghi socket PC"];
        for (int i = 0; i < Samples.Length; i++)
            if (Samples[i] is { } sample) yield return names[i] + " · " + sample;
    }
}

public sealed class SessionLatency
{
    // Positions in a bounded buffer of aggregate durations. No raw events.
    public readonly record struct Cursor(long Epoch, long Count);
    sealed class Histogram
    {
        const int BinCount = 2802, BlockSize = 64;
        readonly long[] bins = new long[BinCount];
        readonly long[] blocks = new long[(BinCount + BlockSize - 1) / BlockSize];
        long total;
        double maximum;
        TailStats? prior;
        // Upper edges at 0.01 ms through 10 ms, then 0.1 through 100, then 1 through 1000.
        public void Observe(double ms)
        {
            lock (bins) Add(ms);
        }
        // Caller already owns either bins or scopeGate.
        public void Add(double ms)
        {
            if (!double.IsFinite(ms) || ms < 0) return;
            int index = ms switch
            {
                <= 10 => (int)Math.Ceiling(ms * 100),
                <= 100 => 900 + (int)Math.Ceiling(ms * 10),
                <= 1000 => 1800 + (int)Math.Ceiling(ms),
                _ => 2801
            };
            bins[index]++;
            blocks[index/BlockSize]++;
            total++;
            maximum = Math.Max(ms, maximum);
        }
        public void Reset()
        {
            Array.Clear(bins);
            Array.Clear(blocks);
            total = 0;
            maximum = 0;
            prior = null;
        }
        public TailStats? Snapshot()
        {
            lock (bins)
            {
                if (total == 0 || prior?.Count == total) return prior;
                long rank95 = total - total / 20, rank99 = total - total / 100, count = 0;
                double? p95 = null;
                // The socket writer shares this lock. Skip whole blocks before
                // either rank without changing the original bin edges.
                for (int block = 0; block < blocks.Length; block++)
                {
                    if (count + blocks[block] < (p95.HasValue ? rank99 : rank95))
                    {
                        count += blocks[block];
                        continue;
                    }
                    int end = Math.Min((block+1)*BlockSize, bins.Length);
                    for (int i = block*BlockSize; i < end; i++)
                    {
                        count += bins[i];
                        if (count < rank95) continue;
                        double time = i switch { <= 1000 => i / 100d, <= 1900 => (i - 900) / 10d, <= 2800 => i - 1800, _ => maximum };
                        time = Math.Min(maximum, time);
                        p95 ??= time;
                        if (count >= rank99) return prior = new(total, p95.Value, total >= 100 ? time : null, maximum);
                    }
                }
                return null;
            }
        }
    }
    readonly Histogram[] data = Enum.GetValues<InputPath>().Select(_ => new Histogram()).ToArray();
    // Keep the session CSV intact. An old socket write may complete after
    // the UI changed the rate, so assign by first raw input, not completion.
    readonly System.Threading.Lock scopeGate = new();
    long since;
    readonly Histogram[] stages = [new(),new(),new(),new()];
    // Covers a 180 s check even at 240 Hz with separate button-edge writes.
    internal const int Capacity = 65536;
    readonly double[] durations = new double[Capacity];
    long epoch, observed;

    public Cursor Mark()
    {
        lock (scopeGate) return new(epoch,observed);
    }

    public TailStats? Between(Cursor first, Cursor last) => Between(first,last,out _);
    public TailStats? Between(Cursor first, Cursor last,out string? reason)
    {
        reason="Đã đổi cấu hình hoặc bắt đầu lại lượt đo";
        if (first.Epoch!=last.Epoch || first.Count<0 || last.Count<first.Count) return null;
        if (first.Count==last.Count) { reason="Chưa có mẫu lia bốn điểm"; return null; }
        const string expired="Mẫu lia đầu lượt đã ra khỏi bộ đệm, không tính p95/p99";
        if (last.Count-first.Count > Capacity) { reason=expired; return null; }
        var values = new double[(int)(last.Count-first.Count)];
        lock (scopeGate)
        {
            if (first.Epoch != epoch || last.Count > observed) return null;
            if (observed-first.Count > Capacity) { reason=expired; return null; }
            int start = (int)(first.Count % Capacity);
            int n = Math.Min(values.Length,Capacity-start);
            Array.Copy(durations,start,values,0,n);
            Array.Copy(durations,0,values,n,values.Length-n);
        }
        Array.Sort(values);
        int count = values.Length;
        reason=count<30 ? $"Lia bốn điểm {count}/30 mẫu cho p95" :
            count<100 ? $"Lia bốn điểm {count}/100 mẫu cho p99" : null;
        return new(count, values[count-count/20-1], count>=100 ? values[count-count/100-1] : null, values[^1]);
    }
    // The first F1 lock may fall inside a video report. Only the scope
    // created within this interval can legitimately start at sample zero.
    public bool StartsWithin(Cursor end,long startTicks,long endTicks)
    {
        lock (scopeGate)
            return epoch==end.Epoch && since>=startTicks && since<=endTicks;
    }

    public void BeginScope(long timestamp)
    {
        lock (scopeGate)
        {
            since=timestamp;
            if (observed > 0)
            {
                foreach (var stage in stages) stage.Reset();
                Array.Clear(durations,0,(int)Math.Min(observed,Capacity));
            }
            observed = 0;
            epoch++;
        }
    }
    public SessionStats? CurrentScope()
    {
        lock (scopeGate)
        {
            if (observed==0) return null;
            var result=new TailStats?[data.Length];
            for(int i=0;i<4;i++) result[(int)InputPath.ScopedMotion+i]=stages[i].Snapshot();
            return new(result);
        }
    }
    sealed class Segment
    {
        internal readonly Histogram Moving = new(), Scoped = new();
    }
    Segment? combatSegment;
    public (TailStats? Moving, TailStats? Scoped) RotateCombatSegment(bool start)
    {
        var previous = Interlocked.Exchange(ref combatSegment, start ? new Segment() : null);
        return (previous?.Moving.Snapshot(), previous?.Scoped.Snapshot());
    }

    public void Observe(InputPath path, double milliseconds)
    {
        data[(int)path].Observe(milliseconds);
        if (path == InputPath.CombatMotion) Volatile.Read(ref combatSegment)?.Moving.Observe(milliseconds);
        else if (path == InputPath.ScopedMotion) Volatile.Read(ref combatSegment)?.Scoped.Observe(milliseconds);
    }
    public void Scoped(long raw, long enqueued, long begin, long end)
    {
        if (raw <= 0 || raw > enqueued || enqueued > begin || begin > end) return;
        static double Ms(long a, long b) => System.Diagnostics.Stopwatch.GetElapsedTime(a,b).TotalMilliseconds;
        double dispatch=Ms(raw,enqueued), wait=Ms(enqueued,begin), write=Ms(begin,end), motion=Ms(raw,end);
        Observe(InputPath.ScopedDispatch, dispatch);
        Observe(InputPath.ScopedQueue, wait);
        Observe(InputPath.ScopedWrite, write);
        Observe(InputPath.ScopedMotion, motion);
        lock (scopeGate)
        {
            if (raw<since) return;
            stages[0].Add(motion);
            stages[1].Add(dispatch);
            stages[2].Add(wait);
            stages[3].Add(write);
            durations[observed++ % Capacity] = motion;
        }
    }
    public void Edge(InputPath path, double milliseconds, InputContext context)
    {
        Observe(path, milliseconds);
        if (path is InputPath.LeftUp or InputPath.RightUp) Observe(InputPath.Release, milliseconds);
        bool combat = (context & InputContext.Combat) != 0;
        if ((context & InputContext.Steer) != 0)
        {
            Observe(InputPath.Steer, milliseconds);
            if (combat) Observe(InputPath.CombatSteer, milliseconds);
        }
        if ((context & InputContext.Fire) != 0)
        {
            Observe(InputPath.Fire, milliseconds);
            if (combat) Observe(InputPath.CombatFire, milliseconds);
        }
    }
    public SessionStats Snapshot() => new(Array.ConvertAll(data, h => h.Snapshot()));
    public static InputPath Lift(string key) => key switch
    {
        "Mouse1" => InputPath.LeftUp,
        "Mouse2" => InputPath.RightUp,
        _ => InputPath.Release
    };
    public static InputPath Button(string key) => key switch
    {
        "Mouse1" => InputPath.Left,
        "Mouse2" => InputPath.Right,
        "Mouse3" => InputPath.Middle,
        "Mouse4" => InputPath.X1,
        "Mouse5" => InputPath.X2,
        _ => InputPath.Keyboard
    };
}
