namespace CustomWin.Core.Models;

public enum WallSort { Relevance, Newest, Popular }

/// <param name="MinWidth">minimum width in pixels (1920 = HD, 2560 = 2K, 3840 = 4K)</param>
public sealed record WallpaperQuery(string Text, int Page, WallSort Sort, int MinWidth);

public sealed record RemoteWallpaper(string Id, string ThumbUrl, string FullUrl, string Resolution, string Source);

/// <summary>A tweak: a toggle (GetState/SetState) or a one-shot action (IsAction, SetState(true) runs it).</summary>
public sealed record TweakDefinition(string Id, string Title, string Description, string Icon,
    bool IsAction, Func<bool> GetState, Action<bool> SetState, string? ConfirmText = null,
    Func<string?>? Execute = null);

/// <summary>
/// A downloadable app. Direct = official direct links (tried in order).
/// ResolveFrom/ResolvePattern find the *latest* link at download time from the vendor's own release feed:
/// "github:owner/repo" (release asset name regex) or an official HTML page (regex with 1 capture group).
/// </summary>
public sealed record AppEntry(string Id, string Name, string Category, string DescEn, string DescAr,
    string Page, string FileName, string[] Direct,
    string? ResolveFrom = null, string? ResolvePattern = null, string? ResolveBase = null,
    string? WingetId = null);
