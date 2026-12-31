using BDuong;
using System.IO;

namespace BDuongStacks;

// The video process and the touch socket fail independently. Losing only the
// socket keeps the picture, blocks input, and swaps in a fresh control server.
internal partial class Session
{
    static readonly int[] ReopenDelays = [0, 500, 1500, 3000];
    readonly RecoveryBudget channelBudget = new(5, 120_000);
    CancellationTokenSource? channelLife;
    Task? reopening;
    int channelEpoch;
    bool Reopening => reopening is { IsCompleted: false };

    // Gestures a dead server may have left open, by phone. Shared by later sessions in
    // this process because a cable may return after recovery gave up. Memory and UI thread only.
    static readonly Dictionary<string, (Contact[] Points, int Width, int Height)> unlifted = [];

    void Remember(TouchLink dead)
    {
        if (dead.Unlifted() is { Points.Length: > 0 } lost) unlifted[device.Serial] = lost;
    }

    // Before any new input. Never replay a press or a movement.
    void Settle(TouchLink fresh)
    {
        if (!unlifted.TryGetValue(device.Serial, out var lost)) return;
        fresh.QueueContacts(lost.Points, lost.Width, lost.Height);
        if (!fresh.Failed) unlifted.Remove(device.Serial);
    }

    TouchLink CreateChannel(Options o)
    {
        TouchLink? channel = null;
        channel = new(device.Serial, inputSession, message => ui.BeginInvoke(() => ChannelLost(channel!, message, o)),
            device.Wireless, choice!.Settings.FastCable(device))
        {
            ScopedWindow = device.Wireless && o.WifiAimAuto && o.FpsGame ? new() : null
        };
        return channel;
    }

    async Task<TouchLink> OpenChannel(Options o, CancellationToken token)
    {
        var channel = CreateChannel(o);
        try
        {
            await channel.Open(token);
            // A failure before the caller owns the channel has no owner to notify.
            if (channel.Failed) throw new IOException("Kênh cảm ứng đóng ngay khi mở.");
            channelBudget.Opened(Environment.TickCount64);
            return channel;
        }
        catch { await channel.DisposeAsync(); throw; }
    }

    void ChannelLost(TouchLink broken, string message, Options o)
    {
        if (stopping || channelBroken || Reopening || broken != link || channelLife is not { IsCancellationRequested: false } life) return;
        overlay?.Suspend();
        CrashGuard.Log?.Event("touch-channel", "lost", channelBudget.Used + 1);
        if (broken.Blocked || !channelBudget.Spend(Environment.TickCount64)) { AbandonChannel(message); return; }
        note(message + " Đang mở lại, video vẫn chạy.");
        reopening = ReopenChannel(broken, message, o, life.Token);
    }

    async Task ReopenChannel(TouchLink broken, string message, Options o, CancellationToken token)
    {
        try
        {
            await broken.DisposeAsync();
            Remember(broken);
            foreach (int delay in ReopenDelays)
            {
                await Task.Delay(delay, token);
                using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
                limit.CancelAfter(TimeSpan.FromSeconds(8));
                TouchLink fresh;
                try { fresh = await OpenChannel(o, limit.Token); }
                catch (Exception e) when (!token.IsCancellationRequested)
                {
                    CrashGuard.Log?.Write("touch-reopen", e);
                    continue;
                }
                if (token.IsCancellationRequested) { await fresh.DisposeAsync(); return; }
                Settle(fresh);
                link = fresh;
                // Its failure notice was ignored if it ran before the assignment.
                if (fresh.Failed) { await fresh.DisposeAsync(); continue; }
                channelEpoch++;
                overlay?.Resume(fresh);
                CrashGuard.Log?.Event("touch-channel", "reopened", channelBudget.Used);
                note("Đã mở lại kênh cảm ứng. Nhấn lại phím để tiếp tục.");
                return;
            }
            AbandonChannel(message);
        }
        catch (Exception) when (token.IsCancellationRequested) { }
        catch (Exception e)
        {
            // Never leave the overlay waiting for a channel that is not coming.
            CrashGuard.Log?.Write("touch-reopen", e);
            AbandonChannel(message);
        }
    }

    void AbandonChannel(string message)
    {
        CrashGuard.Log?.Event("touch-channel", "abandoned", channelBudget.Used);
        note(message + " Đang dùng điều khiển mặc định.");
        channelBroken = true;
        Detach();
    }
}
