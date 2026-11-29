using CustomWin.Core.Models;
namespace CustomWin.Core.Abstractions;

public interface IWallpaperSource
{
    string Name { get; }
    Task<List<RemoteWallpaper>> SearchAsync(WallpaperQuery query, CancellationToken ct);
}
