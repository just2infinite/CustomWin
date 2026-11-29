using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using CustomWin.App.ViewModels;
using CustomWin.Core.Localization;
using CustomWin.Core.Models;
using CustomWin.Services.Settings;
using CustomWin.Services.Wallpapers;
using CustomWin.UI.Animations;
namespace CustomWin.App.Views;

public partial class LibraryPage : UserControl
{
    readonly WallpaperSearch _search = new();
    readonly ObservableCollection<WallCard> _items = new();
    readonly HashSet<string> _seen = new();
    readonly SemaphoreSlim _gate = new(12);                      // thumbnails load 12 at a time

    string _query = "";
    int _minWidth = 1920;
    int _page = 1;
    int _generation;
    bool _loading;

    public LibraryPage()
    {
        InitializeComponent();
        WallGrid.ItemsSource = _items;
        Loaded += async (_, _) => { if (_items.Count == 0) await LoadAsync(true); };
    }

    async Task<ImageSource?> LoadThumbAsync(string url)
    {
        await _gate.WaitAsync();
        try { return await ThumbLoader.LoadAsync(url); }
        finally { _gate.Release(); }
    }

    /// <summary>
    /// Fast and ordered: every source and every thumbnail is requested at once, but cards are added strictly in
    /// result order, so the first wallpapers appear within a moment and nothing jumps around.
    /// </summary>
    async Task LoadAsync(bool reset)
    {
        if (_loading) return;
        _loading = true;
        if (reset)
        {
            _generation++;
            _page = 1;
            _items.Clear();
            _seen.Clear();
            LoadMore.Visibility = Visibility.Collapsed;
            CountText.Text = "";
        }
        int gen = _generation;
        StatusText.Text = Loc.T("lib.loading");
        Motion.Pulse(StatusText);
        try
        {
            var query = new WallpaperQuery(_query, _page, WallSort.Relevance, _minWidth);
            await foreach (var batch in _search.SearchStreamAsync(query))
            {
                if (gen != _generation) return;
                var fresh = batch.Where(r => _seen.Add(r.Id)).ToList();
                var loads = fresh.Select(r => LoadThumbAsync(r.ThumbUrl)).ToList();     // all start now

                for (int i = 0; i < fresh.Count; i++)
                {
                    var img = await loads[i];                                          // shown in the original order
                    if (gen != _generation) return;
                    if (img == null) continue;                                         // never show a broken card
                    _items.Add(new WallCard(fresh[i], img));
                    if (_items.Count == 1) { Motion.StopPulse(StatusText); StatusText.Text = ""; }
                    CountText.Text = Loc.F("lib.count", _items.Count);
                }
            }
            if (gen != _generation) return;
            _page++;
            LoadMore.Visibility = _items.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
            if (_items.Count == 0) StatusText.Text = Loc.T("lib.none");
        }
        catch { if (_items.Count == 0) StatusText.Text = Loc.T("lib.error"); }
        finally
        {
            Motion.StopPulse(StatusText);
            _loading = false;
        }
    }

    async void OnChip(object s, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _query = (string)((RadioButton)s).Tag;
        SearchBox.Text = "";
        await NewSearchAsync();
    }

    async void OnQuality(object s, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _minWidth = int.Parse((string)((RadioButton)s).Tag);
        await NewSearchAsync();
    }

    void OnSearchChanged(object s, TextChangedEventArgs e) =>
        SearchHint.Visibility = SearchBox.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;

    async void OnSearchKey(object s, KeyEventArgs e)
    {
        if (e.Key != Key.Enter) return;
        _query = SearchBox.Text.Trim();
        foreach (var c in Chips.Children.OfType<RadioButton>()) c.IsChecked = false;
        await NewSearchAsync();
    }

    /// <summary>A new search while one is running replaces it.</summary>
    async Task NewSearchAsync()
    {
        _generation++;                                           // invalidates the running search
        while (_loading) await Task.Delay(40);
        await LoadAsync(true);
    }

    async void OnMore(object s, RoutedEventArgs e) => await LoadAsync(false);

    async void OnApply(object s, RoutedEventArgs e)
    {
        if ((s as FrameworkElement)?.DataContext is not WallCard card) return;
        StatusText.Text = Loc.T("lib.downloading");
        Motion.Pulse(StatusText);
        try
        {
            var path = await WallpaperDownloader.DownloadAsync(card.Item);
            if (LocalWallpaper.Apply(path))
            {
                Motion.StopPulse(StatusText);
                if (SettingsStore.Load().CloseAfterStatic)
                {
                    StatusText.Text = Loc.T("lib.applied");
                    await Task.Delay(700);
                    Application.Current.Shutdown();              // Apply & Exit
                }
                else StatusText.Text = Loc.T("lib.applied2");
            }
            else { Motion.StopPulse(StatusText); StatusText.Text = Loc.T("lib.refused"); }
        }
        catch { Motion.StopPulse(StatusText); StatusText.Text = Loc.T("lib.dlfail"); }
    }

    async void OnDrop(object s, DragEventArgs e)
    {
        if (e.Data.GetData(DataFormats.FileDrop) is not string[] files || files.Length == 0) return;
        if (!LocalWallpaper.IsImage(files[0])) { StatusText.Text = Loc.T("lib.dropbad"); return; }
        if (LocalWallpaper.Apply(files[0]))
        {
            if (SettingsStore.Load().CloseAfterStatic)
            {
                StatusText.Text = Loc.T("lib.applied");
                await Task.Delay(700);
                Application.Current.Shutdown();
            }
            else StatusText.Text = Loc.T("lib.applied2");
        }
    }
}
