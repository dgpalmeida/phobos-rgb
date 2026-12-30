using System.Runtime.InteropServices;

namespace Phobos;

// Query the Windows device inventory. No device handle, reports or input events.
public static class Mars
{
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_ID_List_SizeW(out uint count, string filter, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_ID_ListW(string filter, [Out] char[] buffer, uint count, uint flags);
    public static bool? Present()
    {
        if (!OperatingSystem.IsWindows()) return null;
        const uint flags = 0x1 | 0x100; // ENUMERATOR | PRESENT
        if (CM_Get_Device_ID_List_SizeW(out var length, "USB", flags) != 0) return null;
        var data = new char[length];
        if (CM_Get_Device_ID_ListW("USB",data,length,flags) != 0) return null;
        return new string(data).Split('\0').Any(IsMars);
    }
    public static bool IsMars(string path) =>
        path.StartsWith(@"USB\VID_0951&PID_16C6\",StringComparison.OrdinalIgnoreCase);
}
