namespace BDuong;

// Session-local USB adjustment. Count only busy PC samples which coincide with
// mild drops in a moving 120 Hz stream. Keep the normal severe/thermal policy.
public sealed class CableFrameGuard
{
    uint history;
    int count;
    double last;
    bool tried;
    Plan? original, proposed;

    public void ResetWindow()
    {
        history = 0;
        count = 0;
    }

    public Plan? Observe(Device device, Phone phone, Options o, Plan current, Sample frame,
        PcLoad? host, double seconds, bool excluded, bool idle)
    {
        long total = (long)frame.Rendered + frame.Skipped;
        if (tried || excluded || !double.IsFinite(seconds) || seconds < 0 ||
            device is not { Online:true, UsbCandidate:true, Wireless:false } || o.Wireless ||
            !o.UseOverlay || !o.FpsGame || !(o.Competition || o.UsbFast) ||
            !(VideoPolicy.LowDelay(o.Preset) || o.SmartFps && o.Preset==VideoPreset.Auto) ||
            o is not { Record:false, Fps:0, Size:0, Mbps:0, Suggestion:null } ||
            current is not { Fps:120, Size:>=1280 } || phone.BatteryC>=43 ||
            host is not { Samples:>0, Cpu:>=0 and <=100, Gpu:null or (>=0 and <=100) } ||
            total is <105 or >130 || frame.Skipped<0 || frame.Skipped>=total*.05)
        {
            ResetWindow();
            return null;
        }
        if (count!=0 && seconds-last is <.5 or >2.5) ResetWindow();
        last = seconds;
        bool strained = frame.Skipped>=total*.02 && (host.Cpu>=80 || host.Gpu>=90);
        history = ((history<<1) | (strained ? 1u : 0u)) & 0xffffff;
        count = Math.Min(24,count+1);
        if (!idle || !strained || seconds<30 || count<24 ||
            System.Numerics.BitOperations.PopCount(history>>12)<5 ||
            System.Numerics.BitOperations.PopCount(history & 4095)<5) return null;
        var lower = current.UnderLoad(phone,o,false);
        if (lower.Fps!=120 || lower.Size<=0 || lower.Size>=current.Size) return null;
        tried = true;
        original = current;
        return proposed = lower with { Audio=current.Audio };
    }

    public Plan? CompleteStart(Plan current, bool failed)
    {
        if (current!=proposed) return null;
        var retry = failed ? original : null;
        original = proposed = null;
        return retry;
    }
}
