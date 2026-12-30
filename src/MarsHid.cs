using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Phobos;

internal interface IMarsReports
{
    void Send(byte[] data);
    byte[] Receive();
}

// Windows keyboard collections can expose feature reports with desiredAccess = 0.
// Never open the keyboard for input events or send output reports.
internal sealed class MarsHid : IMarsReports, IDisposable
{
    readonly SafeFileHandle handle;
    const string Prefix = @"\\?\hid#vid_0951&pid_16c6&mi_00#";
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_List_SizeW(out uint size, ref Guid id, string? device, uint flags);
    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode)]
    static extern uint CM_Get_Device_Interface_ListW(ref Guid id, string? device, [Out] char[] data, uint size, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern SafeFileHandle CreateFileW(string path, uint access, uint sharing, IntPtr security, uint creation, uint flags, IntPtr template);
    [DllImport("hid.dll")] static extern void HidD_GetHidGuid(out Guid guid);
    [DllImport("hid.dll")] static extern byte HidD_GetPreparsedData(SafeFileHandle h, out IntPtr p);
    [DllImport("hid.dll")] static extern byte HidD_FreePreparsedData(IntPtr p);
    [DllImport("hid.dll")] static extern int HidP_GetCaps(IntPtr p, [Out] ushort[] caps);
    [DllImport("hid.dll")] static extern byte HidD_SetFeature(SafeFileHandle h, byte[] b, int length);
    [DllImport("hid.dll")] static extern byte HidD_GetFeature(SafeFileHandle h, [Out] byte[] b, int length);
    [DllImport("hid.dll")] static extern byte HidD_GetAttributes(SafeFileHandle h, [In, Out] ushort[] attributes);
    public MarsHid()
    {
        if (!OperatingSystem.IsWindows()) throw new PlatformNotSupportedException();
        HidD_GetHidGuid(out Guid guid);
        if (CM_Get_Device_Interface_List_SizeW(out var count, ref guid, null, 0) != 0)
            throw new IOException("Não foi possível listar os dispositivos HID.");
        var data = new char[count];
        if (CM_Get_Device_Interface_ListW(ref guid,null,data,count,0) != 0)
            throw new IOException("Os dispositivos mudaram. Confira a conexão.");
        var paths = new string(data).Split('\0').Where(s=>s.StartsWith(Prefix,StringComparison.OrdinalIgnoreCase)).ToArray();
        if (paths.Length != 1) throw new IOException("Conecte exatamente um HyperX Mars RGB.");
        handle = CreateFileW(paths[0],0,3,IntPtr.Zero,3,0,IntPtr.Zero);
        try
        {
            ushort[] attributes = [12,0,0,0,0,0];
            if (handle.IsInvalid || HidD_GetAttributes(handle, attributes)==0 ||
                attributes[2]!=0x0951 || attributes[3]!=0x16c6 || attributes[4]!=0x0100 ||
                HidD_GetPreparsedData(handle,out var p)==0)
                throw new IOException("Identificação HID ou revisão USB incompatível.");
            try
            {
                var caps = new ushort[32];
                if (HidP_GetCaps(p,caps)!=0x110000 || caps is not [6,1,9,2,65,..])
                    throw new IOException("A coleção HID não corresponde ao Mars testado.");
            }
            finally { HidD_FreePreparsedData(p); }
        }
        catch { handle.Dispose(); throw; }
    }
    public void Dispose() => handle.Dispose();
    public void Send(byte[] data)
    {
        var report = new byte[65];
        if (data.Length != 64) throw new InvalidDataException();
        data.CopyTo(report,1);
        if (HidD_SetFeature(handle,report,65)==0) throw new IOException("O Mars não aceitou o relatório.");
    }
    public byte[] Receive()
    {
        var report = new byte[65];
        if (HidD_GetFeature(handle,report,65)==0 || report[0]!=0)
            throw new IOException("Falha ao receber a resposta do Mars.");
        return report[1..];
    }
}
