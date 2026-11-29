using System.Net.Http;
using System.Text.Json;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Models;
namespace CustomWin.Services.Wallpapers.Sources;

/// <summary>https://wallhaven.cc/help/api (SFW, no key). Best source for real wallpapers: sorting and size are done by the server.</summary>
public sealed class WallhavenSource : IWallpaperSource
{
    public string Name => "Wallhaven";

    public async Task<List<RemoteWallpaper>> SearchAsync(WallpaperQuery q, CancellationToken ct)
    {
        bool featured = string.IsNullOrWhiteSpace(q.Text);
        int w = q.MinWidth, h = w * 9 / 16;
        string sorting = q.Sort switch
        {
            WallSort.Newest => "date_added",
            WallSort.Popular => "views",
            _ => featured ? "toplist" : "relevance"
        };

        var url = "https://wallhaven.cc/api/v1/search?categories=100&purity=100"
                + $"&atleast={w}x{h}&page={q.Page}&q={Uri.EscapeDataString(q.Text)}&sorting={sorting}"
                + (sorting == "toplist" ? "&topRange=1M" : "");

        using var stream = await Web.Http.GetStreamAsync(url, ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        var list = new List<RemoteWallpaper>();
        foreach (var e in doc.RootElement.GetProperty("data").EnumerateArray())
        {
            list.Add(new RemoteWallpaper(
                "wh-" + e.GetProperty("id").GetString(),
                e.GetProperty("thumbs").GetProperty("large").GetString() ?? "",
                e.GetProperty("path").GetString() ?? "",
                e.TryGetProperty("resolution", out var r) ? r.GetString() ?? "" : "",
                Name));
        }
        return list;
    }
}
