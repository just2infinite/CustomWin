using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;
namespace CustomWin.UI.Animations;

/// <summary>Reusable motion primitives. Visual only, no business logic.</summary>
public static class Motion
{
    static readonly IEasingFunction Out = new CubicEase { EasingMode = EasingMode.EaseOut };
    static readonly IEasingFunction Soft = new SineEase { EasingMode = EasingMode.EaseInOut };
    static readonly IEasingFunction Pop = new BackEase { EasingMode = EasingMode.EaseOut, Amplitude = 0.35 };
    static TimeSpan T(int ms) => TimeSpan.FromMilliseconds(ms);

    /// <summary>Every animated element gets one [Scale, Translate] group so effects can be combined.</summary>
    static (ScaleTransform Scale, TranslateTransform Move) Parts(UIElement e)
    {
        if (e.RenderTransform is TransformGroup g && !g.IsFrozen && g.Children.Count == 2
            && g.Children[0] is ScaleTransform s && g.Children[1] is TranslateTransform t)
            return (s, t);

        var ns = new ScaleTransform(1, 1);
        var nt = new TranslateTransform();
        var group = new TransformGroup();
        group.Children.Add(ns);
        group.Children.Add(nt);
        e.RenderTransform = group;
        e.RenderTransformOrigin = new Point(0.5, 0.5);
        return (ns, nt);
    }

    public static void FadeIn(UIElement e, int ms = 400, int delay = 0) =>
        e.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(0, 1, T(ms)) { BeginTime = T(delay), EasingFunction = Out });

    public static void FadeOut(UIElement e, int ms = 400, Action? done = null)
    {
        var a = new DoubleAnimation(e.Opacity, 0, T(ms)) { EasingFunction = Out };
        if (done != null) a.Completed += (_, _) => done();
        e.BeginAnimation(UIElement.OpacityProperty, a);
    }

    /// <param name="from">null = continue from wherever the element is now</param>
    public static void SlideX(UIElement e, double? from, double to, int ms = 500, int delay = 0) =>
        Parts(e).Move.BeginAnimation(TranslateTransform.XProperty,
            new DoubleAnimation { From = from, To = to, Duration = T(ms), BeginTime = T(delay), EasingFunction = Out });

    public static void SlideY(UIElement e, double? from, double to, int ms = 500, int delay = 0) =>
        Parts(e).Move.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation { From = from, To = to, Duration = T(ms), BeginTime = T(delay), EasingFunction = Out });

    /// <summary>Scale with a soft overshoot (pop) when growing.</summary>
    public static void Scale(UIElement e, double from, double to, int ms = 500, int delay = 0, bool pop = false)
    {
        var s = Parts(e).Scale;
        var a = new DoubleAnimation(from, to, T(ms)) { BeginTime = T(delay), EasingFunction = pop ? Pop : Out };
        s.BeginAnimation(ScaleTransform.ScaleXProperty, a);
        s.BeginAnimation(ScaleTransform.ScaleYProperty, a.Clone());
    }

    /// <summary>Gentle endless up/down drift.</summary>
    public static void Float(UIElement e, double amplitude = 6, double seconds = 3.2, int delay = 0) =>
        Parts(e).Move.BeginAnimation(TranslateTransform.YProperty,
            new DoubleAnimation(-amplitude, amplitude, TimeSpan.FromSeconds(seconds))
            { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Soft, BeginTime = T(delay) });

    /// <summary>Soft breathing opacity (loading text, Start button).</summary>
    public static void Pulse(UIElement e, double minOpacity = 0.45, int ms = 900, int delay = 0) =>
        e.BeginAnimation(UIElement.OpacityProperty,
            new DoubleAnimation(1, minOpacity, T(ms))
            { AutoReverse = true, RepeatBehavior = RepeatBehavior.Forever, EasingFunction = Soft, BeginTime = T(delay) });

    public static void StopPulse(UIElement e)
    {
        e.BeginAnimation(UIElement.OpacityProperty, null);
        e.Opacity = 1;
    }

    /// <summary>Items rise and fade in one after another.</summary>
    public static void Stagger(IEnumerable<UIElement> items, int step = 70, int ms = 450, int delay = 0, double dy = 14)
    {
        int i = 0;
        foreach (var e in items)
        {
            int d = delay + i++ * step;
            FadeIn(e, ms, d);
            SlideY(e, dy, 0, ms, d);
        }
    }
}
