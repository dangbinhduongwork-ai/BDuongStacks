using System.Diagnostics;

namespace BDuong;

// Input speed belongs to the raw stream. An early flush on a button edge only
// consumes displacement. It must not change the speed of the following packet.
public sealed class LookFrames(int targetFps, long frequency = 0)
{
    public int Rate { get; } = Math.Clamp(targetFps, 60, 240);
    readonly double units = 120d / (frequency > 0 ? frequency : Stopwatch.Frequency);
    long? previous;
    long groupStart;
    int reports, recentBurst;
    double cadence, groupElapsed, span, samples;
    int coldX,coldY,coldCount,remaining,coldDpi;
    readonly (int X,int Y)[] cold=new (int,int)[32];
    const double InitialInterval = 120d / 1000;
    double fallbackInterval=InitialInterval;
    double recentInterval;
    int consistentPolls;
    long measuredAt;
    // Poll intervals are in units of 1/120 s. Subtract the time needed
    // to fill a known drain before deciding whether motion actually stopped.
    // Longer than one 125 Hz report even with rounding. Compare the
    // residual gap, not the total drain duration, to the valid poll range.
    const double IdleInterval=1.06;
    const double MaxPollAge=120;
    double finePoll;
    long fineMeasuredAt;
    int fineIntervals;
    double estimatedPath,estimatedY,estimatedDistance,estimatedDuration;
    int startX,startY;
    bool provisional, reversedCold;
    MouseFeel coldFeel;
    double missingX,missingY;
    double path, pathY, distance, duration, x, y, tailX, tailY;
    public bool HasTail => tailX != 0 || tailY != 0;
    bool timed, adaptive, smoothAxes;
    double peakSpeed;
    readonly (double X, double Y)[] turns = new (double, double)[7];
    (double X, double Y) peakX, peakY;
    (double X, double Y) corner;
    int turnCount;
    bool xLast;
    double travel, priorDx, priorDy, possibleDrain;
    int priorDpi, fineGroup, lastDrain;

    // Integral of a continuous gain curve in physical mm. Subtracting
    // endpoints preserves displacement across packet splits and button edges.
    internal static double FineDistance(double mm)
    {
        if(mm<=.15) return .7*mm;
        if(mm>=.75) return mm-.135;
        double ramp=mm-.15;
        return .7*mm+.25*ramp*ramp;
    }

    double FineGain(int dx,int dy,int dpi,long ticks,int batch)
    {
        double length2=(double)dx*dx+(double)dy*dy;
        double dot=priorDx*dx+priorDy*dy;
        double gap=previous.HasValue ? (ticks-previous.Value)*units : 0;
        // WM_INPUT may arrive without a batch marker. A short drain followed
        // by a similar batch gap is not a fresh stroke at low polling rates.
        if (gap>16 || gap<0 || batch!=0 || priorDpi!=dpi) lastDrain=0;
        int count=batch>0 ? batch : batch==0 ? Math.Max(1,Math.Max(lastDrain,fineGroup)) : 1;
        // One standalone WM_INPUT between two drains must not erase the
        // most recent burst size. Forget it after the next boundary.
        if (batch==0 && gap is >=.012 and <=16 && priorDpi==dpi) lastDrain=fineGroup;
        fineGroup=batch==0 ? (gap is >=0 and <.012 ? Math.Min(64,fineGroup+1) : 1) : 0;
        if (priorDpi!=dpi || previous==null || gap<0 || (ticks-fineMeasuredAt)*units>MaxPollAge)
        {
            finePoll=0;
            fineIntervals=0;
        }
        double pause=gap-(count-1)*finePoll;
        bool reliable=fineIntervals>=4;
        // A single 125 Hz report can arrive 1–2 ms late and the next one
        // correspondingly early. Keep that jitter inside the current stroke.
        // Do not multiply the tolerance by the size of a buffered read.
        double stop=count==1 && finePoll>=.7 ? 1.26 : IdleInterval;
        bool idle=reliable && batch>=0 && pause>=stop;
        if (batch>=0 && !idle && (batch>0 || count==1) && gap/count is >=.012 and <1.26)
        {
            double interval=gap/count;
            bool similar=Math.Abs(interval-finePoll)<=finePoll*.25 ||
                count==1 && finePoll>=.7 && interval>=.7;
            fineIntervals=similar ? Math.Min(fineIntervals+1,4) : 1;
            finePoll=similar && count==1 ? finePoll+.25*(interval-finePoll) : interval;
            fineMeasuredAt=ticks;
        }
        else if (batch==0) fineIntervals=0;
        bool reset=priorDpi!=dpi || previous==null || gap<0 || idle || (gap>16 && !reliable) ||
           (dot<0 && dot*dot>=.5*length2*(priorDx*priorDx+priorDy*priorDy));
        // Delay only the decision about stroke length. The first packet is
        // sent at once, even if this is the first unmarked drain of a stroke.
        double carry=possibleDrain;
        possibleDrain=!reset && batch==0 && gap/count>=4.8 ? travel : 0;
        if (reset || gap/count>=4.8) travel=0;
        else if (batch==0 && gap<.012) travel+=carry;
        previous=ticks;
        priorDpi=dpi;
        priorDx=dx; priorDy=dy;
        if(travel>=.75) return 1;
        double mm=Math.Sqrt(length2)*25.4/dpi;
        double start=travel;
        travel+=mm;
        return (FineDistance(travel)-FineDistance(start))/mm;
    }
    public void Add(int dx, int dy) { x += dx; y += dy; }

