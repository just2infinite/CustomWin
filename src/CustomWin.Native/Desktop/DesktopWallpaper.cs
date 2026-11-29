using CustomWin.Native.Interop;
namespace CustomWin.Native.Desktop;

public static class DesktopWallpaper
{
    public static bool SetStatic(string absolutePath) =>
        NativeMethods.SystemParametersInfo(
            NativeMethods.SPI_SETDESKWALLPAPER, 0, absolutePath,
            NativeMethods.SPIF_UPDATEINIFILE | NativeMethods.SPIF_SENDCHANGE);
}
