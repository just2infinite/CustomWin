using System.Windows;
using System.Windows.Input;
namespace CustomWin.UI.Animations;

/// <summary>Attached behavior: anim:Hover.Lift="True" lifts an element slightly on mouse over.</summary>
public static class Hover
{
    public static readonly DependencyProperty LiftProperty =
        DependencyProperty.RegisterAttached("Lift", typeof(bool), typeof(Hover), new PropertyMetadata(false, OnLiftChanged));

    public static bool GetLift(DependencyObject d) => (bool)d.GetValue(LiftProperty);
    public static void SetLift(DependencyObject d, bool value) => d.SetValue(LiftProperty, value);

    static void OnLiftChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        if (d is not UIElement el) return;
        el.MouseEnter -= Enter;
        el.MouseLeave -= Leave;
        if ((bool)e.NewValue)
        {
            el.MouseEnter += Enter;
            el.MouseLeave += Leave;
        }
    }

    static void Enter(object sender, MouseEventArgs e) => Motion.SlideY((UIElement)sender, null, -4, 170);
    static void Leave(object sender, MouseEventArgs e) => Motion.SlideY((UIElement)sender, null, 0, 220);
}
