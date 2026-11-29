using System.Net.Http;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace CustomWin.Services.Downloads;

/// <summary>
/// Reads the official installer link from Microsoft's public winget manifests (github.com/microsoft/winget-pkgs).
/// Lets CustomWin download winget-listed apps itself, with a real progress bar and no winget.exe needed.
/// </summary>
public static class WingetManifest
{
    static readonly Dictionary<string, string?> Cache = new();

    public static async Task<string?> ResolveInstallerUrlAsync(string id, CancellationToken ct = default)
    {
        if (!Regex.IsMatch(id, @"^[A-Za-z0-9.+\-]{2,100}$")) return null;
        lock (Cache) { if (Cache.TryGetValue(id, out var hit)) return hit; }

        var parts = id.Split('.');
        var folder = $"manifests/{char.ToLowerInvariant(parts[0][0])}/{string.Join("/", parts.Select(Uri.EscapeDataString))}";

        using var req = new HttpRequestMessage(HttpMethod.Get,
            $"https://api.github.com/repos/microsoft/winget-pkgs/contents/{folder}");
        req.Headers.Accept.ParseAdd("application/vnd.github+json");
        using var resp = await Web.Browser.SendAsync(req, ct);
        if (!resp.IsSuccessStatusCode) return null;

        using var doc = JsonDocument.Parse(await resp.Content.ReadAsStringAsync(ct));
        var versions = doc.RootElement.EnumerateArray()
            .Where(e => e.GetProperty("type").GetString() == "dir")
            .Select(e => e.GetProperty("name").GetString()!)
            .ToList();

        string? found = null;
        foreach (var v in versions.OrderByDescending(VersionKey).Take(4))
        {
            var raw = "https://raw.githubusercontent.com/microsoft/winget-pkgs/master/" +
                      $"{folder}/{Uri.EscapeDataString(v)}/{Uri.EscapeDataString(id)}.installer.yaml";
            string yaml;
            try { yaml = await Web.Browser.GetStringAsync(raw, ct); } catch { continue; }
            found = PickInstallerUrl(yaml);
            if (found != null) break;
        }

        lock (Cache) { Cache[id] = found; }
        return found;
    }

    static Version VersionKey(string v)
    {
        var m = Regex.Match(v, @"\d+(\.\d+){0,3}");
        if (!m.Success) return new Version(0, 0);
        var text = m.Value.Contains('.') ? m.Value : m.Value + ".0";
        return Version.TryParse(text, out var r) ? r : new Version(0, 0);
    }

    /// <summary>Minimal reader for the "Installers:" list. Prefers x64, then neutral, and an English installer.</summary>
    static string? PickInstallerUrl(string yaml)
    {
        var blocks = new List<Dictionary<string, string>>();
        Dictionary<string, string>? cur = null;
        bool inInstallers = false;

        foreach (var rawLine in yaml.Split('\n'))
        {
            var line = rawLine.TrimEnd('\r');
            if (line.StartsWith("Installers:")) { inInstallers = true; continue; }
            if (!inInstallers || line.Trim().Length == 0) continue;

            var t = line.TrimStart();
            bool newBlock = t.StartsWith("- Architecture:") || t.StartsWith("- InstallerType:")
                         || t.StartsWith("- InstallerLocale:") || t.StartsWith("- InstallerUrl:") || t.StartsWith("- Scope:");
            if (!newBlock && !char.IsWhiteSpace(line[0]) && !line.StartsWith("-") && line.Contains(':'))
            {
                inInstallers = false;                                   // next top-level key: the list is over
                continue;
            }
            if (newBlock) { cur = new Dictionary<string, string>(); blocks.Add(cur); t = t[2..]; }
            if (cur == null) continue;

            var m = Regex.Match(t, @"^([A-Za-z0-9]+):\s*(.*)$");
            if (m.Success) cur[m.Groups[1].Value] = m.Groups[2].Value.Trim().Trim('"', '\'');
        }

        static int Rank(Dictionary<string, string> b)
        {
            b.TryGetValue("Architecture", out var arch);
            int a = arch switch { "x64" => 0, "neutral" => 1, "x86" => 2, null => 1, _ => 5 };
            if (b.TryGetValue("InstallerLocale", out var loc) && !loc.StartsWith("en-")) a += 10;
            return a;
        }

        return blocks
            .Where(b => b.TryGetValue("InstallerUrl", out var u) && u.StartsWith("https://") && !u.Contains('{'))
            .OrderBy(Rank)
            .Select(b => b["InstallerUrl"])
            .FirstOrDefault();
    }
}
