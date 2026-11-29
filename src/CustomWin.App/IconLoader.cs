using System.IO;
using System.Windows.Media;
using CustomWin.Core.Models;
using CustomWin.Services;
namespace CustomWin.App;

/// <summary>
/// App logos: fetched once from the vendor's official site (its own favicon) and cached on disk.
/// Offline or missing -> the card keeps its built-in icon.
/// </summary>
public static class IconLoader
{
    static string CacheDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "CustomWin", "icons");

    public static async Task<ImageSource?> LoadAsync(AppEntry e)
    {
        try
        {
            Directory.CreateDirectory(CacheDir);
            var file = Path.Combine(CacheDir, e.Id + ".png");

            if (File.Exists(file))
            {
                var cached = ThumbLoader.Decode(await File.ReadAllBytesAsync(file));
                if (cached != null) return cached;
            }

            var url = "https://www.google.com/s2/favicons?sz=128&domain_url=" + Uri.EscapeDataString(e.Page);
            var bytes = await Net.GetBytesAsync(url);
            var img = ThumbLoader.Decode(bytes);
            if (img != null) await File.WriteAllBytesAsync(file, bytes);
            return img;
        }
        catch { return null; }
    }
}
