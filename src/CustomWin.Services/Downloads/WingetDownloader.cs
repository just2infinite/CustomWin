using System.Diagnostics;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
namespace CustomWin.Services.Downloads;

/// <summary>
/// Last-resort fallback: "winget download" fetches the publisher's installer (hash-verified by winget).
/// Used only when the direct links and the manifest link both failed.
/// </summary>
public static class WingetDownloader
{
    static readonly Regex SizePair = new(@"([0-9.]+)\s*(KB|MB|GB)\s*/\s*([0-9.]+)\s*(KB|MB|GB)", RegexOptions.IgnoreCase);

    public static string? Version()
    {
        try
        {
            var psi = new ProcessStartInfo("winget", "--version")
            { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
            using var p = Process.Start(psi);
            if (p == null) return null;
            var o = p.StandardOutput.ReadToEnd().Trim();
            return p.WaitForExit(8000) && p.ExitCode == 0 ? o : null;
        }
        catch { return null; }
    }

    public static async Task<string> DownloadAsync(string id, string folder, IProgress<(long Bytes, long? Total)>? progress, CancellationToken ct = default)
    {
        if (!Regex.IsMatch(id, @"^[A-Za-z0-9.+\-]{2,100}$")) throw new ArgumentException("Invalid package id.");
        Directory.CreateDirectory(folder);
        foreach (var old in Directory.EnumerateFiles(folder)) { try { File.Delete(old); } catch { } }

        var psi = new ProcessStartInfo("winget",
            $"download --id {id} --exact --accept-package-agreements --accept-source-agreements --disable-interactivity -d \"{folder}\"")
        {
            UseShellExecute = false, CreateNoWindow = true,
            RedirectStandardOutput = true, RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8
        };
        using var p = Process.Start(psi) ?? throw new InvalidOperationException("winget could not start.");
        p.ErrorDataReceived += (_, _) => { };
        p.BeginErrorReadLine();

        // winget prints little when its output is redirected, so also watch the folder grow (moving bar + MB counter).
        bool parsed = false;
        var poller = Task.Run(async () =>
        {
            while (!p.HasExited)
            {
                try
                {
                    if (!parsed)
                    {
                        long size = Directory.EnumerateFiles(folder, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length);
                        progress?.Report((size, null));
                    }
                }
                catch { }
                await Task.Delay(700);
            }
        });

        var line = new StringBuilder();
        var buf = new char[256];
        int n;
        while ((n = await p.StandardOutput.ReadAsync(buf, 0, buf.Length)) > 0)
        {
            foreach (var c in buf.AsSpan(0, n))
            {
                if (c is '\r' or '\n')
                {
                    var m = SizePair.Match(line.ToString());
                    if (m.Success && progress != null)
                    {
                        double done = ToBytes(m.Groups[1].Value, m.Groups[2].Value), all = ToBytes(m.Groups[3].Value, m.Groups[4].Value);
                        if (all > 0) { parsed = true; progress.Report(((long)done, (long)all)); }
                    }
                    line.Clear();
                }
                else line.Append(c);
            }
        }
        await p.WaitForExitAsync(ct);
        await poller;
        if (p.ExitCode != 0) throw new InvalidOperationException("winget download failed.");

        return Directory.EnumerateFiles(folder)
                   .Where(f => !f.EndsWith(".yaml", StringComparison.OrdinalIgnoreCase))
                   .OrderByDescending(File.GetLastWriteTimeUtc)
                   .FirstOrDefault() ?? throw new FileNotFoundException("winget produced no installer.");
    }

    static double ToBytes(string value, string unit)
    {
        double.TryParse(value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v);
        return unit.ToUpperInvariant() switch { "KB" => v * 1024, "MB" => v * 1048576, _ => v * 1073741824 };
    }
}
