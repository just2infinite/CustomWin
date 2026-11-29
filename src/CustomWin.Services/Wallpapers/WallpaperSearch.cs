using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Models;
using CustomWin.Services.Wallpapers.Sources;
namespace CustomWin.Services.Wallpapers;

/// <summary>
/// All sources are asked at the same moment. Results are handed over source by source in a FIXED order
/// (Wallhaven, Bing Daily, Wikimedia, Openverse), so the first wallpapers appear as soon as the fastest source
/// answers, nothing is shuffled, and a slow source can't block the page (8 s limit each).
/// </summary>
public sealed class WallpaperSearch
{
    readonly IWallpaperSource[] _sources =
        { new WallhavenSource(), new BingDailySource(), new CommonsSource(), new OpenverseSource() };

    public IReadOnlyList<IWallpaperSource> Sources => _sources;

    public async IAsyncEnumerable<List<RemoteWallpaper>> SearchStreamAsync(
        WallpaperQuery query, [EnumeratorCancellation] CancellationToken ct = default)
    {
        var tasks = _sources.Select(s => RunAsync(s, query, ct)).ToList();       // all start now
        var seen = new HashSet<string>();
        int failures = 0;

        foreach (var task in tasks)                                              // handed over in priority order
        {
            var list = await task;
            if (list == null) { failures++; continue; }
            var batch = list.Where(IsUsable).Where(w => seen.Add(w.FullUrl)).ToList();
            if (batch.Count > 0) yield return batch;
        }
        if (failures == tasks.Count) throw new HttpRequestException("All sources failed.");
    }

    static async Task<List<RemoteWallpaper>?> RunAsync(IWallpaperSource s, WallpaperQuery q, CancellationToken ct)
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        cts.CancelAfter(TimeSpan.FromSeconds(8));
        try { return await s.SearchAsync(q, cts.Token); }
        catch { return null; }
    }

    /// <summary>Windows can set JPG/PNG/BMP. URLs without an extension (Bing) are JPEG.</summary>
    static bool IsUsable(RemoteWallpaper w)
    {
        try
        {
            var ext = Path.GetExtension(new Uri(w.FullUrl).AbsolutePath).ToLowerInvariant();
            return ext is "" or ".jpg" or ".jpeg" or ".png" or ".bmp";
        }
        catch { return false; }
    }
}

public static class WallpaperDownloader
{
    public static async Task<string> DownloadAsync(RemoteWallpaper w, CancellationToken ct = default)
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                               "CustomWin", "Wallpapers");
        Directory.CreateDirectory(dir);

        var bytes = await Net.GetBytesAsync(w.FullUrl, 120, 100_000_000);
        var ext = Detect(bytes) ?? throw new InvalidDataException("Not a supported image.");

        // The id comes from a remote server: keep only safe characters so it can never become a path.
        var safe = new string(w.Id.Where(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_').Take(60).ToArray());
        if (safe.Length == 0) safe = "wallpaper";

        var file = Path.Combine(dir, safe + ext);
        await File.WriteAllBytesAsync(file, bytes, ct);
        return file;
    }

    /// <summary>Checks the real file signature, not the URL.</summary>
    static string? Detect(byte[] b)
    {
        if (b.Length > 4 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF) return ".jpg";
        if (b.Length > 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47) return ".png";
        if (b.Length > 2 && b[0] == 0x42 && b[1] == 0x4D) return ".bmp";
        return null;
    }
}
