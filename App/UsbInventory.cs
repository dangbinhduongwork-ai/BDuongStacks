using BDuong;
using System.Runtime.InteropServices;
using System.Text;

namespace BDuongStacks;

// Read-only, present USB devnodes only. Never enumerate instance paths or request driver installation.
internal static class UsbInventory
{
    [StructLayout(LayoutKind.Sequential)]
    struct DeviceInfo
    {
        public uint Size;
        public Guid ClassId;
        public uint Instance;
        public nint Reserved;
    }

    [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern nint SetupDiGetClassDevsW(nint classId, string enumerator, nint parent, uint flags);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiEnumDeviceInfo(nint set, uint index, ref DeviceInfo info);
    [DllImport("setupapi.dll", SetLastError = true)]
    static extern bool SetupDiGetDeviceRegistryPropertyW(nint set, ref DeviceInfo info, uint property,
        out uint type, [Out] byte[] data, uint bytes, out uint needed);
    [DllImport("setupapi.dll")]
    static extern bool SetupDiDestroyDeviceInfoList(nint set);
    [DllImport("cfgmgr32.dll")]
    static extern uint CM_Get_DevNode_Status(out uint status, out uint problem, uint devInst, uint flags);

    public static UsbEvidence Read()
    {
        nint set = SetupDiGetClassDevsW(0, "USB", 0, 0x02 | 0x04); // PRESENT | ALLCLASSES
        if (set == -1) return UsbEvidence.Unknown;
        try
        {
            var state = new UsbEvidence();
            DeviceInfo info = new() { Size = (uint)Marshal.SizeOf<DeviceInfo>() };
            var buffer = new byte[8192];
            string ReadProperty(uint property)
            {
                if (!SetupDiGetDeviceRegistryPropertyW(set, ref info, property, out var type, buffer,
                    (uint)buffer.Length, out uint size) || type is not (1 or 7) || size > buffer.Length) return "";
                return Encoding.Unicode.GetString(buffer, 0, (int)size).TrimEnd('\0');
            }
            for (uint i = 0; ; i++)
            {
                if (!SetupDiEnumDeviceInfo(set, i, ref info))
                    return Marshal.GetLastWin32Error() == 259 ? state : UsbEvidence.Unknown;
                int code = CM_Get_DevNode_Status(out uint flags, out uint problem, info.Instance, 0) == 0
                    && (flags & 0x400) != 0 ? (int)problem : 0;
                // SPDRP_HARDWAREID, COMPATIBLEIDS, CLASS and SERVICE
                state = state.Include(ReadProperty(1), ReadProperty(2), ReadProperty(7), ReadProperty(4), code);
            }
        }
        finally { SetupDiDestroyDeviceInfoList(set); }
    }
}
