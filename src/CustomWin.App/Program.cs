using System.IO;
using CustomWin.App.Views;
using CustomWin.Core.Localization;
using CustomWin.Native.RegistryTools;
using CustomWin.Services.Settings;
namespace CustomWin.App;

public static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        CleanUpRemovedFeature();

        // An old autostart entry from an earlier build may still pass "--live": just exit quietly.
        if (args.Contains("--live")) return 0;

        Loc.Set(SettingsStore.Load().Language);
        var app = new App();
        app.InitializeComponent();
        return app.Run(new MainWindow());
    }

    /// <summary>The live wallpaper feature was removed: stop old players and remove their leftovers.</summary>
    static void CleanUpRemovedFeature()
    {
        try
        {
            using var ev = new EventWaitHandle(false, EventResetMode.ManualReset, "Local\\CustomWin.LivePlayer.Exit");
            ev.Set();
        }
        catch { }
        try { RegistryHelper.DeleteValue(@"Software\Microsoft\Windows\CurrentVersion\Run", "CustomWinLive"); } catch { }
        try
        {
            File.Delete(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CustomWin", "live.log"));
        }
        catch { }
    }
}
