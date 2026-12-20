using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace GamePiP;

/// <summary>
/// Non-intrusive, click-through, no-activate HUD toast that floats above games and WebView2.
/// </summary>
public sealed class ToastWindow : Window
{
    private readonly TextBlock _label;
    private readonly DispatcherTimer _hideTimer;

    public ToastWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        IsHitTestVisible = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        _label = new TextBlock
        {
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 250, 252)),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 12.5,
            VerticalAlignment = VerticalAlignment.Center
        };

        Content = new Border
        {
            Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(228, 15, 23, 42)),
            BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(200, 225, 29, 72)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(12, 6, 12, 6),
            Child = _label
        };

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1650)
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            Hide();
        };

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyToastWindowStyles(hwnd);
        };
    }

    public void ShowToast(string message, double anchorLeft, double anchorTop, double anchorWidth)
    {
        _label.Text = message;

        UpdateLayout();
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double toastWidth = DesiredSize.Width > 0 ? DesiredSize.Width : 220;
        double targetLeft = anchorLeft + (anchorWidth - toastWidth) / 2.0;
        double targetTop = anchorTop + 10;

        // Keep within primary screen bounds cleanly
        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - toastWidth - 12;
        double minLeft = SystemParameters.VirtualScreenLeft + 12;
        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = Math.Max(SystemParameters.VirtualScreenTop + 12, targetTop);

        if (!IsVisible)
            Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyToastWindowStyles(hwnd);

        _hideTimer.Stop();
        _hideTimer.Start();
    }
}
