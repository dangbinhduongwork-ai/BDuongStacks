using BDuong;
using System.IO;

namespace BDuongStacks;

internal readonly record struct JournalTimings(TimingWindow Ui,TimingWindow Write,TimingWindow Raw,TimingWindow? Queue=null)
{
    public (long Ui,long Write,long Raw) Mark() => (Ui.Mark(),Write.Mark(),Raw.Mark());
    public InputHealth? Fresh(InputHealth sample,(long Ui,long Write,long Raw) start)
    {
        if (Raw.Since(start.Raw) is not { } raw) return null;
        return sample with {RawToWrite=raw, Ui=Ui.Since(start.Ui), Write=Write.Since(start.Write)};
    }
}

// One collector per video stream. Never attribute a whole stream to the app that happens to be open at exit.
internal sealed class PlayJournal(Guid session, Phone phone, Plan plan, string? initial, int display, PlayerMode mode = default, SessionLatency? latency = null)
{
    internal static readonly PlayHistory Store = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "history"));
    internal static readonly PlayHistory Wireless = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "history-wifi"));
    internal static readonly PlayHistory GpuUsb = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "history-gpu-usb"));
    internal static readonly PlayHistory GpuWifi = new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BDuongStacks", "history-gpu-wifi"));
    internal static PlayHistory For(bool wifi,bool sharp) => wifi ? sharp ? GpuWifi : Wireless : sharp ? GpuUsb : Store;
    FilterState? filter;
    readonly bool initialMotion = Glass.Motion;
    bool mixedMotion;
    string? package = initial;
    string? packageKey = initial==null ? null : Profiles.Key(initial);
    int hz = display;
    string texture = "";
    readonly List<Sample> samples = new(128);
    readonly List<(string App, PlayRun Run)> ready = [];
    double started, ended, peak, first, last;
    Latency? response;
    readonly TimingWindow segmentResponses=new();
    long segmentStart;
    // Only explicit probes arrive here. Both the press and the observed change
    // must belong to this segment. Commit them at the next verified report.
    internal void RecordResponse(long pressedAt,double milliseconds)
    {
        if (samples.Count>0 && pressedAt>=segmentStart)
            segmentResponses.Observe(milliseconds);
    }
    double? echo;
    bool mixed;
    InputHealth? mouse, lastInput;
    bool changedMouse;
    int segment,videoRun;
    (long Ui,long Write,long Raw)? mark;
    // A cursor per video report, never per input event. Keep the first
    // cursor inside the last 120 seconds, excluding the boundary report.
    readonly Queue<(double At,long Raw,long? Queue)> recent=new(242);
    long lastRaw;
    double? lastMotion;
    InputHealth? counters;
    readonly List<PlayCheckpoint> checkpoints = new(3);
    readonly Queue<double> intervals=new(120);
    long previousEnd;
    bool continuous=true;
    double windowDuration;

    internal void Interrupt()
    {
        CloseSegment();
        mixed = true;
    }

    internal void Observe(string? app, int refresh)
    {
        if (app == package && refresh == hz) return;
        CloseSegment();
        package = app; hz = refresh;
        packageKey = app==null ? null : Profiles.Key(app);
        mixed = true;
    }

    internal void Add(Live value, double seconds,JournalTimings? clocks=null)
    {
        // Focus polling is asynchronous. Live expires its evidence even when
        // the next ADB query is still pending. Never fill that gap retroactively.
        if (packageKey==null || value.FocusKey!=packageKey)
        {
            if (samples.Count>0) Interrupt();
            else mixed=true;
            return;
        }
        if (mode.Sharp)
        {
            if (value.Mode!=mode || value.Filter is not {Ready:true} state || state.Strength is <0 or >100)
            {
                if (samples.Count>0) Interrupt();
                filter=null;
                return;
            }
            var effective=state.Effective();
            if (samples.Count>0 && effective!=filter) Interrupt();
            filter=effective;
        }
        if (value.Size != texture)
        {
            if (samples.Count > 0) { CloseSegment(); mixed = true; }
            texture = value.Size;
        }
        if (package == null || value.Stats == null || value.Size.Length == 0) return;
        if (samples.Count > 0 && (seconds < ended || seconds - ended > 5)) Interrupt();
        if (samples.Count == 0)
        {
            segmentStart=System.Diagnostics.Stopwatch.GetTimestamp();
            segment++;
            videoRun=value.VideoRun;
            mark=clocks?.Mark();
            lastRaw=mark?.Raw ?? 0;
            counters=value.Input;
            started = seconds;
            first = value.Temp;
            latency?.RotateCombatSegment(true);
        }
        mixedMotion |= initialMotion != Glass.Motion;
        // Count actual contiguous source intervals. A good global average
        // cannot make up for 120 reports spread over three minutes.
        bool timed=value.StartTicks!=0 || value.EndTicks!=0;
        double interval=timed ? System.Diagnostics.Stopwatch.GetElapsedTime(value.StartTicks,value.EndTicks).TotalSeconds
            : samples.Count==0 ? 1 : seconds-ended;
        // Seconds and journal duration use the first sample as the anchor.
        // Encoder warm-up before that sample is not part of the session.
        if (samples.Count==0 && interval>1.5) interval=1;
        if (samples.Count>0 && (previousEnd!=value.StartTicks || seconds<=ended) ||
            interval is <.5 or >1.5)
        {
            continuous=false;
            intervals.Clear();
            windowDuration=0;
        }
        previousEnd=value.EndTicks;
        if (interval is >=.5 and <=1.5)
        {
            if (intervals.Count==120) windowDuration-=intervals.Dequeue();
            intervals.Enqueue(interval);
            windowDuration+=interval;
            if (intervals.Count==120 && windowDuration is <114 or >126) continuous=false;
        }
        samples.Add(value.Stats);
        peak = Math.Max(peak, value.Temp);
        last = value.Temp;
        ended = seconds;
        if (value.Usb is { ValidProbe: true } probe && value.UsbAge <= seconds - started)
            echo = Math.Max(echo ?? 0, probe.P95);
        if (value.Transport == "wifi" && value.Wifi is { ValidProbe: true } wlan &&
            value.WifiAge >= 0 && value.WifiAge <= seconds - started)
            echo = Math.Max(echo ?? 0, wlan.P95);
        response=segmentResponses.Snapshot();
        var input=value.Input;
        if (clocks is { } active && mark!=null)
        {
            long rawCursor=active.Raw.Mark();
            if (rawCursor!=lastRaw) lastMotion=seconds;
            lastRaw=rawCursor;
            while (recent.Count>=241 || recent.TryPeek(out var firstMark) && seconds-firstMark.At>120)
                recent.Dequeue();
            recent.Enqueue((seconds,rawCursor,active.Queue?.Mark()));
        }
        else { recent.Clear(); lastMotion=null; }
        // Never reuse a rolling snapshot on a filter, app or size boundary.
        // The first report establishes a cursor, excluding the transition.
        if (mode.Sharp || mixed || segment>1)
            input=input is { Setup:not null } fresh && mark is { } start && counters is { } origin
                ? clocks?.Fresh(fresh,start)?.SegmentSince(origin) : null;
        if (value.Input is { Setup: not null, Frames: > 0 } current)
        {
            if (lastInput != null && (lastInput.Rate != current.Rate || lastInput.Setup != current.Setup ||
                current.Frames < lastInput.Frames || current.CameraResets<lastInput.CameraResets))
                changedMouse = true;
            lastInput=current;
            mouse=input;
        }
        else if (mode.Sharp || mixed || segment>1) mouse=null;
        int minute = SessionReview.Due(ended - started + 1, samples.Count, checkpoints.LastOrDefault()?.Minute ?? 0);
        if (minute != 0 && intervals.Count==120 && windowDuration is >=114 and <=126)
        {
            var window = PlaybackStats.Calculate(samples.TakeLast(120), null, null)!;
            Latency? raw=null,queue=null;
            bool measured=!changedMouse && value.Input?.Setup!=null && counters!=null && recent.Count>0;
            if (clocks is { } source && recent.TryPeek(out var baseMark))
            {
                if (measured) raw=source.Raw.Since(baseMark.Raw,1);
                if (baseMark.Queue is long cursor) queue=source.Queue?.Since(cursor,30);
            }
            checkpoints.Add(new(minute, window, last, value.Pc,
                queue?.P95, raw is { Count:>=100 } ? raw.P95 : null,
                measured ? Math.Max(0,value.Input!.CameraResets-counters!.CameraResets) : null)
                {
                    WindowSeconds=windowDuration,
                    RawSamples=measured ? raw?.Count ?? 0 : null,
                    RawAgeSeconds=measured && lastMotion.HasValue ? Math.Max(0,seconds-lastMotion.Value) : null,
                    QueueSamples=queue?.Count
                });
        }
        if (samples.Count >= 21600) CloseSegment();
    }

    void CloseSegment()
    {
        var combat = samples.Count > 0 ? latency?.RotateCombatSegment(false) : null;
        if (package != null && samples.Count >= 30)
        {
            var stats = PlaybackStats.Calculate(samples, first, last)!;
            var run = new PlayRun(session, DateTimeOffset.UtcNow, phone, hz, plan,
                texture.Replace(" × ", "x"), (int)Math.Round(ended - started + 1), stats, peak, echo, response, mode)
            {
                Segment=segment, Stream=videoRun,
                Continuous = continuous,
                Build = typeof(App).Assembly.GetName().Version,
                Gpu=GpuPlayback.From(filter),
                Checkpoints = checkpoints.Count > 0 ? checkpoints.ToArray() : null,
                GlassMotion = mixedMotion ? null : initialMotion,
                Mouse = !changedMouse && MousePolicy.Valid(mouse) ? mouse : null,
                Combat = changedMouse ? null : combat?.Moving,
                Scoped = changedMouse ? null : combat?.Scoped,
                Endurance = SustainedPlay.Measure(samples, ended - started + 1, first, last)
            };
            if (run.Useful)
            {
                if (ready.Count == 24) ready.RemoveAt(0);
                ready.Add((package, run));
            }
        }
        lastInput = mouse = null; changedMouse = false;
        segmentResponses.Reset();
        recent.Clear(); lastMotion=null; counters=null; mark=null;
        intervals.Clear(); previousEnd=0; continuous=true; windowDuration=0;
        checkpoints.Clear(); samples.Clear(); response = null; echo = null; peak = 0;
    }

    internal async Task Save(string serial, Action<string> note, PlayHistory? store = null)
    {
        CloseSegment();
        if (ready.Count == 0) return;
        try
        {
            await Task.Run(() =>
            {
                foreach (var item in ready) (store ?? For(false,mode.Sharp)).Append(serial, item.App, item.Run);
            });
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        { note("Không lưu được lịch sử phiên này. Video và bộ phím không bị ảnh hưởng."); }
    }
}
