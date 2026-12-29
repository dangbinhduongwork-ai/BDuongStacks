using System.Globalization;
using System.Text.RegularExpressions;

namespace BDuong;

// Parse a snapshot of the default display. Keep mode capabilities separate
// from the mode in use. Conflicting current-rate hints are not measurements.
public readonly record struct DisplayRate(int Current, int Maximum)
{
    // Match the video tiers when drivers expose an integer just below a
    // standard refresh rate. Preserve raw Hz for labels and history matching.
    public static int Nominal(int hz) => hz switch { 59=>60, 89=>90, 119=>120, _=>hz };
    public string Label => $"Android lúc đọc {Show(Current)} · tối đa báo cáo {Show(Maximum)}";
    static string Show(int value) => value>0 ? $"{value} Hz" : "chưa rõ";

    static int Rate(string raw) =>
        double.TryParse(raw, NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double hz)
            && hz is >=24 and <=360 ? (int)Math.Round(hz) : 0;
    const string Frequency=@"(?i)\b(fps|refreshRate|vsyncRate|mPeakRefreshRate|currentRefreshRate)\s*[=: ]\s*([0-9.]+)";
    // dumpsys may wrap the chosen mode and its list across multiple lines.
    // Bound the assembly and stop at a new display to isolate malformed sections.
    static IEnumerable<string> Records(string display)
    {
        var lines=display.Split('\n');
        const string header=@"(?i)\b(?:DisplayInfo|DisplayDeviceInfo)\s*\{";
        const string section=@"(?i)^\s*(?:mDisplayId|displayId)\s*[=: ]\s*\d+";
        for (int i=0;i<lines.Length;i++)
        {
            string first=lines[i];
            bool info=Regex.IsMatch(first,header);
            bool selected=!info && Regex.IsMatch(first,@"(?i)\b(?:mode|modeId|activeModeId)\s*[=: ]\s*\d+");
            bool wrapped=selected && i+1<lines.Length &&
                Regex.IsMatch(lines[i+1],@"(?i)^\s*(?:supportedModes|modes)\b");
            bool list=selected && Regex.IsMatch(first,@"(?i)\b(?:supportedModes|modes)\b");
            if (!info && !wrapped && !list) { yield return first; continue; }

            int depth=0;
            int start=i;
            int length=0;
            do
            {
                foreach(char c in lines[i])
                    depth+=c is '{' or '[' ? 1 : c is '}' or ']' ? -1 : 0;
                length+=lines[i].Length;
                if ((depth<=0 && !(wrapped && i==start)) || i+1>=lines.Length ||
                    i-start>=127 || length>=65536 || Regex.IsMatch(lines[i+1],header) ||
                    (Regex.IsMatch(lines[i+1],section) &&
                     !(info && first.TrimEnd().EndsWith('{') && i==start))) break;
                i++;
            } while (true);
            if (depth<=0) yield return i==start ? first : string.Join(" ",lines,start,i-start+1);
        }
    }

    public Phone Refresh(Phone previous)
    {
        if (Current<=0 && Maximum<=0) return previous;
        return previous with
        {
            CurrentHz=Current>0 ? Current : previous.CurrentHz,
            Hz=Math.Max(previous.Hz, Maximum)
        };
    }

    sealed class Rates
    {
        readonly HashSet<int> direct=[], modes=[];
        int maximum;

        public DisplayRate Snapshot()
        {
            // Rendering can be slower than the physical panel. Prefer its selected mode.
            var active=modes.Count>0 ? modes : direct;
            return new(active.Count==1 ? active.First() : 0,maximum);
        }

        public void Add(string line)
        {
            var list=Regex.Match(line,@"(?i)\b(?:supportedModes|modes|supportedRefreshRates|alternativeRefreshRates)\b");
            string header=list.Success?line[..list.Index]:line;
            var selected=Regex.Match(header,@"(?i)\b(?:modeId|mode|activeModeId)\s*[=: ]\s*(\d+)\b");
            if (selected.Success && list.Success)
            {
                foreach (Match mode in Regex.Matches(line[list.Index..], @"\{[^{}]*\}"))
                {
                    var key=Regex.Match(mode.Value,@"(?i)\b(?:modeId|id)\s*[=: ]\s*(\d+)\b");
                    if (!key.Success || key.Groups[1].Value!=selected.Groups[1].Value) continue;
                    int value=Rate(Regex.Match(mode.Value,@"(?i)\b(?:fps|refreshRate)\s*[=: ]\s*([0-9.]+)").Groups[1].Value);
                    if (value>0) modes.Add(value);
                }
            }
            foreach(Match m in Regex.Matches(line,Frequency))
            {
                int value=Rate(m.Groups[2].Value);
                if(value==0) continue;
                maximum=Math.Max(maximum,value);
                if(m.Index>=header.Length) continue;
                switch(m.Groups[1].Value.ToLowerInvariant())
                {
                    case "refreshrate": case "currentrefreshrate": direct.Add(value); break;
                }
            }
        }
    }

    public static DisplayRate Parse(string display)
    {
        Rates primary=new(), fallback=new();
        bool? mainSection=null;
        foreach (string line in Records(display))
        {
            var block=Regex.Match(line,@"(?i)^\s*(?:mDisplayId|displayId)\s*[=: ]\s*(\d+)\b");
            if(block.Success) mainSection=block.Groups[1].Value=="0";
            var id=Regex.Match(line,@"(?i)\bdisplayId\s*[=: ]\s*(\d+)\b");
            if(id.Success ? id.Groups[1].Value!="0" : mainSection==false) continue;
            // Physical device records can refer to another panel, even after
            // a logical display 0 block. Use them only as a fallback.
            bool scoped=id.Success || mainSection==true && !Regex.IsMatch(line,@"(?i)\bDisplayDeviceInfo\s*\{");
            (scoped ? primary : fallback).Add(line);
        }
        var result=primary.Snapshot();
        return result.Maximum>0 ? result : fallback.Snapshot();
    }
}

public sealed class ThermalNotice
{
    bool warned;
    public bool Observe(double celsius)
    {
        if (celsius is >0 and <=41) warned=false;
        if (warned || celsius is not (>=43 and <90)) return false;
        return warned=true;
    }

    public static string Describe(double celsius, bool fixedRate) =>
        $"Pin {celsius:0.#} °C · " + (fixedRate
            ? "Trần cố định không tự giảm. Chọn Auto hoặc tạm nghỉ."
            : "Máy đang nóng. Có thể hạ mức video hoặc tạm nghỉ.");
}
