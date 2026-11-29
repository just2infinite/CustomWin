using System.IO;
using CustomWin.Native.Desktop;
namespace CustomWin.Services.Wallpapers;

public static class LocalWallpaper
{
    static readonly HashSet<string> Exts = new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp" };

    public static bool IsImage(string path) => File.Exists(path) && Exts.Contains(Path.GetExtension(path));

    public static bool Apply(string path) => DesktopWallpaper.SetStatic(Path.GetFullPath(path));
}
