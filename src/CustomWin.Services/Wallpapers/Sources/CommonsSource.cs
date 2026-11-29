using System.Net.Http;
using System.Text.Json;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Models;
namespace CustomWin.Services.Wallpapers.Sources;

/// <summary>Wikimedia Commons: free photos on any topic (needs a search text). Order = Commons' own relevance.</summary>
public sealed class CommonsSource : IWallpaperSource
{
    public string Name => "Wikimedia";
    const int PageSize = 24;

    public async Task<List<RemoteWallpaper>> SearchAsync(WallpaperQuery q, CancellationToken ct)
    {
        var list = new List<RemoteWallpaper>();
        if (string.IsNullOrWhiteSpace(q.Text)) return list;

        var url = "https://commons.wikimedia.org/w/api.php?action=query&format=json&generator=search&gsrnamespace=6"
                + $"&gsrlimit={PageSize}&gsroffset={(q.Page - 1) * PageSize}"
                + $"&gsrsearch={Uri.EscapeDataString("filetype:bitmap " + q.Text)}"
                + "&prop=imageinfo&iiprop=url|size&iiurlwidth=1920";

        using var stream = await Web.Http.GetStreamAsync(url, ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        if (!doc.RootElement.TryGetProperty("query", out var query) || !query.TryGetProperty("pages", out var pages))
            return list;

        var found = new List<(int Index, RemoteWallpaper Item)>();
        foreach (var p in pages.EnumerateObject())
        {
            var o = p.Value;
            if (!o.TryGetProperty("imageinfo", out var infos) || infos.GetArrayLength() == 0) continue;
            var info = infos[0];
            int w = info.GetProperty("width").GetInt32(), h = info.GetProperty("height").GetInt32();
            if (w < q.MinWidth || w < h * 1.2) continue;                 // wide images that meet the chosen quality

            var full = info.TryGetProperty("thumburl", out var t) ? t.GetString() : null;
            full ??= info.GetProperty("url").GetString() ?? "";
            var thumb = full.Replace("/1920px-", "/500px-");
            int index = o.TryGetProperty("index", out var ix) ? ix.GetInt32() : 0;
            found.Add((index, new RemoteWallpaper("wm-" + p.Name, thumb, full, $"{w}x{h}", Name)));
        }
        list.AddRange(found.OrderBy(f => f.Index).Select(f => f.Item));
        return list;
    }
}
