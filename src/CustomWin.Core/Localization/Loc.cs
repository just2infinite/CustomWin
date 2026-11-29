namespace CustomWin.Core.Localization;

/// <summary>Tiny built-in localization (en / ar). The UI is rebuilt after a language change.</summary>
public static class Loc
{
    public static string Language { get; private set; } = "en";
    public static bool IsRtl => Language == "ar";

    public static void Set(string lang) => Language = lang == "ar" ? "ar" : "en";

    public static string T(string key) =>
        Strings.Map.TryGetValue(key, out var v) ? (IsRtl ? v.Ar : v.En) : key;

    public static string F(string key, params object[] args) => string.Format(T(key), args);
}
