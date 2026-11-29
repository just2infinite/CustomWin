using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using CustomWin.Core.Localization;
using CustomWin.Core.Models;
using CustomWin.Native.Desktop;
using CustomWin.Native.RegistryTools;
using CustomWin.Services.Cleanup;
using CustomWin.Services.Settings;
namespace CustomWin.Services.Tweaks;

public static class TweakCatalog
{
    const string Adv = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";
    const string Pers = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
    const string Desk = @"Control Panel\Desktop";
    const string Metrics = @"Control Panel\Desktop\WindowMetrics";
    const string Cdm = @"Software\Microsoft\Windows\CurrentVersion\ContentDeliveryManager";
    const string ClassicMenu = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
    const string HighPerf = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
    const string Balanced = "381b4222-f694-41f0-9685-ff5bb260df2e";
    const string GuidPattern = @"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}";

    // Titles/descriptions here are English fallbacks; the UI translates by id ("tw.<id>.t/.d/.c").
    // Icons: Segoe MDL2 Assets glyphs (Windows' built-in icon font).
    public static readonly IReadOnlyList<TweakDefinition> Basic = BuildBasic();
    public static readonly IReadOnlyList<TweakDefinition> Advanced = BuildAdvanced();
    public static readonly IReadOnlyList<TweakDefinition> Tools = BuildTools();
    public static readonly IReadOnlyList<TweakDefinition> Customize = BuildCustomize();
    public static readonly IReadOnlyList<TweakDefinition> SystemTools = BuildSystemTools();
    public static readonly IReadOnlyList<TweakDefinition> All = Basic.Concat(Advanced).Concat(Tools).Concat(Customize).Concat(SystemTools).ToList();

    static List<TweakDefinition> BuildBasic() => new()
    {
        new("power-high", "High performance power plan", "Keeps the CPU responsive.", "\uEC4A", false,
            IsHighPerf, SetHighPerf),

        Dw("transparency", "Disable transparency effects", "Reduces GPU work.", "\uE706", Pers, "EnableTransparency", 0, 1),

        new("window-anim", "Disable window animations", "Instant minimize/maximize.", "\uE921", false,
            () => RegistryHelper.GetString(Metrics, "MinAnimate") == "0",
            on => { RegistryHelper.SetString(Metrics, "MinAnimate", on ? "0" : "1");
                    SystemSettings.SetWindowAnimation(!on); }),

        new("menu-delay", "Faster menus", "No delay before menus open.", "\uE916", false,
            () => RegistryHelper.GetString(Desk, "MenuShowDelay") == "0",
            on => { RegistryHelper.SetString(Desk, "MenuShowDelay", on ? "0" : "400");
                    SystemSettings.SetMenuShowDelay(on ? 0 : 400); }),

        Dw("file-ext", "Show file extensions", "Display .jpg, .exe...", "\uE7C3", Adv, "HideFileExt", 0, 1, SystemSettings.NotifyShellChanged),
        Dw("hidden", "Show hidden files", "Reveal hidden files.", "\uE890", Adv, "Hidden", 1, 2, SystemSettings.NotifyShellChanged),

        new("classic-menu", "Classic context menu (Windows 11)", "Full right-click menu.", "\uE712", false,
            () => RegistryHelper.KeyExists(ClassicMenu + @"\InprocServer32"),
            on => { if (on) RegistryHelper.CreateKeyWithEmptyDefault(ClassicMenu + @"\InprocServer32");
                    else RegistryHelper.DeleteTree(ClassicMenu); }),

        new("no-suggestions", "Disable suggestions and tips", "No promoted apps.", "\uE946", false,
            () => RegistryHelper.GetDword(Cdm, "SystemPaneSuggestionsEnabled") == 0,
            on => { int v = on ? 0 : 1;
                    RegistryHelper.SetDword(Cdm, "SystemPaneSuggestionsEnabled", v);
                    RegistryHelper.SetDword(Cdm, "SubscribedContent-338388Enabled", v);
                    RegistryHelper.SetDword(Cdm, "SubscribedContent-338389Enabled", v); }),

        new("clean-temp", "Clean temporary files", "Free disk space.", "\uE74D", true,
            () => false, on => { if (on) TempCleaner.Clean(); }),

        new("restart-explorer", "Restart Explorer", "Apply taskbar changes now.", "\uE72C", true,
            () => false, on => { if (on) RestartExplorer(); }),
    };

