using System.Diagnostics;
using System.IO;
using System.Net.Http;
namespace CustomWin.Services.Downloads;

public static class FileDownloader
{
    static readonly HttpClient Http = Create();

    static HttpClient Create()
    {
        var c = new HttpClient { Timeout = Timeout.InfiniteTimeSpan };
        c.DefaultRequestHeaders.UserAgent.ParseAdd(
            "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36");
        c.DefaultRequestHeaders.Accept.ParseAdd("*/*");
        return c;
    }

    /// <summary>
    /// Streams to disk. Reports (bytes so far, total or null) about 7 times a second, so the UI can show a real bar
    /// when the size is known and a moving bar with MB counter when it is not.
    /// </summary>
    public static async Task DownloadAsync(string url, string dest, IProgress<(long Bytes, long? Total)>? progress, CancellationToken ct = default)
    {
        Net.RequireHttps(url);
        Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
        var tmp = dest + ".part";

        using var resp = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        resp.EnsureSuccessStatusCode();
        var mediaType = resp.Content.Headers.ContentType?.MediaType ?? "";
        if (mediaType.Contains("html", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("The server returned a web page, not a file.");
        long? total = resp.Content.Headers.ContentLength;
        if (total is > 6_000_000_000) throw new InvalidDataException("The file is larger than allowed.");

        progress?.Report((0, total));
        await using (var src = await resp.Content.ReadAsStreamAsync(ct))
        await using (var dst = File.Create(tmp))
        {
            var buf = new byte[81920];
            long read = 0;
            int n;
            var sw = Stopwatch.StartNew();
            long lastTick = -1000;
            while ((n = await src.ReadAsync(buf, ct)) > 0)
            {
                await dst.WriteAsync(buf.AsMemory(0, n), ct);
                read += n;
                if (sw.ElapsedMilliseconds - lastTick >= 150)
                {
                    lastTick = sw.ElapsedMilliseconds;
                    progress?.Report((read, total));
                }
            }
            progress?.Report((read, total ?? read));
        }

        if (!LooksLikeInstaller(tmp, dest))
        {
            try { File.Delete(tmp); } catch { }
            throw new InvalidDataException("The downloaded file is not a valid installer.");
        }
        if (File.Exists(dest)) File.Delete(dest);
        File.Move(tmp, dest);
    }

    /// <summary>Real signature check: .exe starts with "MZ", .msi is an OLE document.</summary>
    static bool LooksLikeInstaller(string file, string dest)
    {
        var info = new FileInfo(file);
        if (info.Length < 100 * 1024) return false;
        var head = new byte[4];
        using (var fs = File.OpenRead(file)) fs.ReadExactly(head, 0, 4);
        return Path.GetExtension(dest).ToLowerInvariant() switch
        {
            ".exe" => head[0] == 0x4D && head[1] == 0x5A,
            ".msi" => head[0] == 0xD0 && head[1] == 0xCF && head[2] == 0x11 && head[3] == 0xE0,
            _ => true
        };
    }
}
