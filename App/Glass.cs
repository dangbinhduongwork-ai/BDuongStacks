using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace BDuongStacks;

internal static class Glass
{
    [StructLayout(LayoutKind.Sequential)] struct Accent { public int State, Flags; public uint Tint; public int Animation; }
    [StructLayout(LayoutKind.Sequential)] struct Attribute { public int Kind; public nint Data; public int Size; }
    [DllImport("user32.dll")] static extern int SetWindowCompositionAttribute(nint hwnd, ref Attribute data);
    [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(nint hwnd, int kind, ref int value, int size);
    public static void Enable(Window window)
    {
        var hwnd = new WindowInteropHelper(window).EnsureHandle();
        bool enabled = false;
        if (!SystemParameters.HighContrast && !SystemParameters.IsRemoteSession)
        {
            try
            {
                int dark = 1, acrylic = 3;
                DwmSetWindowAttribute(hwnd, 20, ref dark, 4);
                if (OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22621))
                    enabled = DwmSetWindowAttribute(hwnd, 38, ref acrylic, 4) == 0;
                if (!enabled)
                {
                    var accent = new Accent { State = 3, Flags = 0, Tint = 0xB82D1B15 };
                    var attr = new Attribute { Kind = 19, Size = Marshal.SizeOf<Accent>() };
                    attr.Data = Marshal.AllocHGlobal(attr.Size);
                    try { Marshal.StructureToPtr(accent, attr.Data, false); enabled = SetWindowCompositionAttribute(hwnd, ref attr) != 0; }
                    finally { Marshal.FreeHGlobal(attr.Data); }
                }
            }
            catch (EntryPointNotFoundException) { }
        }
        if (enabled)
        {
            window.Background = Brushes.Transparent;
            if (HwndSource.FromHwnd(hwnd)?.CompositionTarget is { } target) target.BackgroundColor = Colors.Transparent;
        }
        else window.Background = Surface.Ink("#101329");
    }
}
