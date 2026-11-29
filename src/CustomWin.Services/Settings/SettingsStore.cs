using System.IO;
using System.Text.Json;
namespace CustomWin.Services.Settings;

public sealed class AppSettings
{
    public string Language { get; set; } = "en";
    public bool FirstRunDone { get; set; } = false;         // welcome screen + tour are shown once
    public bool CloseAfterStatic { get; set; } = true;      // frees memory after a photo wallpaper
    public string? HighPerfGuid { get; set; }
    public string? PreviousPowerGuid { get; set; }
}

public static class SettingsStore
{
    static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "CustomWin", "settings.json");

    public static AppSettings Load()
    {
        try { return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new(); }
        catch { return new(); }
    }

    public static void Save(AppSettings s)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(s));
        }
        catch { }
    }
}
