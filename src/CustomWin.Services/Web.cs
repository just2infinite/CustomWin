using System.Net;
using System.Net.Http;
namespace CustomWin.Services;

internal static class Web
{
    /// <summary>Descriptive client for APIs (Wikimedia asks for a real user agent).</summary>
    public static readonly HttpClient Http =
        Create("CustomWin/1.1 (open-source Windows customization tool)", 100);

    /// <summary>Browser-like client for vendor pages and downloads (some servers reject unknown agents).</summary>
    public static readonly HttpClient Browser =
        Create("Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0 Safari/537.36", 60);

    static HttpClient Create(string agent, int timeoutSeconds)
    {
        var handler = new HttpClientHandler { AutomaticDecompression = DecompressionMethods.All };
        var c = new HttpClient(handler) { Timeout = TimeSpan.FromSeconds(timeoutSeconds) };
        c.DefaultRequestHeaders.UserAgent.ParseAdd(agent);
        return c;
    }
}
