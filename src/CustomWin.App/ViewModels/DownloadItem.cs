using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows.Media;
using CustomWin.Core.Localization;
using CustomWin.Core.Models;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Downloads;
using CustomWin.Services.Security;
namespace CustomWin.App.ViewModels;

public sealed class DownloadItem : INotifyPropertyChanged
{
    static readonly HashSet<string> InstallerExts =
        new(StringComparer.OrdinalIgnoreCase) { ".exe", ".msi", ".msix", ".msixbundle", ".appx", ".appxbundle", ".zip" };

    public event PropertyChangedEventHandler? PropertyChanged;
    public AppEntry Entry { get; }
    string? _filePath;
    bool _finished;

    public DownloadItem(AppEntry e) => Entry = e;

    public static string DownloadsDir => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads", "CustomWin");

    public string Name => Entry.Name;
    public string Description => Loc.IsRtl ? Entry.DescAr : Entry.DescEn;

    public string Icon => Entry.Category switch
    {
        "Browsers" => "\uE774",
        "Communication" => "\uE8BD",
        "Media" => "\uE8D6",
        "Gaming" => "\uE7FC",
        "Development" => "\uE943",
        "Office" => "\uE7C3",
        "Security" => "\uE72E",
        "Customization" => "\uE790",
        _ => "\uE713"
    };

    public string SourceText
    {
        get
        {
            string? src = Entry.ResolveFrom != null && Entry.ResolveFrom.StartsWith("github:") ? "https://github.com"
                        : Entry.ResolveFrom ?? (Entry.Direct.Length > 0 ? Entry.Direct[0] : Entry.Page);
            string host = Uri.TryCreate(src, UriKind.Absolute, out var u) ? u.Host : src;
            return Loc.F("dl.source", host);
        }
    }

    ImageSource? _iconImage;
    public ImageSource? IconImage { get => _iconImage; set { _iconImage = value; Raise(); Raise(nameof(HasIconImage)); } }
    public bool HasIconImage => _iconImage != null;

    bool _trustChecked; public bool TrustChecked { get => _trustChecked; private set { _trustChecked = value; Raise(); } }
    bool _trustBad; public bool TrustBad { get => _trustBad; private set { _trustBad = value; Raise(); } }
    string _trustText = ""; public string TrustText { get => _trustText; private set { _trustText = value; Raise(); } }

    bool _selected; public bool IsSelected { get => _selected; set { _selected = value; Raise(); } }
    double _progress; public double Progress { get => _progress; set { _progress = value; Raise(); } }
    bool _indeterminate; public bool Indeterminate { get => _indeterminate; set { _indeterminate = value; Raise(); } }
    string _status = ""; public string Status { get => _status; set { _status = value; Raise(); } }
    string _error = ""; public string ErrorText { get => _error; set { _error = value; Raise(); } }
    bool _showBar; public bool ProgressVisible { get => _showBar; set { _showBar = value; Raise(); } }
    bool _canInstall; public bool CanInstall { get => _canInstall; set { _canInstall = value; Raise(); } }
    bool _canOpenPage; public bool CanOpenPage { get => _canOpenPage; set { _canOpenPage = value; Raise(); } }

    public void Queue()
    {
        _finished = false;
        Progress = 0; Indeterminate = false; ProgressVisible = true; CanInstall = false; CanOpenPage = false;
        ErrorText = "";
        Status = Loc.T("dl.queued");
    }