    static List<TweakDefinition> BuildAdvanced() => new()
    {
        new("onedrive", "Remove OneDrive", "Uninstalls OneDrive.", "\uE753", true,
            () => false, on => { if (on) RemoveOneDrive(); }, ConfirmText: "confirm"),

        new("bloat", "Remove preinstalled apps", "Removes bloatware.", "\uE71D", true,
            () => false, on => { if (on) RemoveBloat(); }, ConfirmText: "confirm"),

        Dw("adid", "Disable advertising ID", "No ad tracking.", "\uE72E",
            @"Software\Microsoft\Windows\CurrentVersion\AdvertisingInfo", "Enabled", 0, 1),

        Dw("bing-search", "Disable web results in Start search", "PC results only.", "\uE721",
            @"Software\Policies\Microsoft\Windows\Explorer", "DisableSearchBoxSuggestions", 1, 0),

        new("taskbar-buttons", "Hide Task View and Copilot buttons", "Cleaner taskbar.", "\uE7C4", false,
            () => RegistryHelper.GetDword(Adv, "ShowTaskViewButton") == 0,
            on => { int v = on ? 0 : 1;
                    RegistryHelper.SetDword(Adv, "ShowTaskViewButton", v);
                    RegistryHelper.SetDword(Adv, "ShowCopilotButton", v); }),

        new("gamebar", "Disable Game Bar capture", "No background recording.", "\uE7FC", false,
            () => RegistryHelper.GetDword(@"System\GameConfigStore", "GameDVR_Enabled") == 0,
            on => { int v = on ? 0 : 1;
                    RegistryHelper.SetDword(@"System\GameConfigStore", "GameDVR_Enabled", v);
                    RegistryHelper.SetDword(@"Software\Microsoft\Windows\CurrentVersion\GameDVR", "AppCaptureEnabled", v); }),

        Dw("bg-apps", "Disable background apps", "No background activity.", "\uE769",
            @"Software\Microsoft\Windows\CurrentVersion\BackgroundAccessApplications", "GlobalUserDisabled", 1, 0),

        Dw("tailored", "Disable tailored experiences", "No personalized tips from diagnostic data.", "\uE72E",
            @"Software\Microsoft\Windows\CurrentVersion\Privacy", "TailoredExperiencesWithDiagnosticDataEnabled", 0, 1),

        Dw("lang-optout", "Hide language list from websites", "Websites can't read your languages.", "\uE774",
            @"Control Panel\International\User Profile", "HttpAcceptLanguageOptOut", 1, 0),

        Dw("clipboard-history", "Disable clipboard history", "Stops keeping copied items.", "\uE77F",
            @"Software\Microsoft\Clipboard", "EnableClipboardHistory", 0, 1),

        new("startup-delay", "Remove startup delay", "Startup apps launch at once.", "\uE7E8", false,
            () => RegistryHelper.GetDword(@"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize", "StartupDelayInMSec") == 0,
            on => { const string k = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Serialize";
                    if (on) RegistryHelper.SetDword(k, "StartupDelayInMSec", 0);
                    else RegistryHelper.DeleteValue(k, "StartupDelayInMSec"); }),
    };

