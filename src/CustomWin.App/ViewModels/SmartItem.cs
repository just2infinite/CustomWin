using CustomWin.Services.Smart;
namespace CustomWin.App.ViewModels;

public sealed record SmartItem(Suggestion S)
{
    public string Text => S.Text;
    public string Icon => S.Icon;
    public bool HasAction => S.ActionIds.Length > 0;
    public string Level => S.Level.ToString();
}
