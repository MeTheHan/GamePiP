using System;
using System.Collections.Generic;
using System.Windows.Input;

namespace GamePiP;

public sealed class HotkeyBinding
{
    public uint Modifiers { get; set; }
    public uint VirtualKey { get; set; }

    public bool IsValid => VirtualKey != 0;

    public static HotkeyBinding DefaultLock => new()
    {
        Modifiers = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT,
        VirtualKey = 0x4C // L
    };

    public string ToDisplayString()
    {
        if (VirtualKey == 0) return "-";

        var parts = new List<string>(4);
        if ((Modifiers & NativeMethods.MOD_CONTROL) != 0) parts.Add("Ctrl");
        if ((Modifiers & NativeMethods.MOD_ALT) != 0) parts.Add("Alt");
        if ((Modifiers & NativeMethods.MOD_SHIFT) != 0) parts.Add("Shift");

        var key = KeyInterop.KeyFromVirtualKey((int)VirtualKey);
        parts.Add(FormatKeyName(key));
        return string.Join(" + ", parts);
    }

    public static bool IsAllowedStandaloneKey(Key key) => key switch
    {
        >= Key.F1 and <= Key.F12 => true,
        >= Key.NumPad0 and <= Key.NumPad9 => true,
        Key.Pause or Key.Insert or Key.Home or Key.End or Key.PageUp or Key.PageDown => true,
        Key.Scroll or Key.Multiply or Key.Add or Key.Subtract or Key.Divide or Key.Oem3 => true,
        _ => false
    };

    public static bool IsModifierKey(Key key) => key is
        Key.LeftCtrl or Key.RightCtrl or
        Key.LeftAlt or Key.RightAlt or
        Key.LeftShift or Key.RightShift or
        Key.LWin or Key.RWin or Key.System;

    private static string FormatKeyName(Key key) => key switch
    {
        >= Key.D0 and <= Key.D9 => ((int)(key - Key.D0)).ToString(),
        Key.Oem3 => "~",
        Key.OemMinus => "-",
        Key.OemPlus => "=",
        Key.OemOpenBrackets => "[",
        Key.OemCloseBrackets => "]",
        Key.OemComma => ",",
        Key.OemPeriod => ".",
        Key.OemQuestion => "/",
        Key.OemSemicolon => ";",
        Key.OemQuotes => "'",
        Key.OemPipe => "\\",
        Key.Space => "Space",
        Key.Back => "Backspace",
        _ => key.ToString()
    };
}
