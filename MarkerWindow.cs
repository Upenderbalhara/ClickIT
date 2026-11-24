using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ClickIT;

/// <summary>A small numbered, draggable circle marking one click target.</summary>
public class MarkerWindow : Window
{
    private readonly TextBlock label;
    private readonly IntPtr handle;
    public bool Draggable { get; private set; } = true;

    public MarkerWindow(int number)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        Width = 44;
        Height = 44;

        label = new TextBlock
        {
            Text = number.ToString(),
            Foreground = Brushes.White,
            FontWeight = FontWeights.Bold,
            FontSize = 16,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            IsHitTestVisible = false
        };
        var circle = new Ellipse
        {
            Fill = new SolidColorBrush(Color.FromArgb(190, 255, 152, 0)),
            Stroke = Brushes.White,
            StrokeThickness = 2
        };
        var grid = new Grid();
        grid.Children.Add(circle);
        grid.Children.Add(label);
        Content = grid;

        handle = new WindowInteropHelper(this).EnsureHandle();
        int ex = Native.GetWindowLong(handle, Native.GWL_EXSTYLE);
        Native.SetWindowLong(handle, Native.GWL_EXSTYLE, ex | Native.WS_EX_NOACTIVATE | Native.WS_EX_TOOLWINDOW);

        MouseLeftButtonDown += (_, _) => { if (Draggable) { try { DragMove(); } catch { } } };
    }

    public (int x, int y) Center()
    {
        Native.GetWindowRect(handle, out var r);
        return ((r.Left + r.Right) / 2, (r.Top + r.Bottom) / 2);
    }

    public void PlaceCenter(int x, int y)
    {
        Native.GetWindowRect(handle, out var r);
        int w = r.Right - r.Left, h = r.Bottom - r.Top;
        Native.SetWindowPos(handle, IntPtr.Zero, x - w / 2, y - h / 2, 0, 0,
            Native.SWP_NOSIZE | Native.SWP_NOZORDER | Native.SWP_NOACTIVATE);
    }

    /// <summary>While running, mouse clicks pass straight through the marker.</summary>
    public void SetClickThrough(bool on)
    {
        int ex = Native.GetWindowLong(handle, Native.GWL_EXSTYLE);
        ex = on ? (ex | Native.WS_EX_TRANSPARENT) : (ex & ~Native.WS_EX_TRANSPARENT);
        Native.SetWindowLong(handle, Native.GWL_EXSTYLE, ex);
        Draggable = !on;
        Opacity = on ? 0.35 : 1.0;
    }
}
