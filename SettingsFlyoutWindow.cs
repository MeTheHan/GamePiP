using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;

namespace GamePiP;

/// <summary>
/// Lightweight floating flyout for Corners, Size, Opacity, Pure Video, and Hotkeys.
/// Floating in its own window keeps WebView2 from resizing or stuttering when opened!
/// </summary>
public sealed class SettingsFlyoutWindow : Window
{
    private readonly Slider _opacitySlider;
    private readonly TextBlock _opacityText;
    private readonly System.Windows.Controls.CheckBox _videoOnlyCheck;
    private bool _suppressEvents;

    public SettingsFlyoutWindow(
        Action<OverlayCorner> onSnapCorner,
        Action<double, double> onSetSize,
        Action<double> onOpacityChanged,
        Action<bool> onVideoOnlyChanged)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        var root = new StackPanel { Width = 310 };

        // Header
        root.Children.Add(new TextBlock
        {
            Text = "Hızlı Ayarlar",
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 12.5,
            Margin = new Thickness(0, 0, 0, 8)
        });

        // Row 1: Corners
        var cornerRow = new Grid { Margin = new Thickness(0, 0, 0, 7) };
        cornerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        cornerRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        cornerRow.Children.Add(MakeLabel("Köşe"));
        var cornerButtons = new UniformGridPanel(4);
        cornerButtons.Add(MakePillButton("Sol Üst", () => onSnapCorner(OverlayCorner.TopLeft)));
        cornerButtons.Add(MakePillButton("Sağ Üst", () => onSnapCorner(OverlayCorner.TopRight)));
        cornerButtons.Add(MakePillButton("Sol Alt", () => onSnapCorner(OverlayCorner.BottomLeft)));
        cornerButtons.Add(MakePillButton("Sağ Alt", () => onSnapCorner(OverlayCorner.BottomRight)));
        Grid.SetColumn(cornerButtons, 1);
        cornerRow.Children.Add(cornerButtons);
        root.Children.Add(cornerRow);

        // Row 2: Sizes
        var sizeRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        sizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        sizeRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        sizeRow.Children.Add(MakeLabel("Boyut"));
        var sizeButtons = new UniformGridPanel(3);
        sizeButtons.Add(MakePillButton("Küçük", () => onSetSize(320, 180)));
        sizeButtons.Add(MakePillButton("Orta", () => onSetSize(480, 270)));
        sizeButtons.Add(MakePillButton("Büyük", () => onSetSize(640, 360)));
        Grid.SetColumn(sizeButtons, 1);
        sizeRow.Children.Add(sizeButtons);
        root.Children.Add(sizeRow);

