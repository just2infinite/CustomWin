using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using System.Windows.Threading;
namespace CustomWin.UI.Animations;

/// <summary>Floating green glass bubbles with depth (big = slow and soft). Call Stop() when hidden.</summary>
public sealed class BubblesCanvas : Canvas
{
    public int Count { get; set; } = 22;

    static readonly Random Rng = new();
    static readonly Brush[] Fills = MakeFills();
    static readonly Brush Edge = MakeEdge();
    readonly DispatcherTimer _resize = new() { Interval = TimeSpan.FromMilliseconds(250) };
    bool _running;

    public BubblesCanvas()
    {
        ClipToBounds = true;
        IsHitTestVisible = false;
        Loaded += (_, _) => Start();
        Unloaded += (_, _) => Stop();
        _resize.Tick += (_, _) => { _resize.Stop(); if (_running) Start(); };
        SizeChanged += (_, _) => { if (_running) { _resize.Stop(); _resize.Start(); } };   // re-fit after resizing
    }

    static Brush[] MakeFills() =>
        new[] { "#2BD96B", "#1FB85A", "#7CF0A5" }.Select(h =>
        {
            var c = (Color)ColorConverter.ConvertFromString(h);
            var b = new RadialGradientBrush { Center = new Point(.4, .4), GradientOrigin = new Point(.3, .3) };
            b.GradientStops.Add(new GradientStop(Color.FromArgb(170, c.R, c.G, c.B), 0));
            b.GradientStops.Add(new GradientStop(Color.FromArgb(40, c.R, c.G, c.B), 1));
            b.Freeze();
            return (Brush)b;
        }).ToArray();

    static Brush MakeEdge()
    {
        var b = new SolidColorBrush(Color.FromArgb(90, 43, 217, 107));
        b.Freeze();
        return b;
    }

    public void Start()
    {
        Stop();
        _running = true;
        double w = ActualWidth, h = ActualHeight;
        if (Count <= 0 || w < 1 || h < 1) return;

        for (int i = 0; i < Count; i++)
        {
            double size = Rng.Next(22, 120);
            double depth = size / 120.0;                              // 0 = small/near-fast, 1 = big/far-slow
            var b = new Ellipse
            {
                Width = size, Height = size,
                Fill = Fills[Rng.Next(Fills.Length)],
                Stroke = Edge, StrokeThickness = 1,
                Opacity = Math.Min(1, 0.85 - depth * 0.35 + Rng.NextDouble() * 0.15)
            };
            SetLeft(b, Rng.NextDouble() * Math.Max(1, w - size));
            Children.Add(b);

            double secs = 8 + depth * 12 + Rng.NextDouble() * 4;
            var rise = new DoubleAnimation(h + size, -size, TimeSpan.FromSeconds(secs))
            {
                RepeatBehavior = RepeatBehavior.Forever,
                BeginTime = TimeSpan.FromSeconds(-Rng.NextDouble() * secs)   // start mid-flight: never an empty screen
            };
            var sway = new DoubleAnimation(-34, 34, TimeSpan.FromSeconds(2.5 + Rng.NextDouble() * 3.5))
            {
                AutoReverse = true,
                RepeatBehavior = RepeatBehavior.Forever,
                EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut }
            };
            var t = new TranslateTransform();
            b.RenderTransform = t;
            b.BeginAnimation(TopProperty, rise);
            t.BeginAnimation(TranslateTransform.XProperty, sway);
        }
    }

    public void Stop()
    {
        _running = false;
        _resize.Stop();
        foreach (UIElement c in Children) c.BeginAnimation(TopProperty, null);
        Children.Clear();
    }
}
