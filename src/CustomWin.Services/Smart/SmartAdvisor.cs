using System.Diagnostics;
using System.IO;
using CustomWin.Core.Localization;
using CustomWin.Native.Memory;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Tweaks;
namespace CustomWin.Services.Smart;

public enum Severity { Info, Warn, Bad }

/// <param name="ActionIds">tweak ids, or "@ram" / "@temp"; empty when there is nothing to click</param>
public sealed record Suggestion(string Id, string Icon, string Text, Severity Level, string[] ActionIds);
public sealed record SmartReport(int Score, List<Suggestion> Items);

/// <summary>
/// Reads the real state of this PC (memory, disk, temp files, uptime, privacy and security settings) and proposes
/// safe fixes. Everything runs locally; nothing is sent anywhere. Only reversible, non-destructive fixes are offered.
/// </summary>
public static class SmartAdvisor
{
    public static SmartReport Analyze()
    {
        var items = new List<Suggestion>();
        int score = 100;

        // Memory pressure
        var (total, available) = MemoryInfo.Get();
        if (total > 0)
        {
            double used = (total - available) * 100.0 / total;
            if (used >= 80) { items.Add(new("ram", "\uE9D9", Loc.F("smart.ram", $"{used:0}"), Severity.Bad, new[] { "@ram" })); score -= 15; }
            else if (used >= 65) { items.Add(new("ram", "\uE9D9", Loc.F("smart.ram", $"{used:0}"), Severity.Warn, new[] { "@ram" })); score -= 7; }
        }

        // Low-RAM PC: lighter visuals feel faster
        if (total > 0 && total < 8L * 1024 * 1024 * 1024)
        {
            var heavy = new[] { "transparency", "window-anim", "menu-delay" }.Where(id => !IsOn(id)).ToArray();
            if (heavy.Length > 0)
            {
                items.Add(new("lowram", "\uEC4A", Loc.F("smart.lowram", TempCleaner.FormatSize(total)), Severity.Warn, heavy));
                score -= 5;
            }
        }

        // Temporary files
        long temp = DirSize(Path.GetTempPath(), 2500);
        if (temp >= 500L * 1048576) { items.Add(new("temp", "\uE74D", Loc.F("smart.temp", TempCleaner.FormatSize(temp)), Severity.Bad, new[] { "@temp" })); score -= 12; }
        else if (temp >= 150L * 1048576) { items.Add(new("temp", "\uE74D", Loc.F("smart.temp", TempCleaner.FormatSize(temp)), Severity.Warn, new[] { "@temp" })); score -= 5; }

        // Browser cache
        long cache = BrowserCache.Size(2000);
        if (cache >= 300L * 1048576) { items.Add(new("cache", "\uE774", Loc.F("smart.cache", TempCleaner.FormatSize(cache)), Severity.Info, new[] { "browser-cache" })); score -= 3; }

        // System drive space
        try
        {
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            double free = d.AvailableFreeSpace * 100.0 / d.TotalSize;
            if (free < 10) { items.Add(new("disk", "\uEDA2", Loc.F("smart.disk", $"{free:0}"), Severity.Bad, new[] { "@temp", "browser-cache" })); score -= 15; }
            else if (free < 20) { items.Add(new("disk", "\uEDA2", Loc.F("smart.disk", $"{free:0}"), Severity.Warn, new[] { "@temp", "browser-cache" })); score -= 8; }
        }
        catch { }

        // Uptime
        double days = TimeSpan.FromMilliseconds(Environment.TickCount64).TotalDays;
        if (days >= 7) { items.Add(new("uptime", "\uE7E8", Loc.F("smart.uptime", $"{days:0}"), Severity.Info, Array.Empty<string>())); score -= 3; }

        // Security: hidden extensions make fake files (invoice.pdf.exe) easier to fall for
        if (!IsOn("file-ext")) { items.Add(new("ext", "\uE7C3", Loc.T("smart.ext"), Severity.Warn, new[] { "file-ext" })); score -= 6; }

        // Privacy protections
        var privacy = new[] { "no-suggestions", "adid", "tailored" }.Where(id => !IsOn(id)).ToArray();
        if (privacy.Length > 0)
        {
            items.Add(new("privacy", "\uE72E", Loc.F("smart.privacy", privacy.Length.ToString()), Severity.Info, privacy));
            score -= Math.Min(8, privacy.Length * 3);
        }

        return new SmartReport(Math.Clamp(score, 0, 100), items);
    }

    /// <summary>Runs the fixes of one suggestion.</summary>
    public static void Apply(Suggestion s)
    {
        foreach (var id in s.ActionIds)
        {
            try
            {
                if (id == "@ram") MemoryCleaner.Clean();
                else if (id == "@temp") TempCleaner.Clean();
                else
                {
                    var t = TweakCatalog.All.FirstOrDefault(x => x.Id == id);
                    if (t == null) continue;
                    if (t.Execute != null) t.Execute(); else t.SetState(true);
                }
            }
            catch { }
        }
    }

    static bool IsOn(string tweakId)
    {
        try { return TweakCatalog.All.First(t => t.Id == tweakId).GetState(); }
        catch { return true; }                       // if unknown, don't nag
    }

    static long DirSize(string dir, int maxMs)
    {
        var sw = Stopwatch.StartNew();
        long total = 0;
        if (!Directory.Exists(dir)) return 0;
        var opt = new EnumerationOptions { RecurseSubdirectories = true, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint };
        foreach (var f in Directory.EnumerateFiles(dir, "*", opt))
        {
            try { total += new FileInfo(f).Length; } catch { }
            if (sw.ElapsedMilliseconds > maxMs) break;
        }
        return total;
    }
}
