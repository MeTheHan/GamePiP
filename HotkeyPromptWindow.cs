using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;

namespace GamePiP;

/// <summary>
/// Interactive dark-mode modal that asks the user to press their own preferred Lock / Unlock hotkey.
/// Validates Windows RegisterHotKey availability live before saving.
/// </summary>
public sealed class HotkeyPromptWindow : Window
{
    private readonly Func<HotkeyBinding, bool> _validateHotkey;
    private readonly TextBlock _keyDisplay;
    private readonly TextBlock _hintText;
    private readonly Border _keyBox;
    private readonly System.Windows.Controls.Button _confirmBtn;

    private HotkeyBinding _selected;

    public HotkeyBinding? ResultBinding { get; private set; }

    public HotkeyPromptWindow(
        Window owner,
        HotkeyBinding currentBinding,
        bool isLockingNow,
        Func<HotkeyBinding, bool> validateHotkey)
    {
        Owner = owner;
        _validateHotkey = validateHotkey;
        _selected = new HotkeyBinding
        {
            Modifiers = currentBinding.Modifiers,
            VirtualKey = currentBinding.VirtualKey
        };

        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new StackPanel { Width = 380 };

        // Header
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        headerGrid.Children.Add(new TextBlock
        {
            Text = Loc.T("hkprompt.title"),
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 14.5,
            VerticalAlignment = VerticalAlignment.Center
        });

        var closeBtn = new System.Windows.Controls.Button
        {
            Style = (Style)System.Windows.Application.Current.FindResource("HudIconButton"),
            Content = "✕",
            FontSize = 11
        };
        closeBtn.Click += (_, _) => { DialogResult = false; Close(); };
        Grid.SetColumn(closeBtn, 1);
        headerGrid.Children.Add(closeBtn);
        root.Children.Add(headerGrid);

        // Explanation
        root.Children.Add(new TextBlock
        {
            Text = Loc.T("hkprompt.desc"),
            Foreground = BrushFromHex("#94A3B8"),
            FontSize = 11.5,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 16.5,
            Margin = new Thickness(0, 0, 0, 12)
        });

        // Live Keycap Recorder Box
        _keyDisplay = new TextBlock
        {
            Text = _selected.ToDisplayString(),
            Foreground = BrushFromHex("#FFFFFF"),
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 20,
            FontWeight = FontWeights.Bold,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };

        _keyBox = new Border
        {
            Height = 64,
            Background = BrushFromHex("#161B2A"),
            BorderBrush = BrushFromHex("#E11D48"),
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10),
            Margin = new Thickness(0, 0, 0, 8),
            Child = _keyDisplay
        };
        root.Children.Add(_keyBox);

