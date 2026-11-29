using System.ComponentModel;
using CustomWin.Core.Localization;
using CustomWin.Core.Models;
namespace CustomWin.App.ViewModels;

public sealed class TweakItem : INotifyPropertyChanged
{
    readonly TweakDefinition _d;
    bool _on;
    public event PropertyChangedEventHandler? PropertyChanged;
    /// <summary>Raised when the system did not accept the change (the switch snaps back).</summary>
    public event Action<TweakItem>? Failed;

    public TweakItem(TweakDefinition d) { _d = d; _on = Read(); }

    public string Title => Loc.T($"tw.{_d.Id}.t");
    public string Description => Loc.T($"tw.{_d.Id}.d");
    public string? ConfirmText => _d.ConfirmText == null ? null : Loc.T($"tw.{_d.Id}.c");
    public string Icon => _d.Icon;
    public bool IsAction => _d.IsAction;

    public bool IsOn
    {
        get => _on;
        set
        {
            try { _d.SetState(value); } catch { }
            _on = Read();                                   // always show the real system state
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(IsOn)));
            if (_on != value) Failed?.Invoke(this);
        }
    }

    /// <summary>Runs an action tweak. Returns a result message when the action provides one.</summary>
    public string? Run()
    {
        try
        {
            if (_d.Execute != null) return _d.Execute();
            _d.SetState(true);
        }
        catch { }
        return null;
    }

    bool Read()
    {
        if (_d.IsAction) return false;
        try { return _d.GetState(); } catch { return false; }
    }
}
