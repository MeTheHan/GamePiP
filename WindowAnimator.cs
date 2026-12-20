using System;
using System.Diagnostics;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace GamePiP;

/// <summary>
/// Vsync-locked atomic Win32 window glide animator (60/120/144fps buttery-smooth corner snaps & resizes).
/// Moves and resizes in a single SetWindowPos call per frame so there is zero diagonal stair-stepping or jitter.
/// </summary>
internal sealed class WindowAnimator
{
    private readonly Window _window;
    private readonly Stopwatch _stopwatch = new();
    private bool _isAnimating;

    private double _fromX, _fromY, _fromW, _fromH;
    private double _toX, _toY, _toW, _toH;
    private double _durationMs;
    private Action? _onCompleted;

    public WindowAnimator(Window window)
    {
        _window = window;
    }

    public bool IsAnimating => _isAnimating;

    public void Cancel()
    {
        if (!_isAnimating) return;
        _isAnimating = false;
        CompositionTarget.Rendering -= OnRenderFrame;
        _stopwatch.Stop();
        _onCompleted = null;
    }

    public void GlideTo(double targetLeft, double targetTop, double targetWidth, double targetHeight, double durationMs = 230, Action? onCompleted = null)
    {
        Cancel();

        var hwnd = new WindowInteropHelper(_window).Handle;
        if (hwnd == IntPtr.Zero || durationMs <= 0)
        {
            ApplyImmediate(targetLeft, targetTop, targetWidth, targetHeight);
            onCompleted?.Invoke();
            return;
        }

        _fromX = _window.Left;
        _fromY = _window.Top;
        _fromW = _window.ActualWidth > 0 ? _window.ActualWidth : _window.Width;
        _fromH = _window.ActualHeight > 0 ? _window.ActualHeight : _window.Height;

        _toX = targetLeft;
        _toY = targetTop;
        _toW = targetWidth;
        _toH = targetHeight;

        // Skip animation if delta is negligible
        if (Math.Abs(_toX - _fromX) < 1.5 &&
            Math.Abs(_toY - _fromY) < 1.5 &&
            Math.Abs(_toW - _fromW) < 1.5 &&
            Math.Abs(_toH - _fromH) < 1.5)
        {
            ApplyImmediate(targetLeft, targetTop, targetWidth, targetHeight);
            onCompleted?.Invoke();
            return;
        }

        _durationMs = durationMs;
        _onCompleted = onCompleted;
        _isAnimating = true;
        _stopwatch.Restart();
        CompositionTarget.Rendering += OnRenderFrame;
    }

    private void OnRenderFrame(object? sender, EventArgs e)
    {
        if (!_isAnimating) return;

        double t = Math.Clamp(_stopwatch.Elapsed.TotalMilliseconds / _durationMs, 0.0, 1.0);
        // Smooth Quintic Ease-Out (Apple-like deceleration)
        double inv = 1.0 - t;
        double ease = 1.0 - (inv * inv * inv * inv * inv);

        double x = _fromX + (_toX - _fromX) * ease;
        double y = _fromY + (_toY - _fromY) * ease;
        double w = _fromW + (_toW - _fromW) * ease;
        double h = _fromH + (_toH - _fromH) * ease;

        SetAtomicBounds(x, y, w, h);

        if (t >= 1.0)
        {
            var done = _onCompleted;
            Cancel();
            ApplyImmediate(_toX, _toY, _toW, _toH);
            done?.Invoke();
        }
    }

    private void SetAtomicBounds(double dipX, double dipY, double dipW, double dipH)
    {
        var hwnd = new WindowInteropHelper(_window).Handle;
        if (hwnd == IntPtr.Zero) return;

        double scaleX = 1.0;
        double scaleY = 1.0;
        var src = PresentationSource.FromVisual(_window);
        if (src?.CompositionTarget != null)
        {
            scaleX = src.CompositionTarget.TransformToDevice.M11;
            scaleY = src.CompositionTarget.TransformToDevice.M22;
        }

        int px = (int)Math.Round(dipX * scaleX);
        int py = (int)Math.Round(dipY * scaleY);
        int pw = Math.Max(100, (int)Math.Round(dipW * scaleX));
        int ph = Math.Max(80, (int)Math.Round(dipH * scaleY));

        NativeMethods.SetWindowPos(
            hwnd,
            NativeMethods.HWND_TOPMOST,
            px, py, pw, ph,
            NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOZORDER);
    }

    private void ApplyImmediate(double x, double y, double w, double h)
    {
        _window.Left = x;
        _window.Top = y;
        _window.Width = w;
        _window.Height = h;
    }
}