    // A group becomes readable once its LAST report arrives. The time
    // since the preceding group therefore belongs to this group, whose
    // length we only know at the next boundary. Use completed groups for
    // gain, without buffering movement or changing dispatch timestamps.
    double MotionInterval(long ticks,int batch)
    {
        // Positive marks the first report in a known OS batch, -1 a
        // continuation. Never use the drain loop's CPU time as mouse speed.
        if (batch<0 && previous.HasValue) return cadence;
        double gap = previous.HasValue ? (ticks - previous.Value) * units : 0;
        previous = ticks;
        if (recentInterval>0 && (ticks-measuredAt)*units is >=0 and <=MaxPollAge &&
            gap-(Math.Max(1,batch)-1)*recentInterval>=IdleInterval &&
            (batch>0 || reports==1 && recentBurst==0 && groupElapsed>0))
        {
            recentBurst=0;
            reports=batch>0 ? 0 : 1;
            groupStart=ticks;
            groupElapsed=cadence=span=samples=0;
            return -1;
        }
        if (batch>0)
        {
            reports=0;
            if (gap<0 || gap>16 || gap/batch>4)
            {
                cadence=0;
                return -1;
            }
            return cadence=gap/batch;
        }
        // Fallback for foreground WM_INPUT without OS batch boundaries.
        // Separate 8 kHz reports (125 us) from a fast queue drain.
        if (reports > 0 && gap is >= 0 and < .012 && reports < 64)
        {
            reports++;
            return cadence;
        }
        double elapsed = (ticks - groupStart) * units;
        int completed = reports;
        double interval = reports==0 ? 0 : groupElapsed / reports;
        bool warming = reports>0 && groupElapsed==0;
        if (reports>1) recentBurst = 4;
        else if (recentBurst>0) recentBurst--;
        if (reports==0 || gap < 0 || elapsed > 16 || gap>4 && recentBurst==0 && !warming)
        {
            recentBurst = 0;
            groupElapsed = cadence = span = samples = 0;
            groupStart = ticks;
            reports = 1;
            return gap;
        }
        groupElapsed = elapsed;
        groupStart = ticks;
        reports = 1;
        // Weight whole intervals by the number of reports. A one-report
        // group must not outweigh a long burst at high polling rates.
        if (interval is >= .012 and <= 1.05)
        {
            double keep = recentBurst>0 ? .875 : 0;
            span = span * keep + interval * completed;
            samples = samples * keep + completed;
            cadence = span / samples;
        }
        else if (interval>1) cadence = span = samples = 0;
        if (warming)
        {
            if (completed>1 && elapsed/completed is >=.012 and <=1.05)
                fallbackInterval=elapsed/completed;
            if (completed!=1 || gap>4) return 0;
            provisional=true;
            return gap;
        }
        return interval>1 ? interval : cadence;
    }

