using Microsoft.Win32;
namespace CustomWin.Native.RegistryTools;

/// <summary>HKCU-only helpers: no admin rights needed.</summary>
public static class RegistryHelper
{
    public static int? GetDword(string path, string name)
    {
        using var k = Registry.CurrentUser.OpenSubKey(path);
        return k?.GetValue(name) is int v ? v : null;
    }

    public static string? GetString(string path, string name)
    {
        using var k = Registry.CurrentUser.OpenSubKey(path);
        return k?.GetValue(name) as string;
    }

    public static void SetDword(string path, string name, int value)
    {
        using var k = Registry.CurrentUser.CreateSubKey(path);
        k.SetValue(name, value, RegistryValueKind.DWord);
    }

    public static void SetString(string path, string name, string value)
    {
        using var k = Registry.CurrentUser.CreateSubKey(path);
        k.SetValue(name, value, RegistryValueKind.String);
    }

    public static bool KeyExists(string path)
    {
        using var k = Registry.CurrentUser.OpenSubKey(path);
        return k != null;
    }

    public static void CreateKeyWithEmptyDefault(string path)
    {
        using var k = Registry.CurrentUser.CreateSubKey(path);
        k.SetValue("", "");
    }

    public static void DeleteValue(string path, string name)
    {
        using var k = Registry.CurrentUser.OpenSubKey(path, true);
        k?.DeleteValue(name, false);
    }

    public static void DeleteTree(string path) => Registry.CurrentUser.DeleteSubKeyTree(path, false);
}
