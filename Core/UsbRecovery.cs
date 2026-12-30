namespace BDuong;

// Only unwind actual automatic USB size cuts in this session. Picking a
// fresh default here could override a deliberately low starting resolution.
public sealed class UsbRecovery
{
    readonly Stack<(Plan From, Plan To)> reductions = new(2);
    Plan? rollback, trial;
    int attempted;
    bool blocked;

    static bool Eligible(Device d, Options o) =>
        d is { Online:true, UsbCandidate:true, Wireless:false } &&
        o is { Wireless:false, Fps:0, Size:0, Mbps:0, Record:false, Suggestion:null, UseOverlay:true }
        && (o.FpsGame && o.SmartFps || VideoPolicy.LowDelay(o.Preset));

    public void Reduced(Device d, Options o, Plan from, Plan to)
    {
        if (!Eligible(d,o) || blocked || from.Fps!=to.Fps || from.Size<=to.Size || to.Size<=0 ||
            from.Mbps<to.Mbps || from.Codec!=to.Codec || from.Hardware!=to.Hardware || from.Audio!=to.Audio) return;
        if (attempted>0) { blocked=true; return; }
        if (reductions.Count>=2 || reductions.TryPeek(out var last) && last.To!=from) reductions.Clear();
        reductions.Push((from,to));
    }

    public Plan? TryRaise(Device device, Options o, Plan current, Plan ceiling, bool stable, bool idle)
    {
        if (!stable || !idle || blocked || attempted>=2 || !Eligible(device,o) ||
            !reductions.TryPeek(out var step) || step.To!=current ||
            ceiling.Fps!=current.Fps || ceiling.Size<step.From.Size || ceiling.Mbps<step.From.Mbps) return null;
        reductions.Pop();
        attempted++;
        rollback=current;
        return trial=step.From;
    }

    public Plan? Reject(Plan current)
    {
        if (trial!=current) return null;
        blocked=true;
        trial=null;
        return rollback;
    }
}
