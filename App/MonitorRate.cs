using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace BDuongStacks;

internal static class MonitorRate
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MonitorInfo
    {
        public uint Size;
        public int Left, Top, Right, Bottom, WorkLeft, WorkTop, WorkRight, WorkBottom;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Device;
    }

    // DEVMODEW public display fields in the Windows SDK.
    [StructLayout(LayoutKind.Explicit, Size = 220)]
    struct DisplayMode
    {
        [FieldOffset(68)] public ushort Size;
        [FieldOffset(184)] public uint Frequency;
    }
    [DllImport("user32")] static extern nint MonitorFromWindow(nint handle, uint flags);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool GetMonitorInfoW(nint monitor, ref MonitorInfo info);
    [DllImport("user32", CharSet = CharSet.Unicode)] static extern bool EnumDisplaySettingsW(string device, int mode, ref DisplayMode settings);
    internal static int Current(Window? window) => window == null ? 0 : Read(new WindowInteropHelper(window).Handle);
    internal static int Read(nint handle) => Read(handle, out _);
    internal static int Read(nint handle, out nint monitor)
    {
        monitor = handle == 0 ? 0 : MonitorFromWindow(handle, 2);
        if (handle == 0) return 0;
        MonitorInfo info = new() { Size = (uint)Marshal.SizeOf<MonitorInfo>(), Device = "" };
        DisplayMode mode = new() { Size = (ushort)Marshal.SizeOf<DisplayMode>() };
        return GetMonitorInfoW(monitor, ref info) &&
            EnumDisplaySettingsW(info.Device, -1, ref mode) && mode.Frequency is >= 20 and <= 1000 ? (int)mode.Frequency : 0;
    }
}
