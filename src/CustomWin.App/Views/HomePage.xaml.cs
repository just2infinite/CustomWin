using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using CustomWin.Core.Localization;
using CustomWin.App.ViewModels;
using CustomWin.Native.Memory;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Smart;
using CustomWin.Services.Tweaks;
using CustomWin.UI.Animations;
namespace CustomWin.App.Views;

public partial class HomePage : UserControl
{
    public event Action<string>? NavigateRequested;

    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    readonly CpuMeter _cpu = new();
    bool _scanned, _scanning;

    public HomePage()
    {
        InitializeComponent();
        _cpu.Read();                                              // baseline for the first percentage
        _timer.Tick += (_, _) => Refresh();
        Unloaded += (_, _) => _timer.Stop();
        Loaded += (_, _) =>
        {
            Motion.Stagger(RootPanel.Children.OfType<UIElement>(), 70, 450, 0, 16);
            Refresh();
            _timer.Start();
            if (!_scanned) { _scanned = true; _ = ScanAsync(); }
        };
    }

    /// <summary>Live CPU / RAM / disk gauges. Runs only while the Home page is on screen.</summary>
    void Refresh()
    {
        double cpu = _cpu.Read();
        CpuBar.Value = cpu;
        CpuText.Text = $"{cpu:0}%";

        var (total, available) = MemoryInfo.Get();
        if (total > 0)
        {
            RamBar.Value = (total - available) * 100.0 / total;
            RamText.Text = $"{TempCleaner.FormatSize(total - available)} / {TempCleaner.FormatSize(total)}";
        }

        try
        {
            var d = new DriveInfo(Path.GetPathRoot(Environment.SystemDirectory)!);
            long used = d.TotalSize - d.AvailableFreeSpace;
            DiskBar.Value = used * 100.0 / d.TotalSize;
            DiskText.Text = $"{TempCleaner.FormatSize(used)} / {TempCleaner.FormatSize(d.TotalSize)}";
        }
        catch { }

        var up = TimeSpan.FromMilliseconds(Environment.TickCount64);
        UptimeText.Text = Loc.F("sys.uptime", $"{(int)up.TotalDays}d {up.Hours}h {up.Minutes}m");
    }


    /// <summary>Smart advisor: analyses this PC locally and lists safe, one-click fixes.</summary>
    async Task ScanAsync()
    {
        if (_scanning) return;
        _scanning = true;
        OptAllBtn.IsEnabled = false;
        SmartStatus.Text = Loc.T("smart.scan");
        Motion.Pulse(SmartStatus);
        try
        {
            var report = await Task.Run(SmartAdvisor.Analyze);
            ScoreText.Text = report.Score.ToString();
            ScoreLabel.Text = Loc.T(report.Score >= 90 ? "smart.l.excellent" : report.Score >= 75 ? "smart.l.good"
                                  : report.Score >= 50 ? "smart.l.fair" : "smart.l.poor");
            SmartList.ItemsSource = report.Items.Select(i => new SmartItem(i)).ToList();
            OptAllBtn.IsEnabled = report.Items.Any(i => i.ActionIds.Length > 0);
            SmartStatus.Text = report.Items.Count == 0 ? Loc.T("smart.good") : "";
        }
        catch { SmartStatus.Text = ""; }
        finally
        {
            Motion.StopPulse(SmartStatus);
            _scanning = false;
        }
    }

    async void OnFix(object s, RoutedEventArgs e)
    {
        if ((s as FrameworkElement)?.DataContext is not SmartItem item) return;
        SmartStatus.Text = Loc.T("smart.done");
        await Task.Run(() => SmartAdvisor.Apply(item.S));
        await ScanAsync();
    }

    async void OnOptimizeAll(object s, RoutedEventArgs e)
    {
        if (SmartList.ItemsSource is not IEnumerable<SmartItem> items) return;
        OptAllBtn.IsEnabled = false;
        SmartStatus.Text = Loc.T("smart.done");
        var todo = items.Where(i => i.HasAction).Select(i => i.S).ToList();
        await Task.Run(() => { foreach (var sug in todo) SmartAdvisor.Apply(sug); });
        await ScanAsync();
    }

    void OnBrowse(object s, RoutedEventArgs e) => NavigateRequested?.Invoke("Library");
    void OnTweaks(object s, RoutedEventArgs e) => NavigateRequested?.Invoke("Tweaks");
    void OnAdvanced(object s, RoutedEventArgs e) => NavigateRequested?.Invoke("Advanced");
    void OnDownloads(object s, RoutedEventArgs e) => NavigateRequested?.Invoke("Downloads");

    async void OnRam(object s, RoutedEventArgs e)
    {
        StatusText.Text = Loc.T("msg.cleaning");
        try
        {
            long freed = await Task.Run(MemoryCleaner.Clean);
            StatusText.Text = freed > 0 ? Loc.F("msg.ram", TempCleaner.FormatSize(freed)) : Loc.T("msg.ram.none");
            Refresh();
        }
        catch { StatusText.Text = Loc.T("msg.partial"); }
    }

    async void OnClean(object s, RoutedEventArgs e)
    {
        StatusText.Text = Loc.T("msg.cleaning");
        try
        {
            long freed = await Task.Run(TempCleaner.Clean);
            StatusText.Text = Loc.F("msg.cleaned", TempCleaner.FormatSize(freed));
        }
        catch { StatusText.Text = Loc.T("msg.partial"); }
    }

    async void OnUltra(object s, RoutedEventArgs e)
    {
        StatusText.Text = Loc.T("msg.ultra.run");
        try
        {
            long freed = await Task.Run(TweakCatalog.ApplyUltraPerformance);
            StatusText.Text = Loc.F("msg.ultra.done", TempCleaner.FormatSize(freed));
        }
        catch { StatusText.Text = Loc.T("msg.ultra.fail"); }
    }
}
