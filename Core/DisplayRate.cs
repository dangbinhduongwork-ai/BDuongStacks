using System.Globalization;
using System.Text.RegularExpressions;

namespace BDuong;

// Parse a snapshot of the default display. Keep mode capabilities separate
// from the mode in use. Conflicting current-rate hints are not measurements.
public readonly record struct DisplayRate(int Current, int Maximum)
{
    public string Label => $"Android lúc đọc {Show(Current)} · tối đa báo cáo {Show(Maximum)}";
    static string Show(int value) => value>0 ? $"{value} Hz" : "chưa rõ";

    static int Rate(string raw) =>
        double.TryParse(raw, NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out double hz)
            && hz is >=24 and <=360 ? (int)Math.Round(hz) : 0;
    const string Frequency=@"(?i)\b(fps|refreshRate|vsyncRate|mPeakRefreshRate|currentRefreshRate)\s*[=: ]\s*([0-9.]+)";
    public static DisplayRate Parse(string display)
    {
        HashSet<int> direct=[], modes=[];
        int maximum=0;
        bool primary=true;
        foreach (string line in display.Split('\n'))
        {
            var block=Regex.Match(line,@"^\s*mDisplayId\s*=\s*(\d+)\b");
            if(block.Success) primary=block.Groups[1].Value=="0";
            if(!primary) continue;
            var id=Regex.Match(line,@"(?i)\bdisplayId\s*[=: ]\s*(\d+)\b");
            if(id.Success && id.Groups[1].Value!="0") continue;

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
        // Rendering can be slower than the physical panel. Prefer its selected mode.
        var active=modes.Count>0 ? modes : direct;
        return new(active.Count==1 ? active.First() : 0,maximum);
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