        // Row 3: Opacity slider
        var opRow = new Grid { Margin = new Thickness(0, 0, 0, 8) };
        opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });
        opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        opRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
        opRow.Children.Add(MakeLabel("Opaklık"));

        _opacitySlider = new Slider
        {
            Minimum = 0.30,
            Maximum = 1.0,
            Value = 1.0,
            SmallChange = 0.05,
            LargeChange = 0.10,
            VerticalAlignment = VerticalAlignment.Center
        };
        _opacitySlider.ValueChanged += (_, e) =>
        {
            if (_suppressEvents) return;
            _opacityText.Text = $"{Math.Round(e.NewValue * 100)}%";
            onOpacityChanged(e.NewValue);
        };
        Grid.SetColumn(_opacitySlider, 1);
        opRow.Children.Add(_opacitySlider);

        _opacityText = new TextBlock
        {
            Text = "100%",
            Foreground = BrushFromHex("#E2E8F0"),
            FontSize = 11.5,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        Grid.SetColumn(_opacityText, 2);
        opRow.Children.Add(_opacityText);
        root.Children.Add(opRow);

        // Row 4: Pure Video Mode toggle
        _videoOnlyCheck = new System.Windows.Controls.CheckBox
        {
            Content = "Sadece Video Modu (yorum & kenar çubuğunu gizle)",
            Foreground = BrushFromHex("#E2E8F0"),
            FontSize = 11.5,
            IsChecked = true,
            Margin = new Thickness(0, 0, 0, 10)
        };
        _videoOnlyCheck.Checked += (_, _) => { if (!_suppressEvents) onVideoOnlyChanged(true); };
        _videoOnlyCheck.Unchecked += (_, _) => { if (!_suppressEvents) onVideoOnlyChanged(false); };
        root.Children.Add(_videoOnlyCheck);

        // Divider
        root.Children.Add(new Border
        {
            Height = 1,
            Background = BrushFromHex("#242C3F"),
            Margin = new Thickness(0, 0, 0, 8)
        });

        // Easy Unlock Reminder (no hotkey memorization needed!)
        var unlockBox = new Border
        {
            Background = BrushFromHex("#182032"),
            BorderBrush = BrushFromHex("#2A354F"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(7),
            Padding = new Thickness(9, 7, 9, 7),
            Margin = new Thickness(0, 0, 0, 8),
            Child = new TextBlock
            {
                Foreground = BrushFromHex("#CBD5E1"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 15.5,
                Text = "Kilidi Açma Yolları (Kısayol ezberlemeye gerek yok):\n• Görev Çubuğundaki GamePiP ikonuna tıkla\n• Sağ alttaki Tepsi ikonuna tek tıkla\n• Veya oyun içinden Ctrl+Alt+L tuşla"
            }
        };
        root.Children.Add(unlockBox);

        // Compact Hotkeys Cheat-Sheet
        root.Children.Add(new TextBlock
        {
            Foreground = BrushFromHex("#94A3B8"),
            FontSize = 10.5,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 15,
            Text = "Kısayollar: Ctrl+Alt+L (Kilit) • H (Gizle) • 1-4 (Köşe) • Space (Oynat) • M (Sessiz) • ↑/↓ (Opaklık) • ←/→ (±10sn)"
        });

        Content = new Border
        {
            Background = BrushFromHex("#121622"),
            BorderBrush = BrushFromHex("#2E374E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(10),
            Padding = new Thickness(12, 11, 12, 11),
            Child = root
        };

        Deactivated += (_, _) => Hide();
    }

    public void SyncState(double opacity, bool videoOnly)
    {
        _suppressEvents = true;
        _opacitySlider.Value = Math.Clamp(opacity, 0.30, 1.0);
        _opacityText.Text = $"{Math.Round(_opacitySlider.Value * 100)}%";
        _videoOnlyCheck.IsChecked = videoOnly;
        _suppressEvents = false;
    }

    public void ShowNear(Window anchor)
    {
        UpdateLayout();
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double w = DesiredSize.Width > 0 ? DesiredSize.Width : 336;
        double h = DesiredSize.Height > 0 ? DesiredSize.Height : 290;

        double targetLeft = anchor.Left + anchor.ActualWidth - w;
        double targetTop = anchor.Top + 38;

        double minLeft = SystemParameters.VirtualScreenLeft + 10;
        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - w - 10;
        double maxTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - h - 10;

        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = targetTop > maxTop ? Math.Max(SystemParameters.VirtualScreenTop + 10, anchor.Top - h - 6) : targetTop;

        Show();
        Activate();
        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.EnforceTopMost(hwnd);
    }

    private static TextBlock MakeLabel(string text) => new()
    {
        Text = text,
        Foreground = BrushFromHex("#94A3B8"),
        FontSize = 11.5,
        VerticalAlignment = VerticalAlignment.Center
    };

    private static System.Windows.Controls.Button MakePillButton(string text, Action onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = text,
            FontSize = 11,
            Height = 25,
            Margin = new Thickness(2, 0, 2, 0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;

    private sealed class UniformGridPanel : System.Windows.Controls.Primitives.UniformGrid
    {
        public UniformGridPanel(int columns)
        {
            Columns = columns;
            Rows = 1;
        }

        public void Add(UIElement element) => Children.Add(element);
    }
}