    // Replay only the gain estimator. The original reports were already sent.
    // Keep the first report's gain, and account for distance on each axis,
    // rather than assuming that all reports have identical magnitudes.
    (double X,double Y) Estimate(int dx,int dy,Aim aim,int dpi,MouseFeel feel,bool calibrate,double dt)
    {
        double gain=1;
        // Estimate counts per 1/120 s, with about one reference frame of memory.
        // Ignore an unknown first interval and cap the effect of a burst of queued events.
        if (dt > 0)
        {
            double keep = 1 / (1 + dt);
            distance = distance * keep + Math.Max(Math.Abs((double)dx), Math.Abs((double)dy));
            if (calibrate)
            {
                path = path * keep + (aim.SeparateSpeed ? Math.Abs((double)dx) : Math.Sqrt((double)dx*dx+(double)dy*dy));
                if (aim.SeparateSpeed) pathY = pathY * keep + Math.Abs((double)dy);
            }
            duration = duration * keep + dt;
        }
        double speed = duration > 0 ? distance / Math.Max(duration, .015) : Math.Max(Math.Abs((double)dx), Math.Abs((double)dy));
        if (duration > 0 || feel is MouseFeel.Precision or MouseFeel.Adaptive)
        {
            double reference = speed * aim.ReferenceDpi / dpi;
            adaptive = feel == MouseFeel.Adaptive;
            if (adaptive) peakSpeed = Math.Max(peakSpeed, reference);
            gain = FpsControls.Factor(feel, aim, reference);
        }
        double gainX = gain, gainY = gain;
        if (calibrate)
        {
            double factor = duration>0 ? (120 * 2.54)/(duration*dpi) : 0;
            // Split the base boost on both axes, even when only one curve is fitted.
            // A missing curve contributes a neutral multiplier, not radial acceleration.
            if (aim.SeparateSpeed)
            {
                gainX = AxisGain(path,aim,dpi);
                gainY = AxisGain(pathY,aim,dpi);
            }
            if (aim.ResponseX is { } rx) gainX *= rx.At(path*factor);
            if (aim.ResponseY is { } ry) gainY *= ry.At((aim.SeparateSpeed?pathY:path)*factor);
        }
        return (gainX,gainY);
    }

    void ResetCorrection()
    {
        coldCount=remaining=startX=startY=0;
        estimatedPath=estimatedY=estimatedDistance=estimatedDuration=0;
        fallbackInterval=InitialInterval;
        reversedCold=provisional=false;
        missingX=missingY=0;
    }

    // A button can change the in-game scale between reports. Never apply a
    // correction from before the click at the new sensitivity.
    public void EndGainAdjustment()
    {
        ResetCorrection();
        possibleDrain=0;
        fineGroup=lastDrain=0;
        coldX=coldY=0;
    }

