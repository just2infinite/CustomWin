using System.IO;
using System.Net.Http;
namespace CustomWin.Services;

public static class Net
{
    /// <summary>Only HTTPS links are ever used for downloads.</summary>
    public static void RequireHttps(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var u) || u.Scheme != Uri.UriSchemeHttps)
            throw new InvalidDataException("Only HTTPS links are allowed.");
    }

    /// <summary>Downloads a resource into memory with a size limit (thumbnails, icons, wallpapers).</summary>
    public static async Task<byte[]> GetBytesAsync(string url, int timeoutSeconds = 15, int maxBytes = 20_000_000)
    {
        RequireHttps(url);
        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        using var resp = await Web.Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cts.Token);
        resp.EnsureSuccessStatusCode();
        if (resp.Content.Headers.ContentLength is long len && len > maxBytes)
            throw new InvalidDataException("The file is larger than allowed.");

        await using var stream = await resp.Content.ReadAsStreamAsync(cts.Token);
        using var ms = new MemoryStream();
        var buf = new byte[81920];
        int n;
        while ((n = await stream.ReadAsync(buf, cts.Token)) > 0)
        {
            ms.Write(buf, 0, n);
            if (ms.Length > maxBytes) throw new InvalidDataException("The file is larger than allowed.");
        }
        return ms.ToArray();
    }
}
