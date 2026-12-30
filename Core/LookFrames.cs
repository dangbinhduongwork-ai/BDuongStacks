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
    double travel, priorDx, priorDy;
    int priorDpi;

    // Integral of a continuous gain curve in physical mm. Subtracting
    // endpoints preserves displacement across packet splits and button edges.
    internal static double FineDistance(double mm)
    {
        if(mm<=.15) return .7*mm;
        if(mm>=.75) return mm-.135;
        double ramp=mm-.15;
        return .7*mm+.25*ramp*ramp;
    }

    double FineGain(int dx,int dy,int dpi,long ticks)
    {
        double length2=(double)dx*dx+(double)dy*dy;
        double dot=priorDx*dx+priorDy*dy;
        if(priorDpi!=dpi || previous==null || ticks<previous.Value || (ticks-previous.Value)*units>=4.8 ||
           (dot<0 && dot*dot>=.5*length2*(priorDx*priorDx+priorDy*priorDy))) travel=0;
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
        if (reports==0 || gap < 0 || elapsed > 16 || gap>4 && recentBurst==0)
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
        if (warming) return completed>1 ? 0 : gap;
        return interval>1 ? interval : cadence;
    }

    // The first group has no predecessor. Reconcile only an uninterrupted
    // run of identical small deltas when a measured interval becomes available.
    // Corrections scale current movement, never enqueue extra motion or cross
    // a reversal, pause or change of speed. Preserve the first report's gain.
    void Reconcile(int dx,int dy,int dpi,bool first,bool measured,ref double gx,ref double gy)
    {
        if (first || dx!=coldX || dy!=coldY || dpi!=coldDpi)
        {
            missingX=missingY=0;
            coldCount=remaining=0;
            coldDpi=dpi;
            coldX=dx; coldY=dy;
            return;
        }
        if (!measured)
        {
            if (coldCount<16 && dx is >=-3 and <=3 && dy is >=-3 and <=3)
            {
                missingX-=gx; missingY-=gy;
                coldCount++;
            }
            return;
        }
        if (coldCount>0)
        {
            missingX+=gx*coldCount; missingY+=gy*coldCount;
            remaining=Math.Max(8,coldCount);
            coldCount=0;
        }
        if (remaining==0) return;
        double ax=Math.Clamp(missingX/remaining,-.35*gx,.4*gx), ay=Math.Clamp(missingY/remaining,-.35*gy,.4*gy);
        remaining--;
        gx+=ax; gy+=ay;
        missingX-=ax; missingY-=ay;
    }

    public void AddTimed(int dx, int dy, Aim aim, long ticks, int effectiveDpi = 0, MouseFeel feel = MouseFeel.Custom,int batch=0)
    {
        if (dx == 0 && dy == 0) return;
        timed = true;
        smoothAxes = feel == MouseFeel.Smooth;
        double gain = feel==MouseFeel.Fine ? FineGain(dx,dy,effectiveDpi>0?effectiveDpi:aim.MouseDpi,ticks) : 1;
        bool calibrate = feel == MouseFeel.Custom && (aim.ResponseX != null || aim.ResponseY != null);
        bool variable=calibrate || (aim.Boost > 0 && feel == MouseFeel.Custom) || feel is MouseFeel.Precision or MouseFeel.Adaptive;
        bool first=previous==null;
        if (variable)
        {
            double dt = MotionInterval(ticks,batch);
            if (dt < 0 || dt > 4) { path = pathY = distance = duration = 0; dt = 0; first=true; }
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
                double reference = speed * aim.ReferenceDpi / (effectiveDpi > 0 ? effectiveDpi : aim.MouseDpi);
                adaptive = feel == MouseFeel.Adaptive;
                if (adaptive) peakSpeed = Math.Max(peakSpeed, reference);
                gain = FpsControls.Factor(feel, aim, reference);
            }
        }
        double gainX = gain, gainY = gain;
        if (calibrate)
        {
            int dpi = effectiveDpi > 0 ? effectiveDpi : aim.MouseDpi;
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
        if (variable) Reconcile(dx,dy,effectiveDpi>0?effectiveDpi:aim.MouseDpi,first,duration>0,ref gainX,ref gainY);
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
        reports = recentBurst = 0;
        groupStart = 0;
        cadence = groupElapsed = span = samples = 0;
        missingX=missingY=coldCount=remaining=0;
        travel=priorDx=priorDy=priorDpi=0;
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