    (double X,double Y) VariableGain(int dx,int dy,Aim aim,int dpi,MouseFeel feel,bool calibrate,long ticks,int batch)
    {
        bool first=previous==null || dpi!=coldDpi || feel!=coldFeel;
        bool pending=provisional, grouped=reports>1;
        provisional=false;
        if (first || ticks<previous) { recentInterval=0; consistentPolls=0; }
        double dt=MotionInterval(ticks,batch);
        // Reuse only a measured polling interval from this stroke or
        // a recent stroke on the same profile. Reject idle spans and
        // samples with no timing. All units here are 1/120 s.
        if (!first && batch>=0 && !provisional && dt is >=.012 and <=1.05 && previous==ticks &&
            (batch>0 || reports==1 && cadence>0))
        {
            consistentPolls=Math.Abs(dt-recentInterval)<=recentInterval*.1 ? Math.Min(4,consistentPolls+1) : 1;
            recentInterval=dt;
            measuredAt=ticks;
        }
        // A single first report can be followed by a whole OS drain. Only
        // refine its speed once a complete adjacent group is available.
        // If motion stops here, the provisional movement stands as sent.
        if (pending)
        {
            if (!first && batch==0 && reports>1 && dt==0)
                provisional=true;
            else if (!first && batch==0 && grouped && dt is >0 and <=4 &&
                     (Math.Sign(dx)*coldX>0 || Math.Sign(dy)*coldY>0))
                path=pathY=distance=duration=0;
            else { coldCount=0; missingX=missingY=0; }
        }
        if (!first && !provisional && dt is >=0 and <=4 && duration>0 && remaining==0)
            return Estimate(dx,dy,aim,dpi,feel,calibrate,dt);
        if (first || dt<0 || dt>4)
        {
            first=true;
            dt=path=pathY=distance=duration=0;
            coldDpi=dpi;
            coldFeel=feel;
        }
        // A near-horizontal sweep often contains zeros and alternating ±1 on
        // Y. Only the reversing axis loses its pending displacement. A full
        // turn, click, DPI change or long gap still cancels both axes.
        bool continuous=!first && (Math.Sign(dx)*coldX>0 || Math.Sign(dy)*coldY>0);
        if (!continuous)
        {
            bool reversed=!first && (dx*coldX<0 || dy*coldY<0);
            ResetCorrection();
            // An OS drain is timestamped at its end, not when motion resumed.
            // Beyond the live window, four matching polls are a one-shot hint
            // for the untimed prefix only. Never refresh measuredAt from it.
            double age=(ticks-measuredAt)*units;
            if (recentInterval>0 && age>=0 && (age<=MaxPollAge || consistentPolls>=4))
                fallbackInterval=recentInterval;
            if (age>MaxPollAge) { recentInterval=0; consistentPolls=0; }
            reversedCold=reversed;
            coldX=Math.Sign(dx);
            coldY=Math.Sign(dy);
        }
        else
        {
            if (dx*coldX<0) { missingX=0; startX=coldCount; }
            if (dy*coldY<0) { missingY=0; startY=coldCount; }
            if (dx!=0) coldX=Math.Sign(dx);
            if (dy!=0) coldY=Math.Sign(dy);
        }
        if (dt>0 && coldCount!=0)
        {
            for (int i=0;i<coldCount;i++)
            {
                var point=cold[i];
                var factor=Estimate(point.X,point.Y,aim,dpi,feel,calibrate,dt);
                if (i>=startX) missingX+=point.X*factor.X;
                if (i>=startY) missingY+=point.Y*factor.Y;
            }
            remaining=16;
            coldCount=0;
        }
        // A cold drain has no timestamps for its individual reports. Keep
        // the first packet unchanged. In the absence of recent evidence
        // assume 1 ms between subsequent reports. Never feed
        // that assumption back into the measured speed or delay a frame.
        double gx,gy;
        if (continuous && dt==0 && duration==0)
        {
            (path,pathY,distance,duration)=(estimatedPath,estimatedY,estimatedDistance,estimatedDuration);
            (gx,gy)=Estimate(dx,dy,aim,dpi,feel,calibrate,fallbackInterval);
            (estimatedPath,estimatedY,estimatedDistance,estimatedDuration)=(path,pathY,distance,duration);
            path=pathY=distance=duration=0;
        }
        else (gx,gy)=Estimate(dx,dy,aim,dpi,feel,calibrate,dt);
        if (continuous && (duration==0 || provisional) && coldCount<cold.Length)
        {
            cold[coldCount++]=(dx,dy);
            missingX-=dx*gx;
            missingY-=dy*gy;
        }
        if (remaining!=0)
        {
            // Bound each adjustment. Never generate a touch on a stationary axis.
            // Spread over four reports, or eight just after a reversal.
            int share=Math.Max(1,remaining-(reversedCold ? 8 : 12));
            double ax=dx==0 ? 0 : Math.Clamp(missingX/((double)share*dx),-.35*gx,.4*gx);
            double ay=dy==0 ? 0 : Math.Clamp(missingY/((double)share*dy),-.35*gy,.4*gy);
            remaining--;
            gx+=ax; gy+=ay;
            missingX-=dx*ax;
            missingY-=dy*ay;
            if (Math.Abs(missingX)+Math.Abs(missingY)<1e-9) ResetCorrection();
        }
        return (gx,gy);
    }

