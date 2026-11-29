using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using CustomWin.Services;
namespace CustomWin.App;

/// <summary>Downloads and decodes an image; returns null if it can't be shown (so broken items never appear).</summary>
public static class ThumbLoader
{
    public static async Task<ImageSource?> LoadAsync(string url, int decodeWidth = 480)
    {
        try
        {
            var bytes = await Net.GetBytesAsync(url);
            return await Task.Run(() => Decode(bytes, decodeWidth));
        }
        catch { return null; }
    }

    public static ImageSource? Decode(byte[] bytes, int decodeWidth = 0)
    {
        try
        {
            using var ms = new MemoryStream(bytes);
            var bi = new BitmapImage();
            bi.BeginInit();
            bi.CacheOption = BitmapCacheOption.OnLoad;
            if (decodeWidth > 0) bi.DecodePixelWidth = decodeWidth;
            bi.StreamSource = ms;
            bi.EndInit();
            bi.Freeze();
            return bi.PixelWidth >= 8 ? bi : null;
        }
        catch { return null; }
    }
}
