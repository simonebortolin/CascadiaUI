using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Media;

namespace CascadiaUI.Controls;

/// <summary>
/// A value drawn as an arc over a track: what <see cref="ProgressRing"/>, which shows a value, and
/// <see cref="SeekArc"/>, which lets the user choose it, have in common.
/// </summary>
/// <remarks><see cref="TemplatedControl.Foreground"/> paints the part up to the value.</remarks>
public abstract partial class ArcBase : RangeBase
{
    private double _animationStart;
    private TimeSpan? _animationStartTime;
    private bool _isAnimating;
    private bool _isFrameRequested;

    /// <summary>Where the arc starts, in degrees clockwise from the top.</summary>
    [GeneratedStyledProperty]
    public partial double StartAngle { get; set; }

    /// <summary>How many degrees the arc covers, up to 360.</summary>
    [GeneratedStyledProperty(DefaultValue = 360)]
    public partial double SweepAngle { get; set; }

    /// <summary>Whether the value grows counterclockwise.</summary>
    [GeneratedStyledProperty]
    public partial bool IsDirectionReversed { get; set; }

    [GeneratedStyledProperty(DefaultValue = 3)]
    public partial double StrokeThickness { get; set; }

    /// <summary>Paints the part of the ring after the value.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? TrackBrush { get; set; }

    /// <summary>
    /// How long the arc takes to reach a new value, zero for no animation. Only the drawing is
    /// animated: <see cref="RangeBase.Value"/> changes at once.
    /// </summary>
    [GeneratedStyledProperty]
    public partial TimeSpan AnimationDuration { get; set; }

    static ArcBase()
    {
        AffectsRender<ArcBase>(
            StartAngleProperty, SweepAngleProperty, IsDirectionReversedProperty, StrokeThicknessProperty,
            ForegroundProperty, TrackBrushProperty);
    }

    private protected ArcBase()
    {
    }

    /// <summary>Position of the value as drawn, behind the real one during an animation.</summary>
    private protected double ShownFraction { get; private set; }

    /// <summary>Whether a change of the value now starts an animation. One already running goes on in any case.</summary>
    private protected virtual bool CanAnimate => true;

    private protected Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    /// <summary>Width of the ring, with what comes out of the stroke.</summary>
    private protected virtual double RingWidth => StrokeThickness;

    /// <summary>Radius of the middle of the ring.</summary>
    private protected double Radius => Math.Max(0, (Math.Min(Bounds.Width, Bounds.Height) - RingWidth) / 2);

    private protected double Sweep => Math.Clamp(SweepAngle, 0, 360);

    private protected double ValueFraction => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Radius > 0)
        {
            DrawArc(context, TrackBrush, 1);
            DrawArc(context, Foreground, ShownFraction);
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ValueProperty)
        {
            OnValueChanged();
        }
        else if (change.Property == MinimumProperty || change.Property == MaximumProperty)
        {
            ShowValue();
        }
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        ShowValue();
    }

    private void OnValueChanged()
    {
        if (!CanAnimate && _isAnimating)
        {
            return; // it ends at the new value
        }

        if (CanAnimate && IsLoaded && IsEffectivelyVisible && AnimationDuration > TimeSpan.Zero)
        {
            _animationStart = ShownFraction;
            _animationStartTime = null;
            _isAnimating = true;
            RequestFrame();
        }
        else
        {
            ShowValue();
        }
    }

    /// <summary>Draws the value as it is, ending the animation.</summary>
    private protected void ShowValue()
    {
        _isAnimating = false;
        ShownFraction = ValueFraction;
        InvalidateVisual();
    }

    private void RequestFrame()
    {
        if (!_isFrameRequested && TopLevel.GetTopLevel(this) is { } topLevel)
        {
            _isFrameRequested = true;
            topLevel.RequestAnimationFrame(OnFrame);
        }
    }

    private void OnFrame(TimeSpan time)
    {
        _isFrameRequested = false;
        if (!_isAnimating)
        {
            return;
        }

        _animationStartTime ??= time;
        var progress = (time - _animationStartTime.Value) / AnimationDuration;
        if (!(progress < 1)) // also when the duration has become zero
        {
            ShowValue();
            return;
        }

        ShownFraction = _animationStart + (ValueFraction - _animationStart) * (1 - Math.Pow(1 - progress, 3));
        InvalidateVisual();
        RequestFrame();
    }

    /// <summary>The point of the ring at a fraction of the arc.</summary>
    private protected Point PointAt(double fraction)
    {
        var radians = (StartAngle + (IsDirectionReversed ? -1 : 1) * fraction * Sweep) * Math.PI / 180;
        return Center + new Point(Math.Sin(radians), -Math.Cos(radians)) * Radius;
    }

    private void DrawArc(DrawingContext context, IBrush? brush, double fraction)
    {
        if (brush is null || fraction <= 0 || Sweep <= 0)
        {
            return;
        }

        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            var size = new Size(Radius, Radius);
            var direction = IsDirectionReversed ? SweepDirection.CounterClockwise : SweepDirection.Clockwise;
            path.BeginFigure(PointAt(0), isFilled: false);
            // In two halves: a single arc cannot be a full circle.
            path.ArcTo(PointAt(fraction / 2), size, 0, false, direction);
            path.ArcTo(PointAt(fraction), size, 0, false, direction);
            path.EndFigure(isClosed: false);
        }

        context.DrawGeometry(null, new Pen(brush, StrokeThickness, lineCap: PenLineCap.Round), geometry);
    }
}