        // Status / Hint line
        _hintText = new TextBlock
        {
            Text = Loc.T("hkprompt.press"),
            Foreground = BrushFromHex("#38BDF8"),
            FontSize = 11,
            HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
            TextAlignment = TextAlignment.Center,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 12)
        };
        root.Children.Add(_hintText);

        // Quick-pick preset chips
        root.Children.Add(new TextBlock
        {
            Text = Loc.T("hkprompt.presets"),
            Foreground = BrushFromHex("#64748B"),
            FontSize = 10.5,
            Margin = new Thickness(2, 0, 0, 5)
        });

        var presetGrid = new System.Windows.Controls.Primitives.UniformGrid
        {
            Columns = 4,
            Rows = 1,
            Margin = new Thickness(0, 0, 0, 14)
        };
        presetGrid.Children.Add(MakePresetBtn("F8", 0, (uint)KeyInterop.VirtualKeyFromKey(Key.F8)));
        presetGrid.Children.Add(MakePresetBtn("F9", 0, (uint)KeyInterop.VirtualKeyFromKey(Key.F9)));
        presetGrid.Children.Add(MakePresetBtn("Alt + L", NativeMethods.MOD_ALT, 0x4C));
        presetGrid.Children.Add(MakePresetBtn("Ctrl+Alt+L", NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, 0x4C));
        root.Children.Add(presetGrid);

        // Action buttons
        var actionGrid = new Grid();
        actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
        actionGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.6, GridUnitType.Star) });

        var cancelBtn = new System.Windows.Controls.Button
        {
            Content = Loc.T("hkprompt.cancel"),
            Height = 34,
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        cancelBtn.Click += (_, _) => { DialogResult = false; Close(); };
        actionGrid.Children.Add(cancelBtn);

        _confirmBtn = new System.Windows.Controls.Button
        {
            Content = isLockingNow ? Loc.T("hkprompt.save_and_lock") : Loc.T("hkprompt.save"),
            Height = 34,
            Style = (Style)System.Windows.Application.Current.FindResource("HudPrimaryButton")
        };
        _confirmBtn.Click += (_, _) => ConfirmSelection();
        Grid.SetColumn(_confirmBtn, 2);
        actionGrid.Children.Add(_confirmBtn);
        root.Children.Add(actionGrid);

        Content = new Border
        {
            Background = BrushFromHex("#0F131E"),
            BorderBrush = BrushFromHex("#2E3852"),
            BorderThickness = new Thickness(1.2),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(18, 16, 18, 16),
            Child = root
        };

        PreviewKeyDown += HotkeyPromptWindow_PreviewKeyDown;
    }

    private void HotkeyPromptWindow_PreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        e.Handled = true;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            DialogResult = false;
            Close();
            return;
        }

        if (HotkeyBinding.IsModifierKey(key))
            return;

        uint mods = 0;
        var km = Keyboard.Modifiers;
        if ((km & ModifierKeys.Control) != 0) mods |= NativeMethods.MOD_CONTROL;
        if ((km & ModifierKeys.Alt) != 0) mods |= NativeMethods.MOD_ALT;
        if ((km & ModifierKeys.Shift) != 0) mods |= NativeMethods.MOD_SHIFT;

        if (mods == 0 && !HotkeyBinding.IsAllowedStandaloneKey(key))
        {
            _keyBox.BorderBrush = BrushFromHex("#F59E0B");
            _hintText.Foreground = BrushFromHex("#FBBF24");
            _hintText.Text = Loc.T("hkprompt.invalid_bare");
            return;
        }

        int vk = KeyInterop.VirtualKeyFromKey(key);
        if (vk == 0) return;

        TrySelect(new HotkeyBinding { Modifiers = mods, VirtualKey = (uint)vk });
    }

    private void TrySelect(HotkeyBinding candidate)
    {
        _selected = candidate;
        _keyDisplay.Text = candidate.ToDisplayString();

        if (_validateHotkey(candidate))
        {
            _keyBox.BorderBrush = BrushFromHex("#22C55E");
            _hintText.Foreground = BrushFromHex("#4ADE80");
            _hintText.Text = Loc.T("hkprompt.ready");
            _confirmBtn.IsEnabled = true;
        }
        else
        {
            _keyBox.BorderBrush = BrushFromHex("#EF4444");
            _hintText.Foreground = BrushFromHex("#F87171");
            _hintText.Text = Loc.T("hkprompt.conflict");
            _confirmBtn.IsEnabled = false;
        }
    }

    private void ConfirmSelection()
    {
        if (!_selected.IsValid || !_validateHotkey(_selected))
        {
            _keyBox.BorderBrush = BrushFromHex("#EF4444");
            _hintText.Foreground = BrushFromHex("#F87171");
            _hintText.Text = Loc.T("hkprompt.conflict");
            return;
        }

        ResultBinding = _selected;
        DialogResult = true;
        Close();
    }

    private System.Windows.Controls.Button MakePresetBtn(string label, uint mods, uint vk)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = label,
            Height = 26,
            Margin = new Thickness(2, 0, 2, 0),
            Focusable = false,
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        btn.Click += (_, _) => TrySelect(new HotkeyBinding { Modifiers = mods, VirtualKey = vk });
        return btn;
    }

    private static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
