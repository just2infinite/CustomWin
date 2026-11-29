using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using CustomWin.App.ViewModels;
using CustomWin.Core.Localization;
using CustomWin.Services.Diagnostics;
using CustomWin.Services.Settings;
using CustomWin.UI.Animations;
namespace CustomWin.App.Views;

public partial class SettingsPage : UserControl
{
    public event Action<string>? LanguageChanged;
    public event Action? TourRequested;
    bool _ready;
    List<CheckResult>? _lastReport;

    public SettingsPage()
    {
        InitializeComponent();
        (Loc.Language == "ar" ? LangAr : LangEn).IsChecked = true;
        CloseStaticToggle.IsChecked = SettingsStore.Load().CloseAfterStatic;
        _ready = true;
        Loaded += (_, _) => Motion.Stagger(RootPanel.Children.OfType<UIElement>(), 55, 420, 0, 14);
    }

    void OnTour(object s, RoutedEventArgs e) => TourRequested?.Invoke();

    void OnLang(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        var code = (string)((RadioButton)s).Tag;
        if (code != Loc.Language) LanguageChanged?.Invoke(code);
    }

    void OnToggle(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        var cfg = SettingsStore.Load();
        cfg.CloseAfterStatic = ((ToggleButton)s).IsChecked == true;
        SettingsStore.Save(cfg);
    }

    async void OnDiag(object s, RoutedEventArgs e)
    {
        DiagBtn.IsEnabled = false;
        DiagList.ItemsSource = null;
        DiagStatus.Text = Loc.F("diag.running", "...");
        Motion.Pulse(DiagStatus);
        try
        {
            var results = await Task.Run(() => SelfCheck.RunAsync(
                area => Dispatcher.BeginInvoke(() => DiagStatus.Text = Loc.F("diag.running", area))));
            _lastReport = results;
            DiagList.ItemsSource = results.Select(r => new DiagItem($"{r.Area}: {r.Name}", r.Detail, r.Ok)).ToList();
            int ok = results.Count(r => r.Ok);
            DiagStatus.Text = Loc.F("diag.done", ok, results.Count - ok);
        }
        catch (Exception ex) { DiagStatus.Text = ex.Message; }
        finally
        {
            Motion.StopPulse(DiagStatus);
            DiagBtn.IsEnabled = true;
        }
    }

    void OnCopyReport(object s, RoutedEventArgs e)
    {
        if (_lastReport == null) return;
        var sb = new StringBuilder("CustomWin self-check\n");
        foreach (var r in _lastReport)
            sb.AppendLine($"[{(r.Ok ? "OK " : "FAIL")}] {r.Area}: {r.Name} - {r.Detail}");
        try { Clipboard.SetText(sb.ToString()); DiagStatus.Text = Loc.T("diag.copied"); } catch { }
    }
}
