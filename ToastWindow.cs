using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GamePiP;

/// <summary>
/// Non-intrusive, click-through, smoothly animated HUD toast floating above games and WebView2.
/// </summary>
public sealed class ToastWindow : Window
{
    private readonly TextBlock _label;
    private readonly Border _pill;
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
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };

        _pill = new Border
        {
            Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(236, 15, 20, 34)),
            BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(215, 225, 29, 72)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(13, 7, 13, 7),
            Opacity = 0,
            Child = _label
        };

        Content = _pill;

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(2200)
        };
        _hideTimer.Tick += (_, _) =>
        {
            _hideTimer.Stop();
            FadeOutAndHide();
        };

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.ApplyToastWindowStyles(hwnd);
        };
    }

    public void ShowToast(string message, double anchorLeft, double anchorTop, double anchorWidth, int durationMs = 2200)
    {
        _label.Text = message;

        UpdateLayout();
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double toastWidth = DesiredSize.Width > 0 ? DesiredSize.Width : 240;
        double targetLeft = anchorLeft + (anchorWidth - toastWidth) / 2.0;
        double targetTop = anchorTop + 12;

        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - toastWidth - 12;
        double minLeft = SystemParameters.VirtualScreenLeft + 12;
        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = Math.Max(SystemParameters.VirtualScreenTop + 12, targetTop);

        if (!IsVisible)
            Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyToastWindowStyles(hwnd);

        // Smooth fade-in
        var fadeIn = new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(140))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut }
        };
        _pill.BeginAnimation(OpacityProperty, fadeIn);

        _hideTimer.Stop();
        _hideTimer.Interval = TimeSpan.FromMilliseconds(durationMs);
        _hideTimer.Start();
    }

    private void FadeOutAndHide()
    {
        var fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseIn }
        };
        fadeOut.Completed += (_, _) =>
        {
            if (_pill.Opacity <= 0.02)
                Hide();
        };
        _pill.BeginAnimation(OpacityProperty, fadeOut);
    }
}
