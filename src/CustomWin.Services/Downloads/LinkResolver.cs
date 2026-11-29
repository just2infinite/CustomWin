using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
using CustomWin.Core.Models;
namespace CustomWin.Services.Downloads;

/// <summary>Builds the ordered list of official URLs to try: latest-from-vendor first, then fixed direct links.</summary>
public static class LinkResolver
{
    public static async Task<List<string>> ResolveAsync(AppEntry e, CancellationToken ct = default)
    {
        var urls = new List<string>();
        if (e.ResolveFrom != null && e.ResolvePattern != null)
        {
            try
            {
                if (e.ResolveFrom.StartsWith("github:"))
                {
                    var repo = e.ResolveFrom[7..];
                    using var req = new HttpRequestMessage(HttpMethod.Get, $"https://api.github.com/repos/{repo}/releases/latest");
                    req.Headers.Accept.ParseAdd("application/vnd.github+json");
                    using var resp = await Web.Browser.SendAsync(req, ct);
                    resp.EnsureSuccessStatusCode();
                    await using var stream = await resp.Content.ReadAsStreamAsync(ct);
                    using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
                    foreach (var a in doc.RootElement.GetProperty("assets").EnumerateArray())
                    {
                        var name = a.GetProperty("name").GetString() ?? "";
                        if (Regex.IsMatch(name, e.ResolvePattern))
                        {
                            var asset = a.GetProperty("browser_download_url").GetString() ?? "";
                            if (IsTrusted(asset, "github.com")) urls.Add(asset);
                            break;
                        }
                    }
                }
                else
                {
                    var html = await Web.Browser.GetStringAsync(e.ResolveFrom, ct);
                    var m = Regex.Match(html, e.ResolvePattern);
                    if (m.Success)
                    {
                        var link = (e.ResolveBase ?? "") + m.Groups[1].Value;
                        if (Uri.TryCreate(e.ResolveFrom, UriKind.Absolute, out var page) && IsTrusted(link, page.Host)) urls.Add(link);
                    }
                }
            }
            catch { }
        }
        urls.AddRange(e.Direct.Where(u => Uri.TryCreate(u, UriKind.Absolute, out var x) && x.Scheme == Uri.UriSchemeHttps));
        return urls;
    }

    /// <summary>A resolved link must be HTTPS and must be on the same site that published it.</summary>
    static bool IsTrusted(string url, string host) =>
        Uri.TryCreate(url, UriKind.Absolute, out var u) && u.Scheme == Uri.UriSchemeHttps
        && (u.Host == host || u.Host.EndsWith("." + host, StringComparison.OrdinalIgnoreCase));
}
