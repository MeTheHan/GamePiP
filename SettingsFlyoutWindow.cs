using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace GamePiP;

/// <summary>
/// Rock-solid, animated floating Settings & Account Flyout.
/// Owned by MainWindow so the TopMost watchdog never buries it behind the video!
/// </summary>
public sealed class SettingsFlyoutWindow : Window
{
    private readonly Border _card;
    private readonly TranslateTransform _slideTransform;

    private readonly System.Windows.Controls.Button _tabGeneralBtn;
    private readonly System.Windows.Controls.Button _tabAccountBtn;
    private readonly StackPanel _generalPage;
    private readonly StackPanel _accountPage;

    private readonly Dictionary<OverlayCorner, System.Windows.Controls.Button> _cornerButtons = new();
    private readonly Dictionary<int, System.Windows.Controls.Button> _sizeButtons = new();
    private readonly Dictionary<int, System.Windows.Controls.Button> _marginButtons = new();

    private readonly Slider _opacitySlider;
    private readonly TextBlock _opacityText;
    private readonly Slider _volumeSlider;
    private readonly TextBlock _volumeText;
    private readonly System.Windows.Controls.CheckBox _videoOnlyToggle;
    private readonly System.Windows.Controls.CheckBox _autoSkipToggle;
    private readonly System.Windows.Controls.CheckBox _animationsToggle;
    private readonly System.Windows.Controls.CheckBox _startupToggle;

    private bool _suppressEvents;
    public DateTime LastClosedUtc { get; private set; } = DateTime.MinValue;

