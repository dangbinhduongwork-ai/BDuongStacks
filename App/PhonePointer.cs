using BDuong;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Text;

namespace BDuongStacks;

// The arrow Android draws for one control channel. Closing the channel removes it as well.
internal sealed class PhonePointer(string serial, TouchLink link)
{
    // One process on the phone checks the permission, waits until Android has made the device,
    // then repeats every report back. cat ends with the device, getevent would keep spinning.
    const string Script = "[ -w /dev/uhid ] || { echo no; exit; }; echo ok; n=0; while [ $n -lt 60 ]; do " +
        "p=$(getevent -p 2>/dev/null | grep -B1 -F '\"" + PhoneCursor.Name + "\"' | grep -o '/dev/input/event[0-9]*' | tail -n 1); " +
        "[ -n \"$p\" ] && { echo \"ready $(getprop ro.product.cpu.abilist64)\"; exec cat \"$p\"; }; " +
        "n=$((n+1)); sleep 0.05; done; echo none";
    // Long enough for a normal answer, short enough for a click during a stall of the link.
    const int PatienceMs = 40;
    readonly System.Threading.Lock gate = new();
    Process? watcher;
    TaskCompletionSource? quiet;
    // What the writer has sent on this channel, and the last point the phone repeated.
    bool exists;
    uint sent, heard;
    (int X, int Y) at = (-1, -1);
    long movedAt;
    int turn;
    volatile bool live, ended;

    internal bool Live => live;
    internal bool Ended => ended;
    // Android was asked for the device. It worked at least once.
    internal bool Created { get; private set; }
    internal bool Worked { get; private set; }
    // The arrow is on the screen once the first report has come back.
    internal bool Shown => live && Volatile.Read(ref heard) != 0;

    internal void Start() => Task.Run(Watch);

    async Task Watch()
    {
        Process? process = null;
        try
        {
            process = Android.Start("adb", ["-s", serial, "exec-out", Script]);
            process.BeginErrorReadLine();
            lock (gate)
            {
                watcher = process;
                if (ended) return;
            }
            var stream = process.StandardOutput.BaseStream;
            if (await Line(stream) != "ok") return;
            lock (gate)
            {
                if (ended) return;
                Created = true;
                link.Queue(PhoneCursor.Create());
            }
            if ((await Line(stream)).Split(' ') is not ["ready", var wide]) return;
            lock (gate)
            {
                if (ended) return;
                live = Worked = true;
            }
            var echo = new CursorEcho(wide.Length > 0);
            var block = new byte[2048];
            for (int count; (count = await stream.ReadAsync(block)) > 0;)
                if (echo.Read(block.AsSpan(0, count))) Heard(echo.Last);
        }
        catch (Exception e) when (e is IOException or InvalidOperationException or Win32Exception) { }
        finally
        {
            Stop();
            lock (gate) watcher = null;
            process?.Dispose();
        }
    }
    // Binary data follows these lines, so read no further than the line break.
    static async Task<string> Line(Stream stream)
    {
        var text = new StringBuilder();
        var one = new byte[1];
        while (text.Length < 200 && await stream.ReadAsync(one) == 1 && one[0] != '\n')
            if (one[0] != '\r') text.Append((char)one[0]);
        return text.ToString();
    }
    void Heard(uint point)
    {
        lock (gate)
        {
            Volatile.Write(ref heard, point);
            if (sent == point) quiet?.TrySetResult();
        }
    }

    // Only the newest point matters. Skip one while anything else waits for the channel. The
    // overlay asks again a moment later, so the arrow always reaches the last position.
    internal bool Move(int x, int y)
    {
        lock (gate)
        {
            if (!live || at == (x, y) || !link.Idle || Stopwatch.GetElapsedTime(movedAt).TotalMilliseconds < 7) return false;
            at = (x, y);
            movedAt = Stopwatch.GetTimestamp();
            link.Queue(PhoneCursor.Report(x, y, ++turn));
            return true;
        }
    }

    // The channel's only writer calls this in order, just before each raw message.
    internal void Writing(ReadOnlySpan<byte> message)
    {
        lock (gate)
            switch (message[0])
            {
                case 12: (exists, sent) = (true, 0); Volatile.Write(ref heard, 0); break;
                case 13: sent = PhoneCursor.Key(message); break;
                case 14: exists = false; break;
            }
    }
    internal bool Unheard => exists && sent != Volatile.Read(ref heard);

    // A report that reaches Android after a finger cancels that finger. Hold the press until the
    // phone has repeated the last report. When the link stalls, remove the device first: scrcpy
    // finishes that before it reads the press, so no report is left to do harm.
    internal async ValueTask<byte[]?> BeforePress()
    {
        Task answer;
        lock (gate)
        {
            if (!Unheard) return null;
            quiet = new(TaskCreationOptions.RunContinuationsAsynchronously);
            answer = quiet.Task;
        }
        await Task.WhenAny(answer, Task.Delay(PatienceMs)).ConfigureAwait(false);
        lock (gate)
        {
            quiet = null;
            if (!Unheard) return null;
            exists = live = false;
            ended = true;
            return PhoneCursor.Destroy();
        }
    }

    internal void Stop()
    {
        lock (gate)
        {
            if (!ended)
            {
                ended = true;
                live = false;
                if (Created) link.Queue(PhoneCursor.Destroy());
            }
            try { watcher?.Kill(); }
            catch (Exception e) when (e is InvalidOperationException or Win32Exception) { /* Already gone. */ }
        }
    }
}
