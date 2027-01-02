using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Media;
using Avalonia.Threading;
using CascadiaUI.Controls;
using static CascadiaUI.Tests.ArcTesting;

namespace CascadiaUI.Tests;

public class ProgressRingTests
{
    private const double Radius = 95;

    /// <summary>A 200x200 ring filling its window, in pure colours.</summary>
    private static (Window Window, ProgressRing Ring) Show(Action<ProgressRing>? setup = null)
    {
        var ring = new ProgressRing
        {
            Width = 200, Height = 200, StrokeThickness = 10, Foreground = Brushes.Red, TrackBrush = Brushes.Lime,
            AnimationDuration = TimeSpan.Zero,
        };
        setup?.Invoke(ring);
        var window = new Window
        {
            Width = 200, Height = 200, Background = Brushes.White, Content = ring,
            WindowDecorations = WindowDecorations.None,
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, ring);
    }

    /// <summary>How many degrees of the ring have a colour.</summary>
    private static int Degrees(Window window, Color color)
    {
        var at = Render(window);
        return Enumerable.Range(0, 360).Count(degrees => at(degrees, Radius) == color);
    }

    [Test]
    public async Task Indeterminate_IsTheDefault_AndIgnoresTheValue()
    {
        var (window, ring) = Show(r => r.Value = 100);
        await Assert.That(ring.IsIndeterminate).IsTrue();
        await Assert.That(Degrees(window, Colors.Red)).IsBetween(100, 130);
        await Assert.That(Degrees(window, Colors.Lime)).IsBetween(220, 260);
        window.Close();
    }

    [Test]
    public async Task Indeterminate_Inactive_ShowsOnlyTheTrack()
    {
        var (window, _) = Show(r => r.IsActive = false);
        await Assert.That(Degrees(window, Colors.Red)).IsEqualTo(0);
        await Assert.That(Degrees(window, Colors.Lime)).IsGreaterThan(350);
        window.Close();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Determinate_ShowsTheValue_FromTheTop(bool isActive)
    {
        var (window, ring) = Show(r => { r.IsIndeterminate = false; r.IsActive = isActive; r.Value = 25; });
        var color = Render(window);
        await Assert.That(color(45, Radius)).IsEqualTo(Colors.Red);
        await Assert.That(color(180, Radius)).IsEqualTo(Colors.Lime);
        await Assert.That(color(315, Radius)).IsEqualTo(Colors.Lime);

        ring.Value = 100;
        await Assert.That(Degrees(window, Colors.Red)).IsGreaterThan(350);
        window.Close();
    }

    [Test]
    public async Task Determinate_CanBeTurnedOnAndOff()
    {
        var (window, ring) = Show(r => r.Value = 75);
        ring.IsIndeterminate = false;
        await Assert.That(Degrees(window, Colors.Red)).IsBetween(265, 285);
        ring.IsIndeterminate = true;
        await Assert.That(Degrees(window, Colors.Red)).IsBetween(100, 130);
        window.Close();
    }

    [Test]
    public async Task Determinate_WithAnglesIsAGauge()
    {
        var (window, _) = Show(r => { r.IsIndeterminate = false; r.StartAngle = 210; r.SweepAngle = 300; r.Value = 50; });
        var color = Render(window);
        await Assert.That(color(180, Radius)).IsEqualTo(Colors.White);
        await Assert.That(color(270, Radius)).IsEqualTo(Colors.Red);
        await Assert.That(color(90, Radius)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    [Test]
    public async Task Determinate_IsAnimated()
    {
        var (window, ring) = Show(r => { r.IsIndeterminate = false; r.AnimationDuration = TimeSpan.FromMinutes(1); });
        ring.Value = 50;
        await Assert.That(Render(window)(90, Radius)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    [Test]
    public async Task Theme_KeepsTheSize_AndTheRingOutOfTheTabOrder()
    {
        var ring = new ProgressRing();
        var window = new Window { Content = new StackPanel { Children = { ring } } };
        window.Show();
        await Assert.That(ring.Bounds.Width).IsEqualTo(28);
        await Assert.That(ring.StrokeThickness).IsEqualTo(3);
        await Assert.That(ring.Focusable).IsFalse();
        await Assert.That(ring.TrackBrush).IsNotNull();
        window.Close();
    }

    [Test]
    public async Task Value_BindsOneWay_LikeProgressBar()
    {
        await Assert.That(RangeBase.ValueProperty.GetMetadata(typeof(ProgressRing)).DefaultBindingMode).IsEqualTo(BindingMode.OneWay);
        await Assert.That(RangeBase.ValueProperty.GetMetadata(typeof(SeekArc)).DefaultBindingMode).IsEqualTo(BindingMode.TwoWay);
    }

    [Test]
    public async Task Automation_IsAReadOnlyProgressBar_WithAValueOnlyWhenKnown()
    {
        var (window, ring) = Show();
        var peer = ControlAutomationPeer.CreatePeerForElement(ring);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.ProgressBar);
        await Assert.That(peer.GetProvider<IRangeValueProvider>()).IsNull();
        ring.IsIndeterminate = false;
        ring.Value = 62;
        var range = peer.GetProvider<IRangeValueProvider>();
        await Assert.That(range!.Value).IsEqualTo(62);
        await Assert.That(range.IsReadOnly).IsTrue();
        window.Close();
    }
}