    static List<TweakDefinition> BuildTools() => new()
    {
        Act("empty-bin", "Empty Recycle Bin", "Deletes the Recycle Bin contents.", "\uE107",
            () => { SystemSettings.EmptyRecycleBin(); return Loc.T("msg.bin"); }, confirm: true),

        Act("browser-cache", "Clear browser cache", "Chrome, Edge, Brave, Opera, Firefox.", "\uE774",
            () => Loc.F("msg.cleaned", TempCleaner.FormatSize(BrowserCache.Clear()))),

        Act("recent-files", "Clear recent files", "Clears recently opened files.", "\uE81C",
            () => { TempCleaner.DeleteFilesIn(Environment.GetFolderPath(Environment.SpecialFolder.Recent), false);
                    return Loc.T("msg.recent"); }),

        Act("flush-dns", "Flush DNS cache", "Fixes sites that do not load.", "\uE701",
            () => { SystemSettings.FlushDns(); Run("ipconfig", "/flushdns", 15); return Loc.T("msg.dns"); }),

        Act("startup-apps", "Manage startup apps", "Opens Windows startup apps.", "\uE7E8",
            () => { OpenUri("ms-settings:startupapps"); return Loc.T("msg.opened"); }),

        Act("storage-sense", "Storage Sense", "Opens Windows storage cleanup.", "\uEDA2",
            () => { OpenUri("ms-settings:storagesense"); return Loc.T("msg.opened"); }),

        Act("disk-cleanup", "Disk Cleanup", "Opens classic Disk Cleanup.", "\uE74D",
            () => { OpenUri("cleanmgr.exe"); return Loc.T("msg.opened"); }),
    };

    const string HideIcons = @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel";

