using System.IO;
namespace CustomWin.Services.Cleanup;

public static class BrowserCache
{
    static readonly string[] ChromiumRoots =
    {
        @"Google\Chrome\User Data", @"Microsoft\Edge\User Data",
        @"BraveSoftware\Brave-Browser\User Data", @"Vivaldi\User Data"
    };
    static readonly string[] CacheFolders = { "Cache", "Code Cache", "GPUCache" };

    /// <summary>Cache folders only (never passwords, cookies or history).</summary>
    static IEnumerable<string> CacheDirs()
    {
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        foreach (var r in ChromiumRoots)
        {
            var root = Path.Combine(local, r);
            if (!Directory.Exists(root)) continue;
            foreach (var profile in Directory.GetDirectories(root))
            {
                var n = Path.GetFileName(profile);
                if (n != "Default" && !n.StartsWith("Profile")) continue;
                foreach (var sub in CacheFolders) yield return Path.Combine(profile, sub);
            }
        }

        foreach (var opera in new[] { "Opera Stable", "Opera GX Stable" })
            yield return Path.Combine(local, "Opera Software", opera, "Cache");

        var ff = Path.Combine(local, "Mozilla", "Firefox", "Profiles");
        if (Directory.Exists(ff))
            foreach (var profile in Directory.GetDirectories(ff))
                yield return Path.Combine(profile, "cache2");
    }

    public static long Clear()
    {
        long freed = 0;
        foreach (var d in CacheDirs()) freed += TempCleaner.DeleteFilesIn(d);
        return freed;
    }

    public static long Size(int maxMs = 2500)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        long total = 0;
        var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var d in CacheDirs())
        {
            if (!Directory.Exists(d)) continue;
            foreach (var f in Directory.EnumerateFiles(d, "*", opt))
            {
                try { total += new FileInfo(f).Length; } catch { }
                if (sw.ElapsedMilliseconds > maxMs) return total;
            }
        }
        return total;
    }
}
