using System.Runtime.InteropServices;
using CustomWin.Native.Interop;
namespace CustomWin.Native.Desktop;

/// <summary>Applies user-level settings immediately (no sign-out needed).</summary>
public static class SystemSettings
{
    const uint Persist = NativeMethods.SPIF_UPDATEINIFILE | NativeMethods.SPIF_SENDCHANGE;

    public static void SetWindowAnimation(bool enabled)
    {
        var info = new ANIMATIONINFO { cbSize = (uint)Marshal.SizeOf<ANIMATIONINFO>(), iMinAnimate = enabled ? 1 : 0 };
        NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETANIMATION, info.cbSize, ref info, Persist);
    }

    public static void SetMenuShowDelay(int milliseconds) =>
        NativeMethods.SystemParametersInfo(NativeMethods.SPI_SETMENUSHOWDELAY, (uint)milliseconds, IntPtr.Zero, Persist);

    /// <summary>Asks Explorer to refresh (file extensions, hidden files...).</summary>
    public static void NotifyShellChanged()
    {
        NativeMethods.SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);           // SHCNE_ASSOCCHANGED
        NativeMethods.SendMessageTimeout(NativeMethods.HWND_BROADCAST, 0x001A, IntPtr.Zero, "ShellState",
            2, 2000, out _);                                                              // WM_SETTINGCHANGE
    }

    public static void EmptyRecycleBin() =>
        NativeExtras.SHEmptyRecycleBin(IntPtr.Zero, null, 0x7);          // no confirmation, no progress, no sound

    public static void FlushDns()
    {
        try { NativeExtras.DnsFlushResolverCache(); } catch { }
    }

    /// <summary>Tells running apps the light/dark theme changed.</summary>
    public static void NotifyTheme() =>
        NativeMethods.SendMessageTimeout(NativeMethods.HWND_BROADCAST, 0x001A, IntPtr.Zero, "ImmersiveColorSet", 2, 2000, out _);
}
