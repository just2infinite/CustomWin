using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using CustomWin.App.ViewModels;
using CustomWin.Core.Localization;
using CustomWin.Services.Downloads;
namespace CustomWin.App.Views;

public partial class DownloadsView : UserControl
{
    static readonly string[] Categories = { "Browsers", "Communication", "Media", "Office", "Development", "Utilities", "System", "Security", "Customization", "Gaming" };

    readonly List<DownloadItem> _items = AppCatalog.All.Select(a => new DownloadItem(a)).ToList();
    readonly List<(TextBlock Header, ItemsControl List)> _sections = new();
    bool _busy;

    public DownloadsView()
    {
        InitializeComponent();
        var template = (DataTemplate)FindResource("DlCard");

        foreach (var cat in Categories)
        {
            var header = new TextBlock
            {
                Text = Loc.T("dl.cat." + cat), FontSize = 17, FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(2, 8, 0, 10)
            };
            header.SetResourceReference(TextBlock.ForegroundProperty, "Ink");

            var list = new ItemsControl
            {
                ItemTemplate = template,
                ItemsPanel = new ItemsPanelTemplate(new FrameworkElementFactory(typeof(WrapPanel))),
                ItemsSource = _items.Where(i => i.Entry.Category == cat).ToList()
            };
            Sections.Children.Add(header);
            Sections.Children.Add(list);
            _sections.Add((header, list));
        }
        foreach (var item in _items)
            item.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(DownloadItem.IsSelected)) UpdateCount(); };
        UpdateCount();
        _ = LoadIconsAsync();
    }

    void UpdateCount() => DlBtn.Content = Loc.F("dl.btn.n", _items.Count(i => i.IsSelected));

    void OnClear(object s, RoutedEventArgs e)
    {
        foreach (var i in _items) i.IsSelected = false;
    }

    /// <summary>Official logos load in the background; cards show a built-in icon until then.</summary>
    async Task LoadIconsAsync()
    {
        using var gate = new SemaphoreSlim(6);
        await Task.WhenAll(_items.Select(async i =>
        {
            await gate.WaitAsync();
            try
            {
                var img = await IconLoader.LoadAsync(i.Entry);
                if (img != null) i.IconImage = img;
            }
            finally { gate.Release(); }
        }));
    }

    void OnFilter(object s, TextChangedEventArgs e)
    {
        var q = FilterBox.Text.Trim();
        FilterHint.Visibility = q.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (var (header, list) in _sections)
        {
            list.Items.Filter = q.Length == 0
                ? null
                : o => ((DownloadItem)o).Name.Contains(q, StringComparison.OrdinalIgnoreCase);
            var visible = list.Items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            header.Visibility = visible;
            list.Visibility = visible;
        }
    }

    async void OnDownload(object s, RoutedEventArgs e)
    {
        if (_busy) return;
        var selected = _items.Where(i => i.IsSelected).ToList();
        if (selected.Count == 0) { DlStatus.Text = Loc.T("dl.none"); return; }

        _busy = true;
        DlBtn.IsEnabled = false;
        DlStatus.Text = "";
        foreach (var i in selected) i.Queue();
        foreach (var i in selected) await i.DownloadAsync();      // one at a time, each with its own 0-100% bar
        DlStatus.Text = Loc.T("dl.all");
        DlBtn.IsEnabled = true;
        _busy = false;
        UpdateCount();
    }

    void OnInstall(object s, RoutedEventArgs e)
    {
        if ((s as FrameworkElement)?.DataContext is not DownloadItem item) return;

        // Security: warn before running an installer whose digital signature could not be verified.
        if (item.TrustChecked && item.TrustBad)
        {
            var opts = Loc.IsRtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None;
            var answer = MessageBox.Show(Loc.T("dl.trust.warn"), "CustomWin", MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning, MessageBoxResult.No, opts);
            if (answer != MessageBoxResult.Yes) return;
        }
        item.Install();
    }

    void OnOfficial(object s, RoutedEventArgs e) =>
        ((s as FrameworkElement)?.DataContext as DownloadItem)?.OpenPage();

    void OnFolder(object s, RoutedEventArgs e)
    {
        try
        {
            Directory.CreateDirectory(DownloadItem.DownloadsDir);
            Process.Start("explorer.exe", $"\"{DownloadItem.DownloadsDir}\"");
        }
        catch { }
    }
}
