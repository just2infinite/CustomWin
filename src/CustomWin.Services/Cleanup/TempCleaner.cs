using System.IO;
namespace CustomWin.Services.Cleanup;

public static class TempCleaner
{
    /// <summary>Deletes files in a folder. Locked files are skipped. Returns bytes freed.</summary>
    public static long DeleteFilesIn(string dir, bool recursive = true)
    {
        long freed = 0;
        if (!Directory.Exists(dir)) return 0;
        var opt = new EnumerationOptions
        {
            RecurseSubdirectories = recursive,
            IgnoreInaccessible = true,
            AttributesToSkip = FileAttributes.ReparsePoint
        };
        foreach (var f in Directory.EnumerateFiles(dir, "*", opt))
        {
            try { long len = new FileInfo(f).Length; File.Delete(f); freed += len; } catch { }
        }
        return freed;
    }

    public static long Clean() => DeleteFilesIn(Path.GetTempPath());

    public static string FormatSize(long bytes)
    {
        string[] u = { "B", "KB", "MB", "GB" };
        double v = bytes; int i = 0;
        while (v >= 1024 && i < u.Length - 1) { v /= 1024; i++; }
        return $"{v:0.#} {u[i]}";
    }
}
