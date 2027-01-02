using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

namespace CascadiaUI.Controls;

/// <summary>
/// A slider bent round a circle: drag the thumb, press anywhere on the ring or use the keyboard.
/// With <see cref="IsReadOnly"/> it is a gauge. To show the value in the middle, put the arc and
/// a <see cref="TextBlock"/> in the same panel.
/// </summary>
/// <remarks>
/// <see cref="TemplatedControl.Foreground"/> paints the selected part of the ring,
/// <see cref="TemplatedControl.BorderBrush"/> and <see cref="TemplatedControl.BorderThickness"/>
/// the outline of the thumb.
/// </remarks>
[PseudoClasses(":pressed")]
public partial class SeekArc : RangeBase, ICustomHitTest
{
    /// <summary>Position on the arc (0 to 1) of the last press or move of the current drag.</summary>
    private double? _lastFraction;

    /// <summary>Position of the thumb as drawn, behind the value during an animation.</summary>
    private double _shownFraction;
    private double _animationStart;
    private TimeSpan? _animationStartTime;
    private bool _isAnimating;
    /// <summary>Whether a press is moving the thumb to a point away from it.</summary>
    private bool _isJumping;
    private bool _isFrameRequested;

    /// <summary>Where the arc starts, in degrees clockwise from the top.</summary>
    [GeneratedStyledProperty(DefaultValue = 210)]
    public partial double StartAngle { get; set; }

    /// <summary>How many degrees the arc covers, up to 360.</summary>
    [GeneratedStyledProperty(DefaultValue = 300)]
    public partial double SweepAngle { get; set; }

    /// <summary>Whether the value grows counterclockwise.</summary>
    [GeneratedStyledProperty]
    public partial bool IsDirectionReversed { get; set; }

    [GeneratedStyledProperty(DefaultValue = 6)]
    public partial double StrokeThickness { get; set; }

    /// <summary>Diameter of the thumb.</summary>
    [GeneratedStyledProperty(DefaultValue = 18)]
    public partial double ThumbSize { get; set; }

    /// <summary>Paints the part of the ring that is not selected.</summary>
    [GeneratedStyledProperty]
    public partial IBrush? TrackBrush { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? ThumbBrush { get; set; }

    /// <summary>Whether to show the value without a thumb and ignore the user's input.</summary>
    [GeneratedStyledProperty]
    public partial bool IsReadOnly { get; set; }

    /// <summary>Distance between the values selectable with <see cref="IsSnapToTickEnabled"/>.</summary>
    [GeneratedStyledProperty]
    public partial double TickFrequency { get; set; }

    /// <summary>Whether the user can only select multiples of <see cref="TickFrequency"/> from the minimum, and the maximum.</summary>
    [GeneratedStyledProperty]
    public partial bool IsSnapToTickEnabled { get; set; }

    /// <summary>
    /// How long the arc takes to reach a new value, zero for no animation. Only the drawing is
    /// animated: <see cref="RangeBase.Value"/> changes at once. Dragging is never animated.
    /// </summary>
    [GeneratedStyledProperty]
    public partial TimeSpan AnimationDuration { get; set; }

    /// <summary>Whether the user is dragging: when it turns false the value is final.</summary>
    [GeneratedDirectProperty]
    public partial bool IsDragging { get; private set; }

    static SeekArc()
    {
        FocusableProperty.OverrideDefaultValue<SeekArc>(true);
        AffectsRender<SeekArc>(
            StartAngleProperty, SweepAngleProperty,
            IsDirectionReversedProperty, StrokeThicknessProperty, ThumbSizeProperty, IsReadOnlyProperty,
            ForegroundProperty, TrackBrushProperty, ThumbBrushProperty, BorderBrushProperty, BorderThicknessProperty);
        IsDraggingProperty.Changed.AddClassHandler<SeekArc>((arc, e) => arc.PseudoClasses.Set(":pressed", e.GetNewValue<bool>()));
    }

    private Point Center => new(Bounds.Width / 2, Bounds.Height / 2);

    private double RingWidth => Math.Max(ThumbSize, StrokeThickness);

    /// <summary>Radius of the middle of the ring.</summary>
    private double Radius => Math.Max(0, (Math.Min(Bounds.Width, Bounds.Height) - RingWidth) / 2);

    private double Sweep => Math.Clamp(SweepAngle, 0, 360);

    private double ValueFraction => Maximum > Minimum ? (Value - Minimum) / (Maximum - Minimum) : 0;

    /// <summary>Only the ring takes the pointer: what is in the middle stays usable.</summary>
    bool ICustomHitTest.HitTest(Point point) => Math.Abs(Distance(point, Center) - Radius) <= RingWidth / 2 + 2;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Radius <= 0)
        {
            return;
        }

