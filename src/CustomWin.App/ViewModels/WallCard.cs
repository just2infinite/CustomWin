using System.Windows.Media;
using CustomWin.Core.Models;
namespace CustomWin.App.ViewModels;

/// <summary>A wallpaper whose thumbnail is already loaded and verified.</summary>
public sealed record WallCard(RemoteWallpaper Item, ImageSource Thumb)
{
    public string Source => Item.Source;
    public string Resolution => Item.Resolution;
}
