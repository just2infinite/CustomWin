using System.Net.Http;
using System.Text.Json;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Models;
namespace CustomWin.Services.Wallpapers.Sources;

/// <summary>Bing's daily wallpapers: shown on the Featured tab only (no search text), page 1.</summary>
public sealed class BingDailySource : IWallpaperSource
{
    public string Name => "Bing Daily";

    public async Task<List<RemoteWallpaper>> SearchAsync(WallpaperQuery q, CancellationToken ct)
    {
        var list = new List<RemoteWallpaper>();
        if (!string.IsNullOrWhiteSpace(q.Text) || q.Page != 1 || q.MinWidth > 1920) return list;

        using var stream = await Web.Http.GetStreamAsync(
            "https://www.bing.com/HPImageArchive.aspx?format=js&idx=0&n=8&mkt=en-US", ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        foreach (var e in doc.RootElement.GetProperty("images").EnumerateArray())
        {
            var rel = e.GetProperty("url").GetString();
            if (string.IsNullOrEmpty(rel)) continue;
            var full = "https://www.bing.com" + rel;
            list.Add(new RemoteWallpaper("bing-" + StableHash(rel), full, full, "1920x1080", Name));
        }
        return list;
    }

    static string StableHash(string s)
    {
        uint h = 17;
        foreach (char c in s) h = h * 31 + c;
        return h.ToString("x");
    }
}
