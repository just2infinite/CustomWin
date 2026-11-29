using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using CustomWin.Core.Localization;
using CustomWin.Services.Settings;
using CustomWin.UI.Animations;
namespace CustomWin.App.Views;

public partial class MainWindow : Window
{
    readonly Dictionary<string, UserControl> _pages = new();
    bool _ready;

    public MainWindow() : this(false, "Home") { }

    /// <param name="skipIntro">true when the window is rebuilt (e.g. after a language change)</param>
    /// <param name="tourStep">0..2 opens the welcome tour on that step; -1 = no tour</param>
    public MainWindow(bool skipIntro, string page, int tourStep = -1)
    {
        InitializeComponent();
        _ready = true;
        FlowDirection = Loc.IsRtl ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
        StateChanged += (_, _) => MaxIcon.Text = WindowState == WindowState.Maximized ? "\uE923" : "\uE922";

        Tour.Finished += CloseTour;
        Tour.LanguageChosen += code => SwitchLanguage(code, "Home", 0);

        // The welcome screen is shown only the first time CustomWin runs.
        bool firstRun = !SettingsStore.Load().FirstRunDone;
        if (skipIntro || !firstRun)
        {
            Bubbles.Count = 0;
            StartLayer.Visibility = Visibility.Collapsed;
            AppLayer.Visibility = Visibility.Visible;
            var nav = page switch { "Settings" => NavSettings, "Tweaks" => NavTweaks, "Library" => NavLibrary, _ => NavHome };
            if (nav.IsChecked == true) Navigate(page); else nav.IsChecked = true;
            Loaded += (_, _) =>
            {
                Motion.FadeIn(Sidebar, 300);
                if (tourStep >= 0) OpenTour(tourStep);
            };
        }
        else Loaded += (_, _) => PlayIntro();
    }

    void PlayIntro()
    {
        // Staged entrance: logo pops, title rises, tagline and Start follow; then everything breathes.
        Motion.FadeIn(Logo, 700);
        Motion.Scale(Logo, 0.6, 1, 800, 0, pop: true);
        Motion.FadeIn(WelcomeText, 1200, 150);
        Motion.FadeIn(TitleText, 900, 350);
        Motion.SlideY(TitleText, 40, 0, 900, 350);
        Motion.FadeIn(TaglineText, 800, 850);
        Motion.SlideY(TaglineText, 14, 0, 800, 850);
        Motion.FadeIn(StartBtn, 800, 1400);
        Motion.SlideY(StartBtn, 18, 0, 800, 1400);
        Motion.Float(Logo, 5, 3.4, 1500);
        Motion.Pulse(StartContent, 0.6, 1400, 2400);
    }

    void OnStart(object sender, RoutedEventArgs e)
    {
        StartBtn.IsHitTestVisible = false;
        Motion.StopPulse(StartContent);
        Motion.SlideY(TitleStack, null, -60, 700);
        Motion.Scale(TitleStack, 1, 1.12, 700);

        AppLayer.Visibility = Visibility.Visible;
        Motion.SlideX(Sidebar, -256, 0, 800);
        Motion.Stagger(NavPanel.Children.OfType<UIElement>(), 60, 420, 300, 12);
        Navigate("Home");

        Motion.FadeOut(StartLayer, 650, () =>
        {
            StartLayer.Visibility = Visibility.Collapsed;
            Bubbles.Stop();                                  // no animation running = no CPU
            OpenTour(0);                                     // first run: quick settings + where everything is
        });
    }

    // ---------- welcome tour ----------
    void OpenTour(int step)
    {
        Tour.Visibility = Visibility.Visible;
        Tour.GoTo(step);
        Motion.FadeIn(Tour, 350);
    }

    void CloseTour()
    {
        var s = SettingsStore.Load();
        s.FirstRunDone = true;                               // Skip and Finish both end the first-run experience
        SettingsStore.Save(s);
        Motion.FadeOut(Tour, 250, () => Tour.Visibility = Visibility.Collapsed);
    }

    // ---------- navigation ----------
    void OnNav(object sender, RoutedEventArgs e)
    {
        if (!_ready) return;
        Navigate((string)((RadioButton)sender).Tag);
    }

    void Navigate(string key)
    {
        if (!_pages.TryGetValue(key, out var page))
        {
            page = key switch
            {
                "Library" => new LibraryPage(),
                "Tweaks" => new TweaksPage(),
                "Settings" => CreateSettings(),
                _ => CreateHome()
            };
            _pages[key] = page;
        }
        PageHost.Content = page;
        Motion.FadeIn(PageHost, 260, key == "Home" ? 300 : 0);
    }

    HomePage CreateHome()
    {
        var home = new HomePage();
        home.NavigateRequested += key =>
        {
            switch (key)
            {
                case "Library": NavLibrary.IsChecked = true; break;
                case "Downloads":
                    NavTweaks.IsChecked = true;
                    (_pages["Tweaks"] as TweaksPage)?.ShowTab("Downloads");
                    break;
                case "Advanced":
                    NavTweaks.IsChecked = true;
                    (_pages["Tweaks"] as TweaksPage)?.ShowTab("Advanced");
                    break;
                default:
                    NavTweaks.IsChecked = true;
                    (_pages["Tweaks"] as TweaksPage)?.ShowTab("Basic");
                    break;
            }
        };
        return home;
    }

    SettingsPage CreateSettings()
    {
        var settings = new SettingsPage();
        settings.LanguageChanged += code => SwitchLanguage(code, "Settings", -1);
        settings.TourRequested += () => OpenTour(0);
        return settings;
    }

    /// <summary>Rebuilds the whole UI in the new language (and direction).</summary>
    void SwitchLanguage(string code, string page, int tourStep)
    {
        Loc.Set(code);
        var s = SettingsStore.Load();
        s.Language = code;
        SettingsStore.Save(s);

        var w = new MainWindow(true, page, tourStep)
        {
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = Left, Top = Top, Width = Width, Height = Height, WindowState = WindowState
        };
        Application.Current.MainWindow = w;
        w.Show();
        Close();
    }

    void OnDrag(object sender, MouseButtonEventArgs e)
    {
        if (e.ButtonState != MouseButtonState.Pressed) return;
        if (e.ClickCount == 2) { OnMax(sender, e); return; }
        try { DragMove(); } catch { }
    }

    void OnMin(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    void OnMax(object sender, RoutedEventArgs e) =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
    void OnClose(object sender, RoutedEventArgs e) => Close();
}
