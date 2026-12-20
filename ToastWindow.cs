using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace GamePiP;

/// <summary>
/// Non-intrusive, click-through, smoothly animated HUD toast (fade + slide) floating above games and WebView2.
/// </summary>
public sealed class ToastWindow : Window
{
    private readonly TextBlock _label;
    private readonly Border _pill;
    private readonly TranslateTransform _slide;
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

        _slide = new TranslateTransform(0, 0);

        _label = new TextBlock
        {
            Foreground = new SolidColorBrush(System.Windows.Media.Color.FromRgb(248, 250, 252)),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };

        _pill = new Border
        {
            Background = new SolidColorBrush(System.Windows.Media.Color.FromArgb(238, 15, 20, 34)),
            BorderBrush = new SolidColorBrush(System.Windows.Media.Color.FromArgb(220, 225, 29, 72)),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(9),
            Padding = new Thickness(13, 7, 13, 7),
            Margin = new Thickness(0, 8, 0, 8),
            Opacity = 0,
            RenderTransform = _slide,
            Child = _label
        };

        Content = _pill;

        _hideTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(2000)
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

    public void ShowToast(string message, double anchorLeft, double anchorTop, double anchorWidth, int durationMs = 2000)
    {
        _label.Text = message;

        // Measure the inner Border (NEVER call Measure() on a Window before its HWND exists!)
        _pill.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double toastWidth = _pill.DesiredSize.Width > 0 ? _pill.DesiredSize.Width : 240;
        double targetLeft = anchorLeft + (anchorWidth - toastWidth) / 2.0;
        double targetTop = anchorTop + 6;

        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - toastWidth - 12;
        double minLeft = SystemParameters.VirtualScreenLeft + 12;
        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = Math.Max(SystemParameters.VirtualScreenTop + 8, targetTop);

        if (!IsVisible)
            Show();

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.ApplyToastWindowStyles(hwnd);

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        _pill.BeginAnimation(OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        _slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-6, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });

        _hideTimer.Stop();
        _hideTimer.Interval = TimeSpan.FromMilliseconds(durationMs);
        _hideTimer.Start();
    }

    private void FadeOutAndHide()
    {
        var ease = new CubicEase { EasingMode = EasingMode.EaseIn };
        var fadeOut = new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease };
        fadeOut.Completed += (_, _) =>
        {
            if (_pill.Opacity <= 0.02)
                Hide();
        };
        _pill.BeginAnimation(OpacityProperty, fadeOut);
        _slide.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(0, -5, TimeSpan.FromMilliseconds(200)) { EasingFunction = ease });
    }
}
