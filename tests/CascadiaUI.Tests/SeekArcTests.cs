using Avalonia;
using Avalonia.Automation.Peers;
using Avalonia.Automation.Provider;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using CascadiaUI.Controls;

namespace CascadiaUI.Tests;

public class SeekArcTests
{
    private const double Center = 100;

    /// <summary>A 200x200 arc filling its window: full circle from the top, pure colours.</summary>
    private static (Window Window, SeekArc Arc) Show(Action<SeekArc>? setup = null)
    {
        var arc = new SeekArc
        {
            Width = 200, Height = 200, StartAngle = 0, SweepAngle = 360, StrokeThickness = 10, ThumbSize = 20,
            Foreground = Brushes.Red, TrackBrush = Brushes.Lime, ThumbBrush = Brushes.Blue,
            AnimationDuration = TimeSpan.Zero,
        };
        setup?.Invoke(arc);
        var window = new Window
        {
            Width = 200, Height = 200, Background = Brushes.White, Content = arc,
            WindowDecorations = WindowDecorations.None,
        };
        window.Show();
        Dispatcher.UIThread.RunJobs();
        return (window, arc);
    }

    /// <summary>The window point at an angle, clockwise from the top.</summary>
    private static Point At(double degrees, double radius = 90)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(Center + radius * Math.Sin(radians), Center - radius * Math.Cos(radians));
    }

    private static void Tap(Window window, double degrees, double radius = 90)
    {
        window.MouseDown(At(degrees, radius), MouseButton.Left);
        window.MouseUp(At(degrees, radius), MouseButton.Left);
    }

    private static void Drag(Window window, params double[] degrees)
    {
        window.MouseDown(At(degrees[0]), MouseButton.Left);
        foreach (var angle in degrees.Skip(1))
        {
            window.MouseMove(At(angle), RawInputModifiers.LeftMouseButton);
        }

        window.MouseUp(At(degrees[^1]), MouseButton.Left);
    }

    private static Func<double, double, Color> Render(Window window)
    {
        Dispatcher.UIThread.RunJobs();
        AvaloniaHeadlessPlatform.ForceRenderTimerTick();
        var frame = window.CaptureRenderedFrame()!;
        return (degrees, radius) =>
        {
            var point = At(degrees, radius);
            using var buffer = frame.Lock();
            var pixel = System.Runtime.InteropServices.Marshal.ReadInt32(
                buffer.Address + (int)point.Y * buffer.RowBytes + (int)point.X * 4);
            byte a = (byte)(pixel & 255), b = (byte)(pixel >> 8 & 255), c = (byte)(pixel >> 16 & 255);
            return buffer.Format == PixelFormat.Bgra8888 ? Color.FromRgb(c, b, a) : Color.FromRgb(a, b, c);
        };
    }

    [Test]
    [Arguments(0, 100)]
    [Arguments(100, 200)]
    [Arguments(-100, 100)]
    [Arguments(0, 1)]
    public async Task Tap_FromEitherEnd_SelectsThePoint(double min, double max)
    {
        var (window, arc) = Show(a => { a.Minimum = min; a.Maximum = max; });
        foreach (var start in new[] { min, max })
        {
            foreach (var degrees in new[] { 45, 90, 180, 270, 315 })
            {
                arc.Value = start;
                Tap(window, degrees);
                await Assert.That(arc.Value).IsEqualTo(min + (max - min) * degrees / 360).Within((max - min) * 0.001);
            }
        }

        window.Close();
    }

    [Test]
    public async Task Tap_HonoursStartAngleAndSweep()
    {
        var (window, arc) = Show(a => { a.StartAngle = 210; a.SweepAngle = 300; });
        Tap(window, 0);
        await Assert.That(arc.Value).IsEqualTo(50).Within(0.1);
        Tap(window, 270);
        await Assert.That(arc.Value).IsEqualTo(20).Within(0.1);
        window.Close();
    }

    [Test]
    public async Task Tap_WithReversedDirection_RunsCounterclockwise()
    {
        var (window, arc) = Show(a => a.IsDirectionReversed = true);
        Tap(window, 270);
        await Assert.That(arc.Value).IsEqualTo(25).Within(0.1);
        window.Close();
    }

    [Test]
    public async Task Drag_IntoTheGap_SelectsTheNearestEnd()
    {
        var (window, arc) = Show(a => { a.StartAngle = 210; a.SweepAngle = 300; });
        Drag(window, 90, 140, 160, 170);
        await Assert.That(arc.Value).IsEqualTo(100);
        Drag(window, 270, 220, 200, 190);
        await Assert.That(arc.Value).IsEqualTo(0);
        window.Close();
    }

    [Test]
    public async Task Drag_PastAnEnd_DoesNotJumpToTheOther()
    {
        var (window, arc) = Show();
        Drag(window, 270, 330, 355, 5, 20);
        await Assert.That(arc.Value).IsGreaterThan(98);
        Drag(window, 90, 30, 5, 355, 340);
        await Assert.That(arc.Value).IsLessThan(2);
        window.Close();
    }

    [Test]
    public async Task Grab_ThumbAtMinimum_DoesNotJumpToMaximum()
    {
        var (window, arc) = Show();
        Tap(window, 357);
        await Assert.That(arc.Value).IsEqualTo(0);
        window.Close();
    }

    [Test]
    public async Task Press_OutsideTheRing_IsIgnored()
    {
        var (window, arc) = Show(a => a.Value = 30);
        Tap(window, 180, radius: 40);
        Tap(window, 135, radius: 130);
        await Assert.That(arc.Value).IsEqualTo(30);
        window.Close();
    }

    [Test]
    public async Task Press_WhenTheArcIsNotAtTheOrigin_HitsTheRing()
    {
        var (window, arc) = Show();
        window.Width = window.Height = 400;
        Dispatcher.UIThread.RunJobs();
        window.MouseDown(new Point(200, 290), MouseButton.Left);
        window.MouseUp(new Point(200, 290), MouseButton.Left);
        await Assert.That(arc.Value).IsEqualTo(50).Within(0.1);
        window.Close();
    }

    [Test]
    public async Task Press_WithRightButton_IsIgnored()
    {
        var (window, arc) = Show(a => a.Value = 30);
        window.MouseDown(At(180), MouseButton.Right);
        window.MouseUp(At(180), MouseButton.Right);
        await Assert.That(arc.Value).IsEqualTo(30);
        window.Close();
    }

    [Test]
    public async Task IsDragging_LastsFromPressToRelease()
    {
        var (window, arc) = Show();
        window.MouseDown(At(90), MouseButton.Left);
        await Assert.That(arc.IsDragging).IsTrue();
        await Assert.That(arc.Classes.Contains(":pressed")).IsTrue();
        window.MouseMove(At(100, radius: 20), RawInputModifiers.LeftMouseButton);
        await Assert.That(arc.Value).IsEqualTo(100 * 100 / 360.0).Within(0.1);
        window.MouseUp(At(100), MouseButton.Left);
        await Assert.That(arc.IsDragging).IsFalse();
        await Assert.That(arc.Classes.Contains(":pressed")).IsFalse();
        window.MouseMove(At(200), RawInputModifiers.None);
        await Assert.That(arc.Value).IsLessThan(30);
        window.Close();
    }

    [Test]
    public async Task IsDragging_IsTrueForEveryChangeOfTheDrag()
    {
        var (window, arc) = Show();
        var changes = new List<bool>();
        arc.ValueChanged += (_, _) => changes.Add(arc.IsDragging);
        Drag(window, 90, 100, 110);
        await Assert.That(changes.Count).IsEqualTo(3);
        await Assert.That(changes.All(dragging => dragging)).IsTrue();
        window.Close();
    }

    [Test]
    public async Task ReadOnly_IgnoresPointerAndKeyboard()
    {
        var (window, arc) = Show(a => { a.Value = 30; a.IsReadOnly = true; });
        Tap(window, 180);
        arc.Focus();
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        await Assert.That(arc.Value).IsEqualTo(30);
        window.Close();
    }

    [Test]
    public async Task Keyboard_MovesTheValue()
    {
        var (window, arc) = Show(a => { a.Value = 50; a.SmallChange = 1; a.LargeChange = 10; });
        await Assert.That(arc.Focus()).IsTrue();
        foreach (var (key, physical, expected) in new[]
                 {
                     (Key.Right, PhysicalKey.ArrowRight, 51), (Key.Up, PhysicalKey.ArrowUp, 52),
                     (Key.Left, PhysicalKey.ArrowLeft, 51), (Key.Down, PhysicalKey.ArrowDown, 50),
                     (Key.PageUp, PhysicalKey.PageUp, 60), (Key.PageDown, PhysicalKey.PageDown, 50),
                     (Key.End, PhysicalKey.End, 100), (Key.Right, PhysicalKey.ArrowRight, 100),
                     (Key.Home, PhysicalKey.Home, 0),
                 })
        {
            window.KeyPress(key, RawInputModifiers.None, physical, null);
            await Assert.That(arc.Value).IsEqualTo(expected);
        }

        window.Close();
    }

    [Test]
    public async Task SnapToTick_RoundsPointerAndKeyboard()
    {
        var (window, arc) = Show(a =>
        {
            a.Minimum = 5; a.Maximum = 47; a.TickFrequency = 10; a.IsSnapToTickEnabled = true;
        });
        Tap(window, 130);
        await Assert.That(arc.Value).IsEqualTo(25);
        arc.Focus();
        window.KeyPress(Key.Right, RawInputModifiers.None, PhysicalKey.ArrowRight, null);
        await Assert.That(arc.Value).IsEqualTo(35);
        window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
        await Assert.That(arc.Value).IsEqualTo(47);
        window.KeyPress(Key.Left, RawInputModifiers.None, PhysicalKey.ArrowLeft, null);
        await Assert.That(arc.Value).IsEqualTo(45);
        window.Close();
    }

    [Test]
    public async Task Render_DrawsProgressTrackAndThumb()
    {
        var (window, arc) = Show(a => a.Value = 50);
        var color = Render(window);
        await Assert.That(color(90, 90)).IsEqualTo(Colors.Red);
        await Assert.That(color(180, 90)).IsEqualTo(Colors.Blue);
        await Assert.That(color(270, 90)).IsEqualTo(Colors.Lime);
        await Assert.That(color(90, 50)).IsEqualTo(Colors.White);

        arc.Value = 25;
        color = Render(window);
        await Assert.That(color(90, 90)).IsEqualTo(Colors.Blue);
        await Assert.That(color(180, 90)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    [Test]
    public async Task Render_LeavesTheGapEmpty()
    {
        var (window, _) = Show(a => { a.StartAngle = 210; a.SweepAngle = 300; a.Value = 100; });
        var color = Render(window);
        await Assert.That(color(180, 90)).IsEqualTo(Colors.White);
        await Assert.That(color(0, 90)).IsEqualTo(Colors.Red);
        await Assert.That(color(150, 90)).IsEqualTo(Colors.Blue);
        window.Close();
    }

    [Test]
    public async Task Render_ReadOnly_HasNoThumb()
    {
        var (window, _) = Show(a => { a.Value = 50; a.IsReadOnly = true; });
        var color = Render(window);
        await Assert.That(color(175, 90)).IsEqualTo(Colors.Red);
        window.Close();
    }

    [Test]
    public async Task Render_EmptyRange_ShowsTheStart()
    {
        var (window, _) = Show(a => { a.Minimum = 5; a.Maximum = 5; });
        var color = Render(window);
        await Assert.That(color(0, 90)).IsEqualTo(Colors.Blue);
        await Assert.That(color(180, 90)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    // Long enough to never end during a test.
    private static readonly TimeSpan Slow = TimeSpan.FromMinutes(1);

    [Test]
    public async Task Animation_ReachesTheNewValue_WhichChangesAtOnce()
    {
        var (window, arc) = Show(a => a.AnimationDuration = TimeSpan.FromMilliseconds(150));
        Render(window);
        arc.Value = 50;
        await Assert.That(arc.Value).IsEqualTo(50);
        await Assert.That(Render(window)(180, 90)).IsEqualTo(Colors.Lime);

        var color = Render(window);
        for (var i = 0; i < 100 && color(180, 90) != Colors.Blue; i++)
        {
            await Task.Delay(20);
            color = Render(window);
        }

        await Assert.That(color(180, 90)).IsEqualTo(Colors.Blue);
        await Assert.That(color(90, 90)).IsEqualTo(Colors.Red);
        window.Close();
    }

    [Test]
    public async Task Animation_RunsForPressesOnTheRing()
    {
        var (window, arc) = Show(a => a.AnimationDuration = Slow);
        Tap(window, 180);
        await Assert.That(arc.Value).IsEqualTo(50).Within(0.1);
        await Assert.That(Render(window)(180, 90)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    [Test]
    public async Task Animation_RunsForTheKeyboard()
    {
        var (window, arc) = Show(a => a.AnimationDuration = Slow);
        arc.Focus();
        window.KeyPress(Key.End, RawInputModifiers.None, PhysicalKey.End, null);
        await Assert.That(arc.Value).IsEqualTo(100);
        await Assert.That(Render(window)(180, 90)).IsEqualTo(Colors.Lime);
        window.Close();
    }

    [Test]
    public async Task Animation_DoesNotSlowDownDrags()
    {
        var (window, _) = Show(a => a.AnimationDuration = Slow);
        Drag(window, 0, 30, 60, 90);
        await Assert.That(Render(window)(90, 90)).IsEqualTo(Colors.Blue);
        window.Close();
    }

    [Test]
    public async Task Animation_DoesNotRunWhenFirstShownNorForANewRange()
    {
        var (window, arc) = Show(a => { a.AnimationDuration = Slow; a.Value = 50; });
        await Assert.That(Render(window)(180, 90)).IsEqualTo(Colors.Blue);
        arc.Maximum = 200;
        await Assert.That(Render(window)(90, 90)).IsEqualTo(Colors.Blue);
        window.Close();
    }

    [Test]
    public async Task Theme_GivesColoursAndSize()
    {
        var arc = new SeekArc();
        var window = new Window { Content = new StackPanel { Children = { arc } } };
        window.Show();
        await Assert.That(arc.Bounds.Width).IsEqualTo(160);
        await Assert.That(arc.Bounds.Height).IsEqualTo(160);
        await Assert.That((arc.Foreground as ISolidColorBrush)?.Color).IsEqualTo(CascadiaTheme.Current!.Accent);
        await Assert.That(arc.TrackBrush).IsNotNull();
        await Assert.That(arc.ThumbBrush).IsNotNull();
        await Assert.That(arc.AnimationDuration).IsEqualTo(TimeSpan.FromMilliseconds(200));
        window.Close();
    }

    [Test]
    public async Task Automation_IsASliderWithARange()
    {
        var (window, arc) = Show(a => a.Value = 30);
        var peer = ControlAutomationPeer.CreatePeerForElement(arc);
        await Assert.That(peer.GetAutomationControlType()).IsEqualTo(AutomationControlType.Slider);
        var range = peer.GetProvider<IRangeValueProvider>();
        await Assert.That(range).IsNotNull();
        await Assert.That(range!.IsReadOnly).IsFalse();
        range.SetValue(40);
        await Assert.That(arc.Value).IsEqualTo(40);
        arc.IsReadOnly = true;
        await Assert.That(range.IsReadOnly).IsTrue();
        window.Close();
    }
}
