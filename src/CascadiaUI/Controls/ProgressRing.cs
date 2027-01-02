using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;

namespace CascadiaUI.Controls;

/// <summary>
/// Shows the progress of something round a circle. By default the progress is not known and an
/// accent arc sweeps round a faint track; with <see cref="IsIndeterminate"/> off the arc is as long
/// as <see cref="RangeBase.Value"/>. Set <see cref="ArcBase.StartAngle"/> and
/// <see cref="ArcBase.SweepAngle"/> to leave a gap, like in a gauge.
/// </summary>
/// <remarks>To let the user change the value use <see cref="SeekArc"/>.</remarks>
[PseudoClasses(":active", ":indeterminate")]
public partial class ProgressRing : ArcBase
{
    /// <summary>Whether the spinner turns. Ignored when <see cref="IsIndeterminate"/> is off.</summary>
    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool IsActive { get; set; }

    /// <summary>Whether to spin, round the whole circle, rather than show the value.</summary>
    [GeneratedStyledProperty(DefaultValue = true)]
    public partial bool IsIndeterminate { get; set; }

    static ProgressRing()
    {
        ValueProperty.OverrideMetadata<ProgressRing>(new StyledPropertyMetadata<double>(defaultBindingMode: BindingMode.OneWay));
        AffectsRender<ProgressRing>(IsIndeterminateProperty);
        IsActiveProperty.Changed.AddClassHandler<ProgressRing>((ring, e) => ring.PseudoClasses.Set(":active", e.GetNewValue<bool>()));
        IsIndeterminateProperty.Changed.AddClassHandler<ProgressRing>((ring, e) => ring.PseudoClasses.Set(":indeterminate", e.GetNewValue<bool>()));
    }

    public ProgressRing()
    {
        PseudoClasses.Set(":active", IsActive);
        PseudoClasses.Set(":indeterminate", IsIndeterminate);
    }

    private protected override bool CanAnimate => !IsIndeterminate;

    /// <summary>Draws the value, the spinner is in the template.</summary>
    public override void Render(DrawingContext context)
    {
        if (!IsIndeterminate)
        {
            base.Render(context);
        }
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new ProgressRingAutomationPeer(this);

    private sealed class ProgressRingAutomationPeer(ProgressRing owner) : RangeBaseAutomationPeer(owner), IRangeValueProvider
    {
        bool IRangeValueProvider.IsReadOnly => true;

        void IRangeValueProvider.SetValue(double value) => throw new InvalidOperationException("The progress is read-only.");

        protected override string GetClassNameCore() => nameof(ProgressRing);

        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ProgressBar;

        // A spinner has no value to read.
        protected override object? GetProviderCore(Type providerType) =>
            owner.IsIndeterminate && providerType == typeof(IRangeValueProvider) ? null : base.GetProviderCore(providerType);
    }
}
