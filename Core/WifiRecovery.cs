namespace BDuong;

// A hot battery is temporary. A per-game/network profile, an explicit
// choice or a measured limit must remain authoritative for the session.
public sealed record WifiCeiling(Plan Limit, bool Thermal = false)
{
    public static WifiCeiling? AtStart(Phone phone,Options options,Plan selected) =>
        WifiGuide.Eligible(options) ? new(selected,options.Fps==0 && phone.BatteryC>=43 &&
            selected.Fps<=60 && selected==Plan.Pick(phone,options)) : null;

    public Plan Current(Phone phone,Options options,double freshC)
    {
        if (!Thermal || freshC is not (>0 and <40) || options.Fps!=0 || !WifiGuide.Eligible(options))
            return Limit;
        var normal=Plan.Pick(phone with {BatteryC=freshC},options);
        return normal.Fps>Limit.Fps ? normal : Limit;
    }
}

// Per-session trial, never persisted. Keep a known working plan for a failed
// stream open. A failed upgrade cannot chase a fluctuating link indefinitely.
public sealed class WifiRecovery
{
    Plan? baseline, proposed;
    int rateSteps, imageSteps;
    int thermalCuts;
    const int MaxThermalCuts=2;
    bool blocked;
    bool raising;
    public Plan? FailedPlan { get; private set; }
    public string? TrialLimit => blocked ? "giữ mức an toàn sau lần thử không ổn định" :
        thermalCuts>MaxThermalCuts ? "pin nóng nhiều lần, giữ mức an toàn đến hết phiên" :
        imageSteps>=2 ? "đã thử hai mức chất lượng, giữ đến hết phiên" : null;

    public string? LimitHint(Plan current,Plan ceiling)
    {
        string? reason=TrialLimit;
        if (reason==null || current==ceiling) return reason;
        string actual=$"{current.Size} px, {current.Mbps} Mbps";
        if (current.Fps!=ceiling.Fps || current.Size>ceiling.Size || current.Mbps>ceiling.Mbps)
            return $"{reason} · trần {current.Fps} FPS, {actual}";
        return $"{reason} · {actual} · mục tiêu {ceiling.Size} px, {ceiling.Mbps} Mbps";
    }

    // A safety restart ends the old trial. A new stream must independently
    // pass all stability and RTT checks. Never forgive a failed upgrade.
    public void ThermalCut()
    {
        thermalCuts++;
        baseline=proposed=null;
        raising=false;
        rateSteps=imageSteps=0;
    }

    public Plan? Higher(Plan current, Plan ceiling, Options o, bool stable,
        bool healthyRtt, bool congested, bool idle, bool slowFilter, bool cooledStart=false)
    {
        if (!stable || !healthyRtt || !idle || congested || blocked || thermalCuts>MaxThermalCuts || imageSteps>=2 ||
            slowFilter || ceiling.Codec != current.Codec || ceiling.Hardware != current.Hardware ||
            ceiling.Audio!=current.Audio || raising && proposed!=current)
            return null;
        // Restore image size first after a 1280 -> 960 competitive trial.
        // This leaves only the bitrate to recover on the second attempt.
        if (current==proposed && current is { Fps:120, Size:960, Mbps:>=10 } &&
            ceiling is { Fps:120, Size:>=1280 } && current.Mbps<=ceiling.Mbps &&
            o.Fps==0 && WifiGuide.Eligible(o) &&
            (rateSteps>0 || !raising && baseline is { Fps:120, Size:1280, Mbps:12 } && o.UsesWifiProfile &&
             o.WifiMode is WifiMode.Competitive or WifiMode.CompetitiveHd))
            return current with { Size=1280 };
        // Standard Auto can start at 1920/60 while the cool FPS plan
        // is 1600/120. Fit the frame within the new ceiling on the first
        // rate step. Never increase resolution or bitrate on this restart.
        var basis=cooledStart && o.Fps==0 && current.Fps<ceiling.Fps
            ? current with {Size=Math.Min(current.Size,ceiling.Size),Mbps=Math.Min(current.Mbps,ceiling.Mbps)}
            : current;
        var step = WifiGuide.StepUp(basis, ceiling, o);
        if (step == null) return null;
        // Each restart creates fresh timing windows in Session.Play. Let
        // 30 → 45 → 60 → 90 → 120 finish before spending image trials.
        if (step.Fps>current.Fps) return rateSteps<4 && imageSteps==0 ? step : null;
        if (imageSteps>0 && step.Mbps<=current.Mbps) return null;
        return current.Fps == 120 && step.Mbps > current.Mbps
            ? step with { Mbps = Math.Min(step.Mbps, current.Mbps + 2) } : step;
    }

    public void Begin(Plan current, Plan candidate, bool upgrade)
    {
        if (current == candidate) return;
        baseline = current;
        proposed = candidate;
        raising = upgrade;
        if (upgrade)
        {
            if (candidate.Fps>current.Fps) rateSteps++;
            else imageSteps++;
        }
        else if (rateSteps+imageSteps>0) blocked = true;
    }

    public Plan? FailedStart(Plan current)
    {
        if (baseline == null || current != proposed) return null;
        var prior = baseline;
        FailedPlan = current;
        blocked = true;
        baseline = proposed = null;
        raising = false;
        return prior;
    }

    public Plan? RejectUnstable(Plan current, double seconds)
    {
        if (!raising || !double.IsFinite(seconds) || seconds is < 0 or > 90) return null;
        return FailedStart(current);
    }

    public static bool FilterBusy(int? p95Us, int fps) =>
        fps > 0 && p95Us is > 0 && p95Us.Value >= 180000d / fps;
}
