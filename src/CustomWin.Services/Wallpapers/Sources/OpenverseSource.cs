using System.Net.Http;
using System.Text.Json;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Models;
namespace CustomWin.Services.Wallpapers.Sources;

/// <summary>Openverse: openly licensed photos (needs a search text). Order = Openverse's own relevance.</summary>
public sealed class OpenverseSource : IWallpaperSource
{
    public string Name => "Openverse";

    public async Task<List<RemoteWallpaper>> SearchAsync(WallpaperQuery q, CancellationToken ct)
    {
        var list = new List<RemoteWallpaper>();
        if (string.IsNullOrWhiteSpace(q.Text)) return list;

        var url = $"https://api.openverse.org/v1/images/?q={Uri.EscapeDataString(q.Text)}&page={q.Page}"
                + "&page_size=20&aspect_ratio=wide&size=large";

        using var stream = await Web.Http.GetStreamAsync(url, ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        foreach (var e in doc.RootElement.GetProperty("results").EnumerateArray())
        {
            var full = e.TryGetProperty("url", out var u) ? u.GetString() : null;
            if (string.IsNullOrEmpty(full)) continue;
            int w = e.TryGetProperty("width", out var wp) && wp.ValueKind == JsonValueKind.Number ? wp.GetInt32() : 0;
            int h = e.TryGetProperty("height", out var hp) && hp.ValueKind == JsonValueKind.Number ? hp.GetInt32() : 0;
            if (w < q.MinWidth) continue;
            var thumb = e.TryGetProperty("thumbnail", out var tp) ? tp.GetString() : null;
            list.Add(new RemoteWallpaper("ov-" + e.GetProperty("id").GetString(),
                string.IsNullOrEmpty(thumb) ? full : thumb, full, $"{w}x{h}", Name));
        }
        return list;
    }
}