    public SettingsFlyoutWindow(
        Window owner,
        Action<OverlayCorner> onSnapCorner,
        Action<double, double> onSetSize,
        Action<int> onMarginChanged,
        Action<double> onOpacityChanged,
        Action<int> onVolumeChanged,
        Action<bool> onVideoOnlyChanged,
        Action<bool> onAutoSkipChanged,
        Action<bool> onAnimationsChanged,
        Action<bool> onStartupChanged,
        Action onOpenSignIn)
    {
        Owner = owner;
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = System.Windows.Media.Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        _slideTransform = new TranslateTransform(0, 0);

        var root = new StackPanel { Width = 326 };

        // --- Header + Tabs + Close ---
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabBar = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        _tabGeneralBtn = MakeTabButton("Ayarlar", () => SwitchTab(isGeneral: true));
        _tabAccountBtn = MakeTabButton("Hesap & Kısayollar", () => SwitchTab(isGeneral: false));
        tabBar.Children.Add(_tabGeneralBtn);
        tabBar.Children.Add(_tabAccountBtn);
        headerGrid.Children.Add(tabBar);

        var closeBtn = new System.Windows.Controls.Button
        {
            Style = (Style)System.Windows.Application.Current.FindResource("HudIconButton"),
            Content = "✕",
            FontSize = 11,
            ToolTip = "Kapat"
        };
        closeBtn.Click += (_, _) => CloseFlyout();
        Grid.SetColumn(closeBtn, 1);
        headerGrid.Children.Add(closeBtn);
        root.Children.Add(headerGrid);

        // ==================== PAGE 1: GENERAL SETTINGS ====================
        _generalPage = new StackPanel();

        // 1. Corners
        _generalPage.Children.Add(MakeSectionLabel("Köşe Konumu"));
        var cornerGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
        AddCornerBtn(cornerGrid, OverlayCorner.TopLeft, "Sol Üst", onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.TopRight, "Sağ Üst", onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.BottomLeft, "Sol Alt", onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.BottomRight, "Sağ Alt", onSnapCorner);
        _generalPage.Children.Add(cornerGrid);

        // 2. Sizes (16:9)
        _generalPage.Children.Add(MakeSectionLabel("Pencere Boyutu (16:9)"));
        var sizeGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
        AddSizeBtn(sizeGrid, 280, 158, "Mini", onSetSize);
        AddSizeBtn(sizeGrid, 360, 202, "Küçük", onSetSize);
        AddSizeBtn(sizeGrid, 480, 270, "Orta", onSetSize);
        AddSizeBtn(sizeGrid, 640, 360, "Büyük", onSetSize);
        _generalPage.Children.Add(sizeGrid);

        // 3. Screen Margin
        _generalPage.Children.Add(MakeSectionLabel("Köşe Boşluğu"));
        var marginGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 11) };
        AddMarginBtn(marginGrid, 0, "0 px", onMarginChanged);
        AddMarginBtn(marginGrid, 8, "8 px", onMarginChanged);
        AddMarginBtn(marginGrid, 16, "16 px", onMarginChanged);
        AddMarginBtn(marginGrid, 24, "24 px", onMarginChanged);
        _generalPage.Children.Add(marginGrid);

        // 4. Opacity Slider (initialize TextBlock BEFORE attaching event!)
        _opacityText = new TextBlock
        {
            Text = "100%",
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 11.5,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        _opacitySlider = new Slider
        {
            Minimum = 0.30,
            Maximum = 1.0,
            Value = 1.0,
            SmallChange = 0.05,
            LargeChange = 0.10,
            Style = (Style)System.Windows.Application.Current.FindResource("HudSlider")
        };
        _opacitySlider.ValueChanged += (_, e) =>
        {
            if (_suppressEvents) return;
            _opacityText.Text = $"{Math.Round(e.NewValue * 100)}%";
            onOpacityChanged(e.NewValue);
        };
        _generalPage.Children.Add(MakeSliderRow("Opaklık", _opacitySlider, _opacityText));

        // 5. Volume Slider
        _volumeText = new TextBlock
        {
            Text = "75%",
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 11.5,
            TextAlignment = TextAlignment.Right,
            VerticalAlignment = VerticalAlignment.Center
        };
        _volumeSlider = new Slider
        {
            Minimum = 0,
            Maximum = 100,
            Value = 75,
            SmallChange = 5,
            LargeChange = 10,
            IsSnapToTickEnabled = true,
            TickFrequency = 1,
            Style = (Style)System.Windows.Application.Current.FindResource("HudSlider")
        };
        _volumeSlider.ValueChanged += (_, e) =>
        {
            if (_suppressEvents) return;
            int vol = (int)Math.Round(e.NewValue);
            _volumeText.Text = $"{vol}%";
            onVolumeChanged(vol);
        };
        _generalPage.Children.Add(MakeSliderRow("Video Sesi", _volumeSlider, _volumeText));

        // Divider
        _generalPage.Children.Add(new Border
        {
            Height = 1,
            Background = BrushFromHex("#222A3D"),
            Margin = new Thickness(0, 6, 0, 8)
        });

        // 6. Sleek Toggle Switches
        _videoOnlyToggle = MakeToggle("Sadece Video Modu (temiz tam görünüm)", v => onVideoOnlyChanged(v));
        _autoSkipToggle = MakeToggle("YouTube Reklamlarını Otomatik Atla", v => onAutoSkipChanged(v));
        _animationsToggle = MakeToggle("Akıcı Köşe & Boyut Animasyonları", v => onAnimationsChanged(v));
        _startupToggle = MakeToggle("Windows Başlangıcında Çalıştır", v => onStartupChanged(v));

        _generalPage.Children.Add(_videoOnlyToggle);
        _generalPage.Children.Add(_autoSkipToggle);
        _generalPage.Children.Add(_animationsToggle);
        _generalPage.Children.Add(_startupToggle);

        root.Children.Add(_generalPage);

        // ==================== PAGE 2: ACCOUNT & HOTKEYS ====================
        _accountPage = new StackPanel { Visibility = Visibility.Collapsed };

        // Easy 1-Click Google/YouTube Sign-In Card
        var signInCard = new Border
        {
            Background = BrushFromHex("#171D2D"),
            BorderBrush = BrushFromHex("#2A344E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 9, 10, 10),
            Margin = new Thickness(0, 0, 0, 10)
        };
        var signInStack = new StackPanel();
        signInStack.Children.Add(new TextBlock
        {
            Text = "Kolay YouTube / Google Girişi",
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 3)
        });
        signInStack.Children.Add(new TextBlock
        {
            Text = "Küçük pencerede uğraşmadan geniş tarayıcı penceresinde giriş yapın; oturumunuz anında paylaşılır.",
            Foreground = BrushFromHex("#94A3B8"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        });
        var signInBtn = new System.Windows.Controls.Button
        {
            Content = "YouTube Hesabına Giriş Yap",
            Style = (Style)System.Windows.Application.Current.FindResource("HudPrimaryButton")
        };
        signInBtn.Click += (_, _) =>
        {
            CloseFlyout();
            onOpenSignIn();
        };
        signInStack.Children.Add(signInBtn);
        signInCard.Child = signInStack;
        _accountPage.Children.Add(signInCard);

        // Easy Unlock Reminder Card
        var unlockCard = new Border
        {
            Background = BrushFromHex("#141B29"),
            BorderBrush = BrushFromHex("#22C55E"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 10),
            Child = new TextBlock
            {
                Foreground = BrushFromHex("#E2E8F0"),
                FontSize = 11,
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 16,
                Text = "Kilidi Açmak İçin Kısayol Ezberlemene Gerek Yok:\n• Görev Çubuğundaki GamePiP ikonuna tıkla\n• Sağ alttaki Tepsi ikonuna tek tıkla\n• Veya GamePiP.exe'yi tekrar aç"
            }
        };
        _accountPage.Children.Add(unlockCard);

        // Hotkeys Table
        _accountPage.Children.Add(MakeSectionLabel("Oyun İçi Global Kısayollar"));
        var hkStack = new StackPanel();
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + L", "Kilitle / Kilidi Aç (Fare oyuna geçer)"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + H", "Gizle / Göster"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + 1 / 2 / 3 / 4", "Sol Üst / Sağ Üst / Sol Alt / Sağ Alt"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + Space", "Oynat / Duraklat"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + M", "Sesi Kapat / Aç"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + ↑ / ↓", "Opaklık ±10%"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + ← / →", "10sn Geri / İleri Sar"));
        _accountPage.Children.Add(hkStack);

        root.Children.Add(_accountPage);

        _card = new Border
        {
            Background = BrushFromHex("#10141F"),
            BorderBrush = BrushFromHex("#2D3750"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(12),
            Padding = new Thickness(13, 11, 13, 12),
            RenderTransform = _slideTransform,
            Opacity = 0,
            Child = root
        };

        Content = _card;
        SwitchTab(isGeneral: true);

        Deactivated += (_, _) =>
        {
            if (IsVisible)
                CloseFlyout();
        };
    }

    public void SyncState(AppSettings settings)
    {
        _suppressEvents = true;

        _opacitySlider.Value = Math.Clamp(settings.Opacity, 0.30, 1.0);
        _opacityText.Text = $"{Math.Round(_opacitySlider.Value * 100)}%";

        _volumeSlider.Value = Math.Clamp(settings.Volume, 0, 100);
        _volumeText.Text = $"{settings.Volume}%";

        _videoOnlyToggle.IsChecked = settings.VideoOnlyMode;
        _autoSkipToggle.IsChecked = settings.AutoSkipAds;
        _animationsToggle.IsChecked = settings.SmoothAnimations;
        _startupToggle.IsChecked = AppSettings.GetStartWithWindows();

        HighlightActivePills(settings);

        _suppressEvents = false;
    }

    private void HighlightActivePills(AppSettings settings)
    {
        var normalStyle = (Style)System.Windows.Application.Current.FindResource("HudPillButton");
        var activeStyle = (Style)System.Windows.Application.Current.FindResource("HudPillButtonActive");

        foreach (var kv in _cornerButtons)
            kv.Value.Style = kv.Key == settings.Corner ? activeStyle : normalStyle;

        int curW = (int)Math.Round(settings.VideoWidth);
        foreach (var kv in _sizeButtons)
            kv.Value.Style = Math.Abs(kv.Key - curW) <= 10 ? activeStyle : normalStyle;

        foreach (var kv in _marginButtons)
            kv.Value.Style = kv.Key == settings.ScreenMargin ? activeStyle : normalStyle;
    }

    public void ShowNear(Window anchor, AppSettings settings, bool openAccountTab = false)
    {
        SyncState(settings);
        SwitchTab(!openAccountTab);
        RepositionNear(anchor);

        _card.Opacity = 0;
        _slideTransform.Y = -8;

        Show();
        Activate();

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.EnforceTopMost(hwnd);

        // Smooth fade + slide entrance
        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        _card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        _slideTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
    }

    public void RepositionNear(Window anchor)
    {
        UpdateLayout();
        Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double w = DesiredSize.Width > 0 ? DesiredSize.Width : 354;
        double h = DesiredSize.Height > 0 ? DesiredSize.Height : 410;

        double targetLeft = anchor.Left + anchor.ActualWidth - w;
        double targetTop = anchor.Top + 38;

        double minLeft = SystemParameters.VirtualScreenLeft + 10;
        double maxLeft = SystemParameters.VirtualScreenLeft + SystemParameters.VirtualScreenWidth - w - 10;
        double minTop = SystemParameters.VirtualScreenTop + 10;
        double maxTop = SystemParameters.VirtualScreenTop + SystemParameters.VirtualScreenHeight - h - 10;

        Left = Math.Clamp(targetLeft, minLeft, Math.Max(minLeft, maxLeft));
        Top = targetTop > maxTop
            ? Math.Max(minTop, anchor.Top - h - 6)
            : Math.Max(minTop, targetTop);
    }

    public void CloseFlyout()
    {
        LastClosedUtc = DateTime.UtcNow;
        Hide();
    }

    private void SwitchTab(bool isGeneral)
    {
        _generalPage.Visibility = isGeneral ? Visibility.Visible : Visibility.Collapsed;
        _accountPage.Visibility = isGeneral ? Visibility.Collapsed : Visibility.Visible;

        var active = (Style)System.Windows.Application.Current.FindResource("HudPillButtonActive");
        var normal = (Style)System.Windows.Application.Current.FindResource("HudPillButton");
        _tabGeneralBtn.Style = isGeneral ? active : normal;
        _tabAccountBtn.Style = isGeneral ? normal : active;
    }

    private void AddCornerBtn(UniformGrid grid, OverlayCorner corner, string label, Action<OverlayCorner> onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = label,
            Height = 27,
            Margin = new Thickness(2, 0, 2, 0),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        btn.Click += (_, _) => onClick(corner);
        _cornerButtons[corner] = btn;
        grid.Children.Add(btn);
    }

    private void AddSizeBtn(UniformGrid grid, int w, int h, string label, Action<double, double> onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = label,
            ToolTip = $"{w} × {h}",
            Height = 27,
            Margin = new Thickness(2, 0, 2, 0),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        btn.Click += (_, _) => onClick(w, h);
        _sizeButtons[w] = btn;
        grid.Children.Add(btn);
    }

    private void AddMarginBtn(UniformGrid grid, int px, string label, Action<int> onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = label,
            Height = 26,
            Margin = new Thickness(2, 0, 2, 0),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        btn.Click += (_, _) => onClick(px);
        _marginButtons[px] = btn;
        grid.Children.Add(btn);
    }

    private static System.Windows.Controls.Button MakeTabButton(string label, Action onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = label,
            Height = 27,
            Padding = new Thickness(11, 2, 11, 2),
            Margin = new Thickness(0, 0, 6, 0)
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static TextBlock MakeSectionLabel(string text) => new()
    {
        Text = text,
        Foreground = BrushFromHex("#94A3B8"),
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
        FontSize = 11,
        Margin = new Thickness(2, 0, 0, 5)
    };

    private static Grid MakeSliderRow(string label, Slider slider, TextBlock valueText)
    {
        var g = new Grid { Margin = new Thickness(2, 2, 2, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

        var lbl = new TextBlock
        {
            Text = label,
            Foreground = BrushFromHex("#CBD5E1"),
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center
        };
        g.Children.Add(lbl);
        Grid.SetColumn(slider, 1);
        g.Children.Add(slider);
        Grid.SetColumn(valueText, 2);
        g.Children.Add(valueText);
        return g;
    }

    private System.Windows.Controls.CheckBox MakeToggle(string label, Action<bool> onChanged)
    {
        var cb = new System.Windows.Controls.CheckBox
        {
            Content = label,
            Style = (Style)System.Windows.Application.Current.FindResource("HudToggleSwitch"),
            Margin = new Thickness(2, 3, 2, 3)
        };
        cb.Checked += (_, _) => { if (!_suppressEvents) onChanged(true); };
        cb.Unchecked += (_, _) => { if (!_suppressEvents) onChanged(false); };
        return cb;
    }

    private static Grid MakeHotkeyRow(string keys, string desc)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var pill = new Border
        {
            Background = BrushFromHex("#1A2030"),
            BorderBrush = BrushFromHex("#2C3650"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(6, 2, 6, 2),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Child = new TextBlock
            {
                Text = keys,
                Foreground = BrushFromHex("#FB7185"),
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold
            }
        };
        g.Children.Add(pill);

        var text = new TextBlock
        {
            Text = desc,
            Foreground = BrushFromHex("#CBD5E1"),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        return g;
    }

    private static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
