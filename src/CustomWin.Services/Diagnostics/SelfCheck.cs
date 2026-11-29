using System.Net.Http;
using CustomWin.Core.Abstractions;
using CustomWin.Core.Localization;
using CustomWin.Core.Models;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Downloads;
using CustomWin.Services.Tweaks;
using CustomWin.Services.Wallpapers;
namespace CustomWin.Services.Diagnostics;

public sealed record CheckResult(string Area, string Name, bool Ok, string Detail);

/// <summary>Tests the real behaviour on THIS PC: tweaks, wallpaper sources, download links, live wallpaper host.</summary>
public static class SelfCheck
{
    public static async Task<List<CheckResult>> RunAsync(Action<string>? status = null)
    {
        var res = new List<CheckResult>();
        var v = Environment.OSVersion.Version;
        res.Add(new("System", "Windows", v.Build >= 17763,
            $"Build {v.Build}, {(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")}"));

        status?.Invoke(Loc.T("tab.basic"));
        foreach (var t in TweakCatalog.Basic.Concat(TweakCatalog.Advanced).Concat(TweakCatalog.Customize).Where(t => !t.IsAction))
            res.Add(TestTweak(t));

        status?.Invoke(Loc.T("nav.bg"));
        foreach (var s in new WallpaperSearch().Sources)
            res.Add(await TestSource(s));

        status?.Invoke(Loc.T("tab.dl"));
        var winget = WingetDownloader.Version();
        res.Add(new("Downloads", "winget", winget != null,
            winget != null ? $"Available ({winget}): used as a fallback" : "Not installed: no fallback if a direct link fails"));

        res.Add(await TestManifestAsync());

        using var gate = new SemaphoreSlim(6);
        var links = await Task.WhenAll(AppCatalog.All.Select(async a =>
        {
            await gate.WaitAsync();
            try { return await TestLink(a); } finally { gate.Release(); }
        }));
        res.AddRange(links);
        return res;
    }

    static CheckResult TestTweak(TweakDefinition t)
    {
        var name = Loc.T($"tw.{t.Id}.t");
        try
        {
            bool before = t.GetState();
            t.SetState(!before);
            bool flipped = t.GetState();
            t.SetState(before);
            bool restored = t.GetState();
            bool ok = flipped == !before && restored == before;
            return new("Tweaks", name, ok, ok
                ? "Works (switched on/off and restored)"
                : $"Windows did not accept the change (before={before}, after={flipped}, restored={restored})");
        }
        catch (Exception ex) { return new("Tweaks", name, false, ex.Message); }
    }

    static async Task<CheckResult> TestSource(IWallpaperSource s)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(25));
            var items = await s.SearchAsync(new WallpaperQuery(s.Name == "Bing Daily" ? "" : "nature", 1, WallSort.Relevance, 1920), cts.Token);
            if (items.Count == 0) return new("Wallpapers", s.Name, false, "Connected, but returned no results.");
            var bytes = await Net.GetBytesAsync(items[0].ThumbUrl);
            return new("Wallpapers", s.Name, bytes.Length > 1000, $"{items.Count} results, thumbnails load");
        }
        catch (Exception ex) { return new("Wallpapers", s.Name, false, ex.Message); }
    }

    static async Task<CheckResult> TestManifestAsync()
    {
        try
        {
            var url = await WingetManifest.ResolveInstallerUrlAsync("Mozilla.Thunderbird");
            return new("Downloads", "winget manifests", url != null,
                url != null ? "Official manifests reachable: " + new Uri(url).Host
                            : "Could not read the winget manifests (GitHub unreachable or rate-limited).");
        }
        catch (Exception ex) { return new("Downloads", "winget manifests", false, ex.Message); }
    }

    static async Task<CheckResult> TestLink(AppEntry e)
    {
        if (e.Direct.Length == 0 && e.ResolveFrom == null && e.WingetId != null)
            return new("Downloads", e.Name, true, "Resolved at download time from the official winget manifest.");

        try
        {
            foreach (var url in await LinkResolver.ResolveAsync(e))
            {
                try
                {
                    using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                    using var req = new HttpRequestMessage(HttpMethod.Get, url);
                    using var resp = await Web.Browser.SendAsync(req, HttpCompletionOption.ResponseHeadersRead, cts.Token);
                    var type = resp.Content.Headers.ContentType?.MediaType ?? "";
                    if (resp.IsSuccessStatusCode && !type.Contains("html", StringComparison.OrdinalIgnoreCase))
                    {
                        var len = resp.Content.Headers.ContentLength;
                        var host = resp.RequestMessage?.RequestUri?.Host ?? "";
                        return new("Downloads", e.Name, true, $"OK  {host}  {(len is > 0 ? TempCleaner.FormatSize(len.Value) : "")}".TrimEnd());
                    }
                }
                catch { }
            }
            return new("Downloads", e.Name, false, e.WingetId != null
                ? $"Direct links failed. Fallback: winget ({e.WingetId}), then the official page."
                : "No working direct link. The official page will open.");
        }
        catch (Exception ex) { return new("Downloads", e.Name, false, ex.Message); }
    }
}