    public void AddTimed(int dx, int dy, Aim aim, long ticks, int effectiveDpi = 0, MouseFeel feel = MouseFeel.Custom,int batch=0)
    {
        if (dx == 0 && dy == 0) return;
        timed = true;
        smoothAxes = feel == MouseFeel.Smooth;
        int dpi=effectiveDpi>0 ? effectiveDpi : aim.MouseDpi;
        bool calibrate = feel == MouseFeel.Custom && (aim.ResponseX != null || aim.ResponseY != null);
        bool variable=calibrate || (aim.Boost > 0 && feel == MouseFeel.Custom) || feel is MouseFeel.Precision or MouseFeel.Adaptive;
        double gainX=1,gainY=1;
        if (variable)
            (gainX,gainY)=VariableGain(dx,dy,aim,dpi,feel,calibrate,ticks,batch);
        else if (feel==MouseFeel.Fine)
            gainX=gainY=FineGain(dx,dy,dpi,ticks,batch);
        // Preserve consecutive reversals and hard turns inside a tick. Ignore
        // sub-pixel noise and avoid an unbounded list of mouse samples.
        if (turnCount < turns.Length && (feel != MouseFeel.Custom || aim.Camera != CameraMode.Existing))
        {
            // A turn may arrive as several small reports even after the main axis
            // stops. Use the last point on a plateau as the start of the return.
            if (Math.Abs(x) >= Math.Abs(peakX.X)) { peakX = (x, y); xLast = true; }
            if (Math.Abs(y) >= Math.Abs(peakY.Y)) { peakY = (x, y); xLast = false; }
            double dot = x * dx + y * dy;
            // A 90° flick often arrives as several one-count packets on a
            // fast mouse. Remember the actual elbow until the next leg is
            // significant. Do not interpolate a diagonal across both legs.
            if (corner != default)
            {
                double ax = x + dx * gainX - corner.X, ay = y + dy * gainY - corner.Y;
                double along = corner.X * ax + corner.Y * ay;
                double across = Math.Abs(corner.X * ay - corner.Y * ax);
                double threshold = 2d * (effectiveDpi > 0 ? effectiveDpi : aim.MouseDpi) / aim.ReferenceDpi;
                if (2 * Math.Abs(along) > across || across == 0) corner = default;
                else if (ax * ax + ay * ay >= threshold * threshold)
                {
                    turns[turnCount++] = corner;
                    x = ax; y = ay;
                    corner = peakX = peakY = default;
                    return;
                }
            }
            // A slight forward drift during a sharp change of direction
            // still forms a corner. Use the same cone for split and single
            // reports. Never delay a flush to wait for more motion.
            bool elbow = dot >= 0 && Math.Abs(x * dy - y * dx) >= 2 * dot;
            if (dot < 0 || elbow || peakX.X * dx < 0 || peakY.Y * dy < 0)
            {
                double unit = (effectiveDpi > 0 ? effectiveDpi : aim.MouseDpi) / (double)aim.ReferenceDpi;
                // Choose the more recent extreme if both axes reverse. Avoid
                // joining two different points into a fictitious diagonal.
                bool rx = Reversed(peakX.X, x + dx * gainX, unit);
                bool ry = Reversed(peakY.Y, y + dy * gainY, unit);
                var vertex = rx && (!ry || xLast) ? peakX : ry ? peakY : default;
                if (vertex == default && (dot < 0 || elbow))
                {
                    double length2 = x * x + y * y;
                    double sample2 = (double)dx * dx + (double)dy * dy;
                    bool reversal = dot < 0 && dot * dot >= .5 * length2 * sample2;
                    if ((reversal || sample2 >= 4 * unit * unit) && length2 >= 16 * unit * unit)
                        vertex = (x, y);
                    else if (elbow && length2 >= 16 * unit * unit && corner == default)
                        corner = (x, y);
                }
                if (vertex != default)
                {
                    turns[turnCount++] = vertex;
                    corner = default;
                    x -= vertex.X;
                    y -= vertex.Y;
                    peakX = peakY = default;
                }
            }
        }
        x += dx * gainX;
        y += dy * gainY;
    }

    double AxisGain(double counts, Aim aim, int dpi) =>
        duration>0 ? aim.Gain(counts / Math.Max(duration,.015) * aim.ReferenceDpi / dpi) : 1;

    static bool Reversed(double peak, double current, double unit) =>
        Math.Abs(peak) >= 4 * unit && (peak > 0 ? peak - current : current - peak) >= 2 * unit;

