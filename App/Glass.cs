using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shell;

namespace BDuongStacks;

public static class Glass
{
    internal static bool QuietSession { get; set; }
    public static bool Motion => !QuietSession && SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast && !SystemParameters.IsRemoteSession;
    public static Duration Fade => new(TimeSpan.FromMilliseconds(Motion ? 155 : 0));
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
        "Icon", typeof(Geometry), typeof(Glass), new PropertyMetadata(null));
    public static void SetIcon(DependencyObject element, Geometry? icon) => element.SetValue(IconProperty, icon);
    public static Geometry? GetIcon(DependencyObject element) => (Geometry?)element.GetValue(IconProperty);
    public static readonly DependencyProperty RadiusProperty = DependencyProperty.RegisterAttached(
        "Radius", typeof(CornerRadius), typeof(Glass), new PropertyMetadata(new CornerRadius(18)));
    public static void SetRadius(DependencyObject element, CornerRadius value) => element.SetValue(RadiusProperty, value);
    public static CornerRadius GetRadius(DependencyObject element) => (CornerRadius)element.GetValue(RadiusProperty);
    internal static Brush Brush(string name) => (Brush)Application.Current.FindResource(name);
    internal static Style Style(string name) => (Style)Application.Current.FindResource(name);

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
