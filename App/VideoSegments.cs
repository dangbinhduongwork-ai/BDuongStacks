using BDuong;

namespace BDuongStacks;

// Per export, off the input path. Only the ordinal leaves the process,
// never the adapter, application key or internal filter parameters.
internal sealed class VideoSegments
{
    internal const string Header="video_segment,gpu_filter,gpu_strength,gpu_scaling";
    (int Run,string? Game,bool Sharp,FilterState? Filter) previous;
    int segment;

    public string Fields(Live value)
    {
        bool sharp=value.Mode.Sharp;
        var state=sharp ? value.Filter : null;
        if (state is { Ready:true } active) state=active.Effective();
        var key=(value.VideoRun,value.FocusKey,sharp,state);
        if (segment==0 || key!=previous) segment++;
        previous=key;
        if (!sharp) return $"{segment},off,0,";
        if (state is { Split: not 0 }) return $"{segment},split,,";
        if (state is not { Ready:true } f || f.Strength is <0 or >100) return $"{segment},unknown,,";
        if (f.Status==3) return $"{segment},bypass,0,";
        return $"{segment},{(f.Lite?"lite":"full")},{f.Strength},{(f.NativeSize?"native":"upscale")}";
    }
}
