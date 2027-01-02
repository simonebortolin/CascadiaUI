using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Threading;

namespace CascadiaUI.Tests;

/// <summary>Helpers for the arc controls, shown 200x200 in a window of the same size.</summary>
internal static class ArcTesting
{
    private const double Center = 100;

    /// <summary>The window point at an angle, clockwise from the top.</summary>
    public static Point At(double degrees, double radius = 90)
    {
        var radians = degrees * Math.PI / 180;
        return new Point(Center + radius * Math.Sin(radians), Center - radius * Math.Cos(radians));
    }

    public static Func<double, double, Color> Render(Window window)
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
}
