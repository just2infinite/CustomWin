using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CustomWin.App.ViewModels;
using CustomWin.Core.Localization;
using CustomWin.Native.Memory;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Tweaks;
namespace CustomWin.App.Views;

public partial class TweaksPage : UserControl
{
    bool _ready;
    readonly DispatcherTimer _ramTimer = new() { Interval = TimeSpan.FromSeconds(2) };

    public TweaksPage()
    {
        InitializeComponent();
        _ready = true;
        _ramTimer.Tick += (_, _) => UpdateRam();
        Unloaded += (_, _) => _ramTimer.Stop();
        Loaded += (_, _) =>
        {
            if (BasicList.ItemsSource != null) return;
            BasicList.ItemsSource = TweakCatalog.Basic.Select(Make).ToList();
            AdvList.ItemsSource = TweakCatalog.Advanced.Select(Make).ToList();
            ToolsList.ItemsSource = TweakCatalog.Tools.Select(Make).ToList();
            CustomList.ItemsSource = TweakCatalog.Customize.Select(Make).ToList();
            SysList.ItemsSource = TweakCatalog.SystemTools.Select(Make).ToList();
        };
    }

    TweakItem Make(Core.Models.TweakDefinition d)
    {
        var item = new TweakItem(d);
        item.Failed += t => StatusText.Text = Loc.F("tw.failed", t.Title);
        return item;
    }

    public void ShowTab(string key) =>
        (key switch { "Advanced" => TabAdv, "Downloads" => TabDl, "Cleaner" => TabClean, "Custom" => TabCustom, "Sys" => TabSys, _ => TabBasic }).IsChecked = true;

    void OnTab(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        var key = (string)((RadioButton)s).Tag;
        bool downloads = key == "Downloads";
        ScrollOther.Visibility = downloads ? Visibility.Collapsed : Visibility.Visible;
        PanelDl.Visibility = downloads ? Visibility.Visible : Visibility.Collapsed;
        PanelBasic.Visibility = key == "Basic" ? Visibility.Visible : Visibility.Collapsed;
        PanelCustom.Visibility = key == "Custom" ? Visibility.Visible : Visibility.Collapsed;
        PanelTools.Visibility = key == "Cleaner" ? Visibility.Visible : Visibility.Collapsed;
        PanelAdv.Visibility = key == "Advanced" ? Visibility.Visible : Visibility.Collapsed;
        PanelSys.Visibility = key == "Sys" ? Visibility.Visible : Visibility.Collapsed;
        ScrollOther.ScrollToTop();
        StatusText.Text = "";

        if (key == "Cleaner") { UpdateRam(); _ramTimer.Start(); }
        else _ramTimer.Stop();
    }

    void UpdateRam()
    {
        var (total, available) = MemoryInfo.Get();
        if (total <= 0) return;
        long used = total - available;
        RamBar.Value = used * 100.0 / total;
        RamText.Text = Loc.F("ram.used", TempCleaner.FormatSize(used), TempCleaner.FormatSize(total));
    }

    async void OnFreeRam(object s, RoutedEventArgs e)
    {
        StatusText.Text = Loc.T("msg.cleaning");
        long freed = await Task.Run(MemoryCleaner.Clean);
        StatusText.Text = freed > 0 ? Loc.F("msg.ram", TempCleaner.FormatSize(freed)) : Loc.T("msg.ram.none");
        UpdateRam();
    }

    async void OnRun(object s, RoutedEventArgs e)
    {
        if ((s as FrameworkElement)?.DataContext is not TweakItem t) return;

        if (t.ConfirmText != null)
        {
            var opts = Loc.IsRtl ? MessageBoxOptions.RtlReading | MessageBoxOptions.RightAlign : MessageBoxOptions.None;
            var answer = MessageBox.Show(t.ConfirmText, "CustomWin", MessageBoxButton.YesNo,
                                         MessageBoxImage.Warning, MessageBoxResult.No, opts);
            if (answer != MessageBoxResult.Yes) return;
        }

        StatusText.Text = Loc.F("tw.running", t.Title);
        string? message = await Task.Run(() => t.Run());
        StatusText.Text = message ?? Loc.F("tw.done", t.Title);
    }
}
