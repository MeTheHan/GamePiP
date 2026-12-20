using System;
using System.Runtime.InteropServices;

namespace GamePiP;

internal static class NativeMethods
{
    public const int GWL_EXSTYLE = -20;

    public const int WS_EX_TRANSPARENT = 0x00000020;
    public const int WS_EX_TOOLWINDOW = 0x00000080;
    public const int WS_EX_TOPMOST = 0x00000008;
    public const int WS_EX_LAYERED = 0x00080000;
    public const int WS_EX_NOACTIVATE = 0x08000000;

    public const uint LWA_ALPHA = 0x00000002;

    public static readonly IntPtr HWND_TOPMOST = new(-1);

    public const uint SWP_NOSIZE = 0x0001;
    public const uint SWP_NOMOVE = 0x0002;
    public const uint SWP_NOACTIVATE = 0x0010;
    public const uint SWP_FRAMECHANGED = 0x0020;
    public const uint SWP_NOSENDCHANGING = 0x0400;

    public const int WM_HOTKEY = 0x0312;

    public const uint MOD_ALT = 0x0001;
    public const uint MOD_CONTROL = 0x0002;
    public const uint MOD_NOREPEAT = 0x4000;

    public const int DWMWA_WINDOW_CORNER_PREFERENCE = 33;
    public const int DWMWCP_ROUND = 2;

    [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
    private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
    private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
    private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetLayeredWindowAttributes(IntPtr hwnd, uint crKey, byte bAlpha, uint dwFlags);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool SetWindowPos(
        IntPtr hWnd,
        IntPtr hWndInsertAfter,
        int X,
        int Y,
        int cx,
        int cy,
        uint uFlags);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    public static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

    [DllImport("user32.dll", SetLastError = true)]
    public static extern bool DestroyIcon(IntPtr hIcon);

    public static long GetExStyle(IntPtr hWnd)
    {
        return IntPtr.Size == 8
            ? GetWindowLongPtr64(hWnd, GWL_EXSTYLE).ToInt64()
            : GetWindowLong32(hWnd, GWL_EXSTYLE);
    }

    public static void SetExStyle(IntPtr hWnd, long style)
    {
        if (IntPtr.Size == 8)
            SetWindowLongPtr64(hWnd, GWL_EXSTYLE, new IntPtr(style));
        else
            SetWindowLong32(hWnd, GWL_EXSTYLE, unchecked((int)style));
    }

    /// <summary>
    /// Applies Win32 overlay styles smartly:
    /// - Keeps window on Taskbar (no WS_EX_TOOLWINDOW) so user can always click Taskbar to unlock even if hotkeys are forgotten.
    /// - When locked: WS_EX_TRANSPARENT routes 100% of mouse events directly to the game underneath (untouchable!).
    /// - Only enables WS_EX_LAYERED when actually needed (locked or opacity < 100%) so DirectComposition stays silky-smooth!
    /// </summary>
    public static void ApplyOverlayWindowStyles(IntPtr hwnd, bool clickThrough, double opacity)
    {
        if (hwnd == IntPtr.Zero) return;

        bool needsLayered = clickThrough || opacity < 0.995;
        long exStyle = GetExStyle(hwnd);
        long newStyle = exStyle | WS_EX_TOPMOST;

        // Keep taskbar button visible so user is never trapped in Lock mode
        newStyle &= ~WS_EX_TOOLWINDOW;
        newStyle &= ~WS_EX_NOACTIVATE;

        if (clickThrough)
            newStyle |= WS_EX_TRANSPARENT;
        else
            newStyle &= ~WS_EX_TRANSPARENT;

        if (needsLayered)
            newStyle |= WS_EX_LAYERED;
        else
            newStyle &= ~WS_EX_LAYERED;

        if (newStyle != exStyle)
        {
            SetExStyle(hwnd, newStyle);
            SetWindowPos(
                hwnd,
                HWND_TOPMOST,
                0, 0, 0, 0,
                SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_FRAMECHANGED);
        }

        if (needsLayered)
        {
            byte alpha = (byte)Math.Clamp(Math.Round(opacity * 255.0), 40, 255);
            SetLayeredWindowAttributes(hwnd, 0, alpha, LWA_ALPHA);
        }
    }

    /// <summary>
    /// Fast path for opacity slider: updates alpha with a single syscall and zero frame rebuilds.
    /// </summary>
    public static void UpdateOpacityFast(IntPtr hwnd, bool clickThrough, double opacity)
    {
        if (hwnd == IntPtr.Zero) return;

        bool needsLayered = clickThrough || opacity < 0.995;
        long exStyle = GetExStyle(hwnd);
        bool isLayered = (exStyle & WS_EX_LAYERED) != 0;

        if (needsLayered && !isLayered)
        {
            SetExStyle(hwnd, exStyle | WS_EX_LAYERED);
        }
        else if (!needsLayered && isLayered)
        {
            SetExStyle(hwnd, exStyle & ~WS_EX_LAYERED);
            return;
        }

        if (needsLayered)
        {
            byte alpha = (byte)Math.Clamp(Math.Round(opacity * 255.0), 40, 255);
            SetLayeredWindowAttributes(hwnd, 0, alpha, LWA_ALPHA);
        }
    }

    public static void ApplyToastWindowStyles(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;

        long exStyle = GetExStyle(hwnd);
        exStyle |= WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_TOPMOST;
        SetExStyle(hwnd, exStyle);

        SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOSENDCHANGING);
    }

    public static void EnforceTopMost(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;

        SetWindowPos(
            hwnd,
            HWND_TOPMOST,
            0, 0, 0, 0,
            SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE | SWP_NOSENDCHANGING);
    }

    public static void EnableRoundedCorners(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero) return;
        try
        {
            int preference = DWMWCP_ROUND;
            DwmSetWindowAttribute(hwnd, DWMWA_WINDOW_CORNER_PREFERENCE, ref preference, sizeof(int));
        }
        catch
        {
            // Ignored on Windows 10
        }
    }
}