    /// <summary>
    /// Order: official direct/latest links, then the official winget manifest link (real progress bar),
    /// then winget itself, then the vendor's page. The reason of the last failure is shown on the card.
    /// </summary>
    public async Task DownloadAsync()
    {
        ProgressVisible = true;
        ErrorText = "";

        if (Entry.Direct.Length == 0 && Entry.ResolveFrom == null && Entry.WingetId == null)
        {
            OpenPage();
            _finished = true;
            ProgressVisible = false;
            Status = Loc.T("dl.opened");
            return;
        }

        string? lastError = null;
        Status = Loc.T("dl.resolving");
        Indeterminate = true;

        foreach (var url in await LinkResolver.ResolveAsync(Entry))
        {
            lastError = await TryUrlAsync(url);
            if (lastError == null) return;
        }

        if (Entry.WingetId != null)
        {
            Status = Loc.T("dl.winget");
            Indeterminate = true;
            try
            {
                var link = await WingetManifest.ResolveInstallerUrlAsync(Entry.WingetId);
                if (link != null)
                {
                    lastError = await TryUrlAsync(link);
                    if (lastError == null) return;
                }
                else lastError ??= "official manifest not found";
            }
            catch (Exception ex) { lastError = Short(ex); }

            // Last resort: winget itself (moving bar + MB counter).
            Status = Loc.T("dl.winget");
            try
            {
                var prog = new Progress<(long Bytes, long? Total)>(p => { if (!_finished) ShowProgress(p.Bytes, p.Total); });
                var file = await WingetDownloader.DownloadAsync(Entry.WingetId, Path.Combine(DownloadsDir, "_winget", Entry.Id), prog);
                await FinishAsync(file);
                return;
            }
            catch (Exception ex) { lastError ??= Short(ex); }
        }

        _finished = true;
        Indeterminate = false;
        Status = Loc.T("dl.failed");
        ErrorText = lastError != null ? Loc.F("dl.failed.why", lastError) : "";
        CanOpenPage = true;                                  // fall back to the vendor's own page
    }

    /// <returns>null on success, otherwise a short reason</returns>
    async Task<string?> TryUrlAsync(string url)
    {
        try
        {
            var dest = DestFor(url);
            Progress = 0;
            Indeterminate = true;
            Status = Loc.T("dl.downloading");
            var prog = new Progress<(long Bytes, long? Total)>(p => { if (!_finished) ShowProgress(p.Bytes, p.Total); });
            await FileDownloader.DownloadAsync(url, dest, prog);
            await FinishAsync(dest);
            return null;
        }
        catch (Exception ex) { return Short(ex); }
    }

    void ShowProgress(long bytes, long? total)
    {
        if (total is > 0)
        {
            Indeterminate = false;
            double pct = Math.Min(99, bytes * 100.0 / total.Value);
            Progress = pct;
            Status = $"{pct:0}%  ·  {TempCleaner.FormatSize(bytes)} / {TempCleaner.FormatSize(total.Value)}";
        }
        else
        {
            Indeterminate = true;                            // size unknown: moving bar + how much was downloaded
            Status = TempCleaner.FormatSize(bytes);
        }
    }

    async Task FinishAsync(string path)
    {
        _finished = true;
        _filePath = path;
        Indeterminate = false;
        Progress = 100;
        Status = Loc.T("dl.done");
        CanInstall = true;
        IsSelected = false;
        await CheckSignatureAsync(path);
    }

    /// <summary>The file keeps the type of the real installer (exe, msi, msix, zip).</summary>
    string DestFor(string url)
    {
        string ext;
        try { ext = Path.GetExtension(new Uri(url).AbsolutePath); } catch { ext = ""; }
        if (!InstallerExts.Contains(ext)) ext = Path.GetExtension(Entry.FileName);
        return Path.Combine(DownloadsDir, Path.GetFileNameWithoutExtension(Entry.FileName) + ext.ToLowerInvariant());
    }

    static string Short(Exception ex)
    {
        if (ex is HttpRequestException h && h.StatusCode != null) return $"HTTP {(int)h.StatusCode}";
        var m = ex.Message;
        return m.Length > 90 ? m[..90] : m;
    }

    /// <summary>Verifies the digital signature of a downloaded installer before it is offered for install.</summary>
    async Task CheckSignatureAsync(string path)
    {
        var ext = Path.GetExtension(path).ToLowerInvariant();
        if (ext is not (".exe" or ".msi" or ".msix" or ".msixbundle" or ".appx" or ".appxbundle")) return;
        var info = await Task.Run(() => InstallerCheck.Inspect(path));
        TrustChecked = true;
        TrustBad = !info.Trusted;
        TrustText = info.Trusted ? Loc.F("dl.trust.ok", info.Publisher ?? "?") : Loc.T("dl.trust.bad");
    }

    public void Install()
    {
        if (_filePath == null) return;
        try { Process.Start(new ProcessStartInfo(_filePath) { UseShellExecute = true }); } catch { }
    }

    public void OpenPage()
    {
        if (!Entry.Page.StartsWith("https://", StringComparison.Ordinal)) return;       // only web pages, never other schemes
        try { Process.Start(new ProcessStartInfo(Entry.Page) { UseShellExecute = true }); } catch { }
    }

    void Raise([CallerMemberName] string? n = null) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
}
