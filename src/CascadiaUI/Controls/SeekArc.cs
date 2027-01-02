using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Rendering;

namespace CascadiaUI.Controls;

/// <summary>
/// A slider bent round a circle: drag the thumb, press anywhere on the ring or use the keyboard.
/// To only show a value use <see cref="ProgressRing"/>. To show the value in the middle, put the
/// arc and a <see cref="TextBlock"/> in the same panel.
/// </summary>
/// <remarks>
/// <see cref="TemplatedControl.BorderBrush"/> and <see cref="TemplatedControl.BorderThickness"/>
/// are the outline of the thumb.
/// </remarks>
[PseudoClasses(":pressed")]
public partial class SeekArc : ArcBase, ICustomHitTest
{
    /// <summary>Position on the arc (0 to 1) of the last press or move of the current drag.</summary>
    private double? _lastFraction;

    /// <summary>Whether a press is moving the thumb to a point away from it.</summary>
    private bool _isJumping;

    /// <summary>Diameter of the thumb.</summary>
    [GeneratedStyledProperty(DefaultValue = 18)]
    public partial double ThumbSize { get; set; }

    [GeneratedStyledProperty]
    public partial IBrush? ThumbBrush { get; set; }

    /// <summary>Distance between the values selectable with <see cref="IsSnapToTickEnabled"/>.</summary>
    [GeneratedStyledProperty]
    public partial double TickFrequency { get; set; }

    /// <summary>Whether the user can only select multiples of <see cref="TickFrequency"/> from the minimum, and the maximum.</summary>
    [GeneratedStyledProperty]
    public partial bool IsSnapToTickEnabled { get; set; }

    /// <summary>Whether the user is dragging: when it turns false the value is final.</summary>
    [GeneratedDirectProperty]
    public partial bool IsDragging { get; private set; }

    static SeekArc()
    {
        FocusableProperty.OverrideDefaultValue<SeekArc>(true);
        StartAngleProperty.OverrideDefaultValue<SeekArc>(210);
        SweepAngleProperty.OverrideDefaultValue<SeekArc>(300);
        StrokeThicknessProperty.OverrideDefaultValue<SeekArc>(6);
        AffectsRender<SeekArc>(ThumbSizeProperty, ThumbBrushProperty, BorderBrushProperty, BorderThicknessProperty);
        IsDraggingProperty.Changed.AddClassHandler<SeekArc>((arc, e) => arc.PseudoClasses.Set(":pressed", e.GetNewValue<bool>()));
    }

    /// <summary>Only the ring takes the pointer: what is in the middle stays usable.</summary>
    bool ICustomHitTest.HitTest(Point point) => Math.Abs(Distance(point, Center) - Radius) <= RingWidth / 2 + 2;

    private protected override double RingWidth => Math.Max(ThumbSize, StrokeThickness);

    // Dragging follows the pointer, but lets the animation of the press that started it end.
    private protected override bool CanAnimate => !IsDragging || _isJumping;

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        if (Radius > 0)
        {
            var border = BorderThickness.Top;
            var radius = (ThumbSize - border) / 2;
            context.DrawEllipse(ThumbBrush, border > 0 ? new Pen(BorderBrush, border) : null, PointAt(ShownFraction), radius, radius);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new SeekArcAutomationPeer(this);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.Handled || !e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            return;
        }

        // Grabbing the thumb starts a drag from the value, anywhere else is a jump to that point.
        var point = e.GetPosition(this);
        _lastFraction = Distance(point, PointAt(ShownFraction)) <= RingWidth / 2 ? ValueFraction : null;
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
        if (e.Handled || e.KeyModifiers != KeyModifiers.None)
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

    private static double Distance(Point a, Point b) => Point.Distance(a, b);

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

    private sealed class SeekArcAutomationPeer(SeekArc owner) : RangeBaseAutomationPeer(owner)
    {
        protected override string GetClassNameCore() => nameof(SeekArc);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.Slider;
    }
}