        DrawArc(context, TrackBrush, 1);
        DrawArc(context, Foreground, _shownFraction);
        if (!IsReadOnly)
        {
            var border = BorderThickness.Top;
            var radius = (ThumbSize - border) / 2;
            context.DrawEllipse(ThumbBrush, border > 0 ? new Pen(BorderBrush, border) : null, PointAt(_shownFraction), radius, radius);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SeekArcAutomationPeer(this);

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

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || IsReadOnly || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Grabbing the thumb starts a drag from the value, anywhere else is a jump to that point.
        var point = e.GetPosition(this);
        _lastFraction = Distance(point, PointAt(_shownFraction)) <= RingWidth / 2 ? ValueFraction : null;
        IsDragging = true;
        _isJumping = _lastFraction is null;
        e.Pointer.Capture(this);
        e.PreventGestureRecognition(); // or a ScrollViewer would take the touch
        e.Handled = true;
        SelectPoint(point);
        _isJumping = false;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (IsDragging)
        {
            SelectPoint(e.GetPosition(this));
            e.Handled = true;
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if (IsDragging && e.InitialPressMouseButton == MouseButton.Left)
        {
            IsDragging = false;
            e.Pointer.Capture(null);
            e.Handled = true;
        }
    }

    protected override void OnPointerCaptureLost(PointerCaptureLostEventArgs e)
    {
        base.OnPointerCaptureLost(e);
        IsDragging = false;
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.Handled || IsReadOnly || e.KeyModifiers != KeyModifiers.None)
        {
            return;
        }

        switch (e.Key)
        {
            case Key.Right or Key.Up: MoveBy(SmallChange); break;
            case Key.Left or Key.Down: MoveBy(-SmallChange); break;
            case Key.PageUp: MoveBy(LargeChange); break;
            case Key.PageDown: MoveBy(-LargeChange); break;
            case Key.Home: SetCurrentValue(ValueProperty, Minimum); break;
            case Key.End: SetCurrentValue(ValueProperty, Maximum); break;
            default: return;
        }

        e.Handled = true;
    }

    private void OnValueChanged()
    {
        if (IsDragging && !_isJumping)
        {
            // Follow the pointer, or let the animation of the press end at the new value.
            if (!_isAnimating)
            {
                ShowValue();
            }
        }
        else if (IsLoaded && IsEffectivelyVisible && AnimationDuration > TimeSpan.Zero)
        {
            _animationStart = _shownFraction;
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
    private void ShowValue()
    {
        _isAnimating = false;
        _shownFraction = ValueFraction;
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

        _shownFraction = _animationStart + (ValueFraction - _animationStart) * (1 - Math.Pow(1 - progress, 3));
        InvalidateVisual();
        RequestFrame();
    }

    private static double Distance(Point a, Point b) => Point.Distance(a, b);

    /// <summary>The point of the ring at a fraction of the arc.</summary>
    private Point PointAt(double fraction)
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

    private void SelectPoint(Point point)
    {
        if (Sweep <= 0 || Maximum <= Minimum)
        {
            return;
        }

        var offset = point - Center;
        var degrees = Math.Atan2(offset.X, -offset.Y) * 180 / Math.PI - StartAngle;
        degrees = ((IsDirectionReversed ? -degrees : degrees) % 360 + 360) % 360;

        // The gap between the ends belongs to the nearest one.
        var fraction = degrees <= Sweep ? degrees / Sweep : degrees - Sweep < 360 - degrees ? 1 : 0;

        // Dragging past an end stays there, rather than jumping to the other.
        if (_lastFraction is { } last)
        {
            if ((Value <= Minimum && fraction - last > 0.5) || (last < 0.1 && fraction > 0.9))
            {
                SetCurrentValue(ValueProperty, Minimum);
                return;
            }

            if ((Value >= Maximum && last - fraction > 0.5) || (last > 0.9 && fraction < 0.1))
            {
                SetCurrentValue(ValueProperty, Maximum);
                return;
            }
        }

        _lastFraction = fraction;
        SetCurrentValue(ValueProperty, Snap(Minimum + fraction * (Maximum - Minimum)));
    }

    private void MoveBy(double change)
    {
        var target = Snap(Math.Clamp(Value + change, Minimum, Maximum));
        if (IsSnapToTickEnabled && TickFrequency > 0 && (change > 0 ? target <= Value : target >= Value))
        {
            // Less than a tick: go to the next one.
            var tick = (Value - Minimum) / TickFrequency;
            tick = change > 0 ? Math.Floor(tick + 1e-6) + 1 : Math.Ceiling(tick - 1e-6) - 1;
            target = Minimum + tick * TickFrequency;
        }

        SetCurrentValue(ValueProperty, Math.Clamp(target, Minimum, Maximum));
    }

    private double Snap(double value)
    {
        if (!IsSnapToTickEnabled || TickFrequency <= 0)
        {
            return value;
        }

        var tick = Minimum + Math.Round((value - Minimum) / TickFrequency) * TickFrequency;
        return tick > Maximum || Maximum - value < Math.Abs(tick - value) ? Maximum : tick;
    }

    private sealed class SeekArcAutomationPeer(SeekArc owner) : RangeBaseAutomationPeer(owner), IRangeValueProvider
    {
        bool IRangeValueProvider.IsReadOnly => owner.IsReadOnly;

        protected override string GetClassNameCore() => nameof(SeekArc);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
    }
}
