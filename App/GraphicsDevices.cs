using BDuong;
using System.Runtime.InteropServices;

namespace BDuongStacks;

internal static class GraphicsDevices
{
    // DXGI_ADAPTER_DESC1, x64. COM references stay on the enumerating thread.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct Description
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Model;
        public uint Vendor, Device, Subsystem, Revision;
        public nuint VideoMemory, SystemMemory, SharedMemory;
        public ulong Luid;
        public uint Flags;
    }
    [DllImport("dxgi.dll", ExactSpelling = true)]
    static extern int CreateDXGIFactory1(in Guid iid, out nint factory);
    delegate int EnumAdapters1(nint factory, uint ordinal, out nint adapter);
    delegate int GetDesc1(nint adapter, out Description description);
    static T Method<T>(nint instance, int slot) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(Marshal.ReadIntPtr(Marshal.ReadIntPtr(instance), slot * IntPtr.Size));

    internal static GraphicsAdapter[] List()
    {
        List<GraphicsAdapter> result = [];
        var iid = new Guid("770aae78-f26f-4dba-a829-253c83d1b387");
        if (CreateDXGIFactory1(iid, out var factory) < 0) return [];
        try
        {
            var enumerate = Method<EnumAdapters1>(factory,12);
            for (uint i=0; i<64 && enumerate(factory,i,out var adapter)>=0; i++)
            {
                try
                {
                    if (Method<GetDesc1>(adapter,10)(adapter,out var d)<0 || (d.Flags & 3)!=0) continue;
                    result.Add(new($"GPU {i} · {d.Model.Trim()}",$"{d.Vendor:X8}{d.Device:X8}{d.Subsystem:X8}{d.Revision:X8}",$"{d.Luid:X16}"));
                }
                finally { Marshal.Release(adapter); }
            }
        }
        finally { Marshal.Release(factory); }
        return result.ToArray();
    }
}