    static List<TweakDefinition> BuildCustomize() => new()
    {
        new("dark-mode", "Dark mode", "Dark theme for Windows and apps.", "\uE706", false,
            () => RegistryHelper.GetDword(Pers, "AppsUseLightTheme") == 0,
            on => { int v = on ? 0 : 1;
                    RegistryHelper.SetDword(Pers, "AppsUseLightTheme", v);
                    RegistryHelper.SetDword(Pers, "SystemUsesLightTheme", v);
                    SystemSettings.NotifyTheme(); }),

        Dw("taskbar-left", "Taskbar icons on the left", "Windows 11 only.", "\uE700", Adv, "TaskbarAl", 0, 1),
        Dw("clock-seconds", "Seconds in the taskbar clock", "Shows seconds.", "\uE916", Adv, "ShowSecondsInSystemClock", 1, 0),
        Dw("compact-explorer", "Compact Explorer view", "Smaller spacing.", "\uE8FD", Adv, "UseCompactMode", 1, 0, SystemSettings.NotifyShellChanged),
        Dw("open-this-pc", "Open Explorer to This PC", "Skip Home.", "\uE838", Adv, "LaunchTo", 1, 2),
        Dw("full-path", "Show full path in title bar", "See the exact folder.", "\uE838",
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\CabinetState", "FullPath", 1, 0),
        Dw("desktop-thispc", "This PC icon on desktop", "Classic icon.", "\uE7F4", HideIcons,
            "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", 0, 1, SystemSettings.NotifyShellChanged),
        Dw("desktop-user", "User folder on desktop", "Personal folder icon.", "\uE7F4", HideIcons,
            "{59031a47-3f72-44a7-89c5-5595fe6b30ee}", 0, 1, SystemSettings.NotifyShellChanged),

        new("sticky-keys", "Stop Sticky Keys popups", "No popup after pressing Shift five times.", "\uE765", false,
            () => RegistryHelper.GetString(@"Control Panel\Accessibility\StickyKeys", "Flags") == "506",
            on => { RegistryHelper.SetString(@"Control Panel\Accessibility\StickyKeys", "Flags", on ? "506" : "510");
                    RegistryHelper.SetString(@"Control Panel\Accessibility\Keyboard Response", "Flags", on ? "122" : "126");
                    RegistryHelper.SetString(@"Control Panel\Accessibility\ToggleKeys", "Flags", on ? "58" : "62"); }),

        Dw("snap-suggestions", "Hide Snap Assist suggestions", "No suggestions after snapping.", "\uE7C4", Adv, "SnapAssist", 0, 1),
        Dw("no-shake", "Disable shake to minimize", "Shaking a window keeps the others.", "\uE8A7", Adv, "DisallowShaking", 1, 0),
    };

    static List<TweakDefinition> BuildSystemTools() => new()
    {
        Launch("task-manager", "Task Manager", "End running programs.", "\uE9D9", "taskmgr.exe"),
        Launch("device-manager", "Device Manager", "Drivers and hardware.", "\uE772", "devmgmt.msc"),
        Launch("disk-mgmt", "Disk Management", "Partitions and drives.", "\uEDA2", "diskmgmt.msc"),
        Launch("services", "Services", "Windows services.", "\uE713", "services.msc"),
        Launch("event-viewer", "Event Viewer", "Find the cause of errors.", "\uE7BA", "eventvwr.msc"),
        Launch("resmon", "Resource Monitor", "Usage per app.", "\uE9D9", "resmon.exe"),
        Launch("sysinfo", "System Information", "Full PC details.", "\uE946", "msinfo32.exe"),
        Launch("control-panel", "Control Panel", "Classic settings.", "\uE713", "control.exe"),
        Launch("network-conn", "Network Connections", "Adapters.", "\uE774", "ncpa.cpl"),
        Launch("power-options", "Power Options", "Power plans.", "\uE7E8", "powercfg.cpl"),
        Launch("env-vars", "Environment Variables", "Edit PATH.", "\uE943", "rundll32.exe", "sysdm.cpl,EditEnvironmentVariables"),
        Launch("defender", "Windows Security", "Antivirus and firewall.", "\uE72E", "windowsdefender:"),
        Launch("win-update", "Windows Update", "Check for updates.", "\uE895", "ms-settings:windowsupdate"),
        Launch("apps-features", "Installed apps", "Uninstall programs.", "\uE71D", "ms-settings:appsfeatures"),
        Launch("regedit", "Registry Editor", "Advanced users.", "\uE943", "regedit.exe"),
        Launch("speed-test", "Internet speed test", "Opens fast.com.", "\uEC4A", "https://fast.com"),

        Elevated("sfc", "Scan system files (SFC)", "Repairs corrupted files.", "\uE895", "/k sfc /scannow"),
        Elevated("dism", "Repair Windows image (DISM)", "Deeper repair.", "\uE895", "/k DISM /Online /Cleanup-Image /RestoreHealth"),
        Elevated("chkdsk", "Check disk for errors", "Read-only scan of C:.", "\uE7BA", "/k chkdsk C: /scan"),
        Elevated("net-reset", "Reset network", "Resets Winsock and TCP/IP.", "\uE774",
                 "/k netsh winsock reset & netsh int ip reset & ipconfig /flushdns", confirm: true),
    };

    static TweakDefinition Launch(string id, string title, string desc, string icon, string file, string args = "") =>
        Act(id, title, desc, icon, () =>
        {
            try { Process.Start(new ProcessStartInfo(file, args) { UseShellExecute = true }); }
            catch { return Loc.T("msg.cancelled"); }
            return Loc.T("msg.opened");
        });

    /// <summary>Opens an administrator console (Windows shows the UAC prompt) running a repair command.</summary>
    static TweakDefinition Elevated(string id, string title, string desc, string icon, string cmdArgs, bool confirm = false) =>
        Act(id, title, desc, icon, () =>
        {
            try { Process.Start(new ProcessStartInfo("cmd.exe", cmdArgs) { UseShellExecute = true, Verb = "runas" }); }
            catch { return Loc.T("msg.cancelled"); }
            return Loc.T("msg.opened");
        }, confirm);

    static TweakDefinition Act(string id, string title, string desc, string icon, Func<string?> run, bool confirm = false) =>
        new(id, title, desc, icon, true, () => false, on => { if (on) run(); }, confirm ? "confirm" : null, run);

    static void OpenUri(string uri)
    {
        try { Process.Start(new ProcessStartInfo(uri) { UseShellExecute = true }); } catch { }
    }

    static TweakDefinition Dw(string id, string title, string desc, string icon, string path, string name,
                              int on, int off, Action? after = null) =>
        new(id, title, desc, icon, false,
            () => RegistryHelper.GetDword(path, name) == on,
            v => { RegistryHelper.SetDword(path, name, v ? on : off); after?.Invoke(); });

    // ---------- helpers ----------
    static string Run(string file, string args, int timeoutSec = 60)
    {
        try
        {
            var psi = new ProcessStartInfo(file, args)
            { CreateNoWindow = true, UseShellExecute = false, RedirectStandardOutput = true };
            using var p = Process.Start(psi);
            if (p == null) return "";
            var o = p.StandardOutput.ReadToEnd();
            p.WaitForExit(timeoutSec * 1000);
            return o;
        }
        catch { return ""; }
    }

    static string PowerCfg(string args) => Run("powercfg", args);

    static string ActiveGuid()
    {
        var m = Regex.Match(PowerCfg("/getactivescheme"), GuidPattern);
        return m.Success ? m.Value.ToLowerInvariant() : "";
    }

    static bool IsHighPerf()
    {
        var g = ActiveGuid();
        var saved = SettingsStore.Load().HighPerfGuid;
        return g == HighPerf || (!string.IsNullOrEmpty(saved) && g == saved.ToLowerInvariant());
    }

    /// <summary>Some laptops hide the High performance plan: if so we create it from the template.</summary>
    static void SetHighPerf(bool on)
    {
        var s = SettingsStore.Load();
        if (on)
        {
            var cur = ActiveGuid();
            var savedDup = (s.HighPerfGuid ?? "").ToLowerInvariant();
            if (cur != HighPerf && cur != savedDup && cur != "")
            {
                s.PreviousPowerGuid = cur;
                SettingsStore.Save(s);
            }

            PowerCfg("/setactive " + HighPerf);
            if (ActiveGuid() == HighPerf) return;

            if (savedDup != "")
            {
                PowerCfg("/setactive " + savedDup);
                if (ActiveGuid() == savedDup) return;
            }

            var dup = Regex.Match(PowerCfg("/duplicatescheme " + HighPerf), GuidPattern);
            if (dup.Success)
            {
                s = SettingsStore.Load();
                s.HighPerfGuid = dup.Value.ToLowerInvariant();
                SettingsStore.Save(s);
                PowerCfg("/setactive " + dup.Value);
            }
        }
        else
        {
            var back = string.IsNullOrEmpty(s.PreviousPowerGuid) ? Balanced : s.PreviousPowerGuid;
            PowerCfg("/setactive " + back);
        }
    }

    static void RestartExplorer()
    {
        Run("taskkill", "/f /im explorer.exe", 10);
        Thread.Sleep(1800);
        if (Process.GetProcessesByName("explorer").Length == 0)
        {
            try { Process.Start("explorer.exe"); } catch { }
        }
    }

    static void RemoveOneDrive()
    {
        Run("taskkill", "/f /im OneDrive.exe", 15);
        var win = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
        var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var candidates = new List<string>
        {
            Path.Combine(win, "SysWOW64", "OneDriveSetup.exe"),
            Path.Combine(win, "System32", "OneDriveSetup.exe")
        };
        try
        {
            var perUser = Path.Combine(local, "Microsoft", "OneDrive");
            if (Directory.Exists(perUser))
                candidates.AddRange(Directory.EnumerateFiles(perUser, "OneDriveSetup.exe", SearchOption.AllDirectories));
        }
        catch { }
        var exe = candidates.FirstOrDefault(File.Exists);
        if (exe != null) Run(exe, "/uninstall", 180);
    }

    static void RemoveBloat()
    {
        string[] names =
        {
            "Microsoft.BingNews", "Microsoft.BingWeather", "Microsoft.GetHelp", "Microsoft.Getstarted",
            "Microsoft.MicrosoftSolitaireCollection", "Microsoft.WindowsFeedbackHub", "Microsoft.YourPhone",
            "Microsoft.People", "Microsoft.MixedReality.Portal", "Clipchamp.Clipchamp",
            "Microsoft.549981C3F5F10", "Microsoft.MicrosoftOfficeHub", "Microsoft.SkypeApp"
        };
        var cmd = string.Join("; ", names.Select(n =>
            $"Get-AppxPackage -Name '{n}' | Remove-AppxPackage -ErrorAction SilentlyContinue"));
        Run("powershell.exe", $"-NoProfile -Command \"{cmd}\"", 300);
    }

    /// <summary>One-click profile. Returns bytes freed from the temp folder.</summary>
    public static long ApplyUltraPerformance()
    {
        foreach (var id in new[] { "power-high", "transparency", "window-anim", "menu-delay" })
        {
            try { All.First(t => t.Id == id).SetState(true); } catch { }
        }
        return TempCleaner.Clean();
    }
}
