using System.Windows.Markup;
using CustomWin.Core.Localization;
namespace CustomWin.App.Markup;

/// <summary>XAML usage: Text="{l:Loc nav.home}"</summary>
[MarkupExtensionReturnType(typeof(string))]
public sealed class LocExtension : MarkupExtension
{
    public LocExtension(string key) => Key = key;
    public string Key { get; set; }
    public override object ProvideValue(IServiceProvider serviceProvider) => Loc.T(Key);
}
