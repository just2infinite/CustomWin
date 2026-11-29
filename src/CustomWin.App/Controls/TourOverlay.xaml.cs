using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using CustomWin.Core.Localization;
using CustomWin.Services.Settings;
using CustomWin.UI.Animations;
namespace CustomWin.App.Controls;

/// <summary>First-run tour: language, two quick settings, and where everything is. Skip is always available.</summary>
public partial class TourOverlay : UserControl
{
    public event Action? Finished;
    public event Action<string>? LanguageChosen;

    int _step;
    bool _ready;

    public TourOverlay()
    {
        InitializeComponent();
        (Loc.Language == "ar" ? LangAr : LangEn).IsChecked = true;
        CloseToggle.IsChecked = SettingsStore.Load().CloseAfterStatic;
        _ready = true;
        GoTo(0);
    }

    public void GoTo(int step)
    {
        _step = Math.Clamp(step, 0, 2);
        Step0.Visibility = _step == 0 ? Visibility.Visible : Visibility.Collapsed;
        Step1.Visibility = _step == 1 ? Visibility.Visible : Visibility.Collapsed;
        Step2.Visibility = _step == 2 ? Visibility.Visible : Visibility.Collapsed;
        BackBtn.Visibility = _step > 0 ? Visibility.Visible : Visibility.Collapsed;
        NextBtn.Content = Loc.T(_step == 2 ? "tour.done" : "tour.next");

        var on = (Brush)FindResource("Green");
        var off = new SolidColorBrush(Color.FromRgb(0xDD, 0xE5, 0xE0));
        Dot0.Fill = _step == 0 ? on : off;
        Dot1.Fill = _step == 1 ? on : off;
        Dot2.Fill = _step == 2 ? on : off;

        UIElement current = _step == 0 ? Step0 : _step == 1 ? Step1 : Step2;
        Motion.FadeIn(current, 320);
        Motion.SlideY(current, 12, 0, 320);
    }

    void OnNext(object s, RoutedEventArgs e)
    {
        if (_step < 2) GoTo(_step + 1);
        else Finished?.Invoke();
    }

    void OnBack(object s, RoutedEventArgs e) => GoTo(_step - 1);
    void OnSkip(object s, RoutedEventArgs e) => Finished?.Invoke();

    void OnLang(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        var code = (string)((RadioButton)s).Tag;
        if (code != Loc.Language) LanguageChosen?.Invoke(code);
    }

    void OnToggle(object s, RoutedEventArgs e)
    {
        if (!_ready) return;
        var cfg = SettingsStore.Load();
        cfg.CloseAfterStatic = CloseToggle.IsChecked == true;
        SettingsStore.Save(cfg);
    }
}
