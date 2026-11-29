using System.Diagnostics;
using System.Runtime.InteropServices;
using CustomWin.Native.Interop;
namespace CustomWin.Native.Memory;

public static class MemoryInfo
{
    public static (long Total, long Available) Get()
    {
        var s = new MEMORYSTATUSEX { dwLength = (uint)Marshal.SizeOf<MEMORYSTATUSEX>() };
        NativeExtras.GlobalMemoryStatusEx(ref s);
        return ((long)s.ullTotalPhys, (long)s.ullAvailPhys);
    }

    /// <summary>Asks Windows to trim the working set of every process we are allowed to touch (no admin needed).</summary>
    public static void TrimWorkingSets()
    {
        const uint SetQuota = 0x0100, QueryInfo = 0x0400;
        foreach (var p in Process.GetProcesses())
        {
            try
            {
                var h = NativeExtras.OpenProcess(SetQuota | QueryInfo, false, p.Id);
                if (h != IntPtr.Zero)
                {
                    NativeExtras.EmptyWorkingSet(h);
                    NativeExtras.CloseHandle(h);
                }
            }
            catch { }
            finally { p.Dispose(); }
        }
    }
}