    // Allocate the fixed packet budget without heap work. First keep every
    // turn, then cover zone crossings, then smooth the longest remaining step.
    void AllocateMoves(TouchEngine engine, (double X, double Y) axes, Span<int> shares)
    {
        var area = engine.CameraArea;
        int count = turnCount + 1;
        shares[..count].Fill(1);
        if (!area.Usable) return;

        Span<double> spans = stackalloc double[8];
        Span<double> distance = stackalloc double[8];
        double width = 1920 * (area.Right - area.Left), height = 1080 * (area.Bottom - area.Top);
        double scale = engine.RawScale;
        for (int i = 0; i < count; i++)
        {
            var (dx, dy) = i == turnCount ? (x, y) : turns[i];
            if (i == 0) { dx += tailX; dy += tailY; }
            dx = Math.Abs(dx * scale * axes.X);
            dy = Math.Abs(dy * scale * axes.Y);
            spans[i] = Math.Max(dx / width, dy / height);
            distance[i] = Math.Max(dx, dy);
        }
        for (int left = 32 - count; left > 0; left--)
        {
            int best = 0;
            double largestCrossing = .8, longest = 0;
            for (int i = 0; i < count; i++)
            {
                double crossing = spans[i] / shares[i];
                if (crossing > largestCrossing)
                {
                    largestCrossing = crossing;
                    best = i;
                }
                else if (largestCrossing == .8 && distance[i] / shares[i] > longest)
                {
                    longest = distance[i] / shares[i];
                    best = i;
                }
            }
            shares[best]++;
        }
    }

    public void Clear()
    {
        corner = default;
        previous = null;
        finePoll=recentInterval=0;
        consistentPolls=0;
        reports = recentBurst = 0;
        groupStart = 0;
        cadence = groupElapsed = span = samples = 0;
        ResetCorrection();
        travel=priorDx=priorDy=possibleDrain=priorDpi=fineGroup=lastDrain=0;
        peakX = peakY = default;
        path = pathY = distance = duration = x = y = tailX = tailY = peakSpeed = 0;
        adaptive = smoothAxes = false;
        turnCount = 0;
        timed = false;
    }

    public void Flush(TouchEngine engine, double smooth = 0, bool compact = false)
    {
        corner = default;
        peakX = peakY = default;
        // Two-tap FIR, at most one extra tick. Button boundaries flush the full tail.
        double weight = Math.Clamp(smooth, 0, .5);
        // On reversal spend the entire accumulated displacement now, so a stale tail
        // cannot add another frame of travel in the previous direction.
        int budget = 32;
        if(turnCount==0 && x==0 && y==0 && !HasTail){timed=false; peakSpeed=0; return;}
        // All legs of one flush share a single ADS/fire transition sample.
        var axes=engine.AimAxes(smoothAxes ? Rate : 0);
        if (turnCount != 0)
        {
            Span<int> shares = stackalloc int[8];
            AllocateMoves(engine, axes, shares);
            for (int i = 0; i < turnCount; i++)
            {
                var leg = turns[i];
                int share = shares[i];
                budget-=share;
                engine.LookSegment((leg.X + tailX) / 1920d, (leg.Y + tailY) / 1080d, Rate, true, share, compact,axes);
                tailX = tailY = 0;
            }
            turnCount = 0;
            weight = 0;
        }
        double wx = weight, wy = weight;
        if (adaptive || smoothAxes)
        {
            if (adaptive) wx = wy = weight * (1 - Math.Clamp((peakSpeed - 3) / 18, 0, 1));
            // A horizontal correction must not dump a vertical smoothing tail
            // into the same frame (or vice versa) during a diagonal sweep.
            // Reconcile a smaller remainder in this tick. Dropping it on every
            // reversal used to overshoot when the mouse returned to its origin.
            if (tailX * x < 0) wx = 0;
            if (tailY * y < 0) wy = 0;
        }
        else if (tailX * x + tailY * y < 0) wx = wy = 0;
        peakSpeed = 0;
        bool scaled = timed || HasTail;
        double nextX = x * wx, nextY = y * wy;
        // Keep the remainder smaller than one reverse count even at the
        // minimum adaptive gain. Spend the excess now instead of losing it.
        if (adaptive || smoothAxes)
        {
            nextX = Math.Clamp(nextX, -.5, .5);
            nextY = Math.Clamp(nextY, -.5, .5);
        }
        double dx = tailX + (x - nextX), dy = tailY + (y - nextY);
        tailX = nextX;
        tailY = nextY;
        x = y = 0;
        timed = false;
        if (dx == 0 && dy == 0) return;
        engine.LookSegment(dx / 1920d, dy / 1080d, Rate, scaled, budget, compact,axes);
    }
}
