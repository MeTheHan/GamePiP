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
/// Crash-safe, smoothly animated floating Settings, Language (EN/TR), Account & Hotkeys Flyout.
/// Measures only the inner Border (_card) — never calls Window.Measure() before HWND creation!
/// </summary>
public sealed class SettingsFlyoutWindow : Window
{
    private readonly Border _card;
    private readonly TranslateTransform _slideTransform;

    private readonly System.Windows.Controls.Button _tabGeneralBtn;
    private readonly System.Windows.Controls.Button _tabAccountBtn;
    private readonly System.Windows.Controls.Button _langEnBtn;
    private readonly System.Windows.Controls.Button _langTrBtn;
    private readonly System.Windows.Controls.Button _closeBtn;

    private readonly StackPanel _generalPage;
    private readonly StackPanel _accountPage;

    // Labels updated dynamically on live EN/TR language switch
    private readonly TextBlock _lblLockKeyLabel;
    private readonly TextBlock _lblLockKeyBadge;
    private readonly System.Windows.Controls.Button _changeLockKeyBtn;
    private readonly TextBlock _lblCornerSection;
    private readonly TextBlock _lblSizeSection;
    private readonly TextBlock _lblMarginSection;
    private readonly TextBlock _lblOpacity;
    private readonly TextBlock _lblVolume;
    private readonly TextBlock _lblSignInTitle;
    private readonly TextBlock _lblSignInDesc;
    private readonly System.Windows.Controls.Button _signInBtn;
    private readonly TextBlock _lblUnlockNote;
    private readonly TextBlock _lblHotkeysSection;
    private readonly TextBlock _hkLockKeyPillText;
    private readonly List<(TextBlock desc, string key)> _hotkeyDescLabels = new();
    private string _currentLockKeyText = "Ctrl + Alt + L";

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
    private bool _isGeneralTab = true;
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
        Action<string> onLanguageChanged,
        Action onChangeLockHotkey,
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

        var root = new StackPanel { Width = 336 };

        // --- Header: Tabs + EN/TR Switcher + Close ---
        var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 10) };
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var tabBar = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        _tabGeneralBtn = MakeTabButton(Loc.T("settings.tab.general"), () => SwitchTab(isGeneral: true));
        _tabAccountBtn = MakeTabButton(Loc.T("settings.tab.account"), () => SwitchTab(isGeneral: false));
        tabBar.Children.Add(_tabGeneralBtn);
        tabBar.Children.Add(_tabAccountBtn);
        headerGrid.Children.Add(tabBar);

        var rightHeader = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

        // Compact EN | TR language switcher pill
        var langContainer = new Border
        {
            Background = BrushFromHex("#181E2E"),
            BorderBrush = BrushFromHex("#2A334A"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(2),
            Margin = new Thickness(0, 0, 5, 0)
        };
        var langStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
        _langEnBtn = MakeLangBtn("EN", () => onLanguageChanged("en"));
        _langTrBtn = MakeLangBtn("TR", () => onLanguageChanged("tr"));
        langStack.Children.Add(_langEnBtn);
        langStack.Children.Add(_langTrBtn);
        langContainer.Child = langStack;
        rightHeader.Children.Add(langContainer);

        _closeBtn = new System.Windows.Controls.Button
        {
            Style = (Style)System.Windows.Application.Current.FindResource("HudIconButton"),
            Content = "✕",
            FontSize = 11,
            ToolTip = Loc.T("settings.close.tip")
        };
        _closeBtn.Click += (_, _) => CloseFlyout();
        rightHeader.Children.Add(_closeBtn);

        Grid.SetColumn(rightHeader, 1);
        headerGrid.Children.Add(rightHeader);
        root.Children.Add(headerGrid);

        // ==================== PAGE 1: GENERAL SETTINGS ====================
        _generalPage = new StackPanel();

        // Custom Lock Hotkey Quick Card
        var lockKeyCard = new Border
        {
            Background = BrushFromHex("#171D2E"),
            BorderBrush = BrushFromHex("#2E3852"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(9, 7, 9, 7),
            Margin = new Thickness(0, 0, 0, 10)
        };
        var lockKeyGrid = new Grid();
        lockKeyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        lockKeyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        lockKeyGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        _lblLockKeyLabel = new TextBlock
        {
            Text = Loc.T("settings.lockkey.label"),
            Foreground = BrushFromHex("#CBD5E1"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 11.5,
            VerticalAlignment = VerticalAlignment.Center
        };
        lockKeyGrid.Children.Add(_lblLockKeyLabel);

        _lblLockKeyBadge = new TextBlock
        {
            Text = _currentLockKeyText,
            Foreground = BrushFromHex("#FB7185"),
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 11.5,
            FontWeight = FontWeights.Bold
        };
        var badgeBorder = new Border
        {
            Background = BrushFromHex("#0D111A"),
            BorderBrush = BrushFromHex("#E11D48"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(7, 2, 7, 2),
            Margin = new Thickness(0, 0, 6, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = _lblLockKeyBadge
        };
        Grid.SetColumn(badgeBorder, 1);
        lockKeyGrid.Children.Add(badgeBorder);

        _changeLockKeyBtn = new System.Windows.Controls.Button
        {
            Content = Loc.T("settings.lockkey.change"),
            Height = 24,
            Padding = new Thickness(8, 1, 8, 1),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPillButton")
        };
        _changeLockKeyBtn.Click += (_, _) =>
        {
            CloseFlyout();
            onChangeLockHotkey();
        };
        Grid.SetColumn(_changeLockKeyBtn, 2);
        lockKeyGrid.Children.Add(_changeLockKeyBtn);
        lockKeyCard.Child = lockKeyGrid;
        _generalPage.Children.Add(lockKeyCard);

        _lblCornerSection = MakeSectionLabel(Loc.T("settings.section.corner"));
        _generalPage.Children.Add(_lblCornerSection);
        var cornerGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
        AddCornerBtn(cornerGrid, OverlayCorner.TopLeft, Loc.T("settings.corner.tl"), onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.TopRight, Loc.T("settings.corner.tr"), onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.BottomLeft, Loc.T("settings.corner.bl"), onSnapCorner);
        AddCornerBtn(cornerGrid, OverlayCorner.BottomRight, Loc.T("settings.corner.br"), onSnapCorner);
        _generalPage.Children.Add(cornerGrid);

        _lblSizeSection = MakeSectionLabel(Loc.T("settings.section.size"));
        _generalPage.Children.Add(_lblSizeSection);
        var sizeGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 10) };
        AddSizeBtn(sizeGrid, 280, 158, Loc.T("settings.size.xs"), onSetSize);
        AddSizeBtn(sizeGrid, 360, 202, Loc.T("settings.size.s"), onSetSize);
        AddSizeBtn(sizeGrid, 480, 270, Loc.T("settings.size.m"), onSetSize);
        AddSizeBtn(sizeGrid, 640, 360, Loc.T("settings.size.l"), onSetSize);
        _generalPage.Children.Add(sizeGrid);

        _lblMarginSection = MakeSectionLabel(Loc.T("settings.section.margin"));
        _generalPage.Children.Add(_lblMarginSection);
        var marginGrid = new UniformGrid { Columns = 4, Rows = 1, Margin = new Thickness(0, 0, 0, 11) };
        AddMarginBtn(marginGrid, 0, "0 px", onMarginChanged);
        AddMarginBtn(marginGrid, 8, "8 px", onMarginChanged);
        AddMarginBtn(marginGrid, 16, "16 px", onMarginChanged);
        AddMarginBtn(marginGrid, 24, "24 px", onMarginChanged);
        _generalPage.Children.Add(marginGrid);

        // Opacity Slider
        _opacityText = MakeValueText("100%");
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
        _lblOpacity = MakeSliderLabel(Loc.T("settings.slider.opacity"));
        _generalPage.Children.Add(MakeSliderRow(_lblOpacity, _opacitySlider, _opacityText));

        // Volume Slider
        _volumeText = MakeValueText("75%");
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
        _lblVolume = MakeSliderLabel(Loc.T("settings.slider.volume"));
        _generalPage.Children.Add(MakeSliderRow(_lblVolume, _volumeSlider, _volumeText));

        _generalPage.Children.Add(new Border
        {
            Height = 1,
            Background = BrushFromHex("#222A3D"),
            Margin = new Thickness(0, 6, 0, 8)
        });

        _videoOnlyToggle = MakeToggle(Loc.T("settings.toggle.videoonly"), v => onVideoOnlyChanged(v));
        _autoSkipToggle = MakeToggle(Loc.T("settings.toggle.autoskip"), v => onAutoSkipChanged(v));
        _animationsToggle = MakeToggle(Loc.T("settings.toggle.animations"), v => onAnimationsChanged(v));
        _startupToggle = MakeToggle(Loc.T("settings.toggle.startup"), v => onStartupChanged(v));

        _generalPage.Children.Add(_videoOnlyToggle);
        _generalPage.Children.Add(_autoSkipToggle);
        _generalPage.Children.Add(_animationsToggle);
        _generalPage.Children.Add(_startupToggle);

        root.Children.Add(_generalPage);

        // ==================== PAGE 2: ACCOUNT & HOTKEYS ====================
        _accountPage = new StackPanel { Visibility = Visibility.Collapsed };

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
        _lblSignInTitle = new TextBlock
        {
            Text = Loc.T("settings.signin.title"),
            Foreground = BrushFromHex("#F8FAFC"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 12,
            Margin = new Thickness(0, 0, 0, 3)
        };
        _lblSignInDesc = new TextBlock
        {
            Text = Loc.T("settings.signin.desc"),
            Foreground = BrushFromHex("#94A3B8"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0, 0, 0, 8)
        };
        _signInBtn = new System.Windows.Controls.Button
        {
            Content = Loc.T("settings.signin.btn"),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPrimaryButton")
        };
        _signInBtn.Click += (_, _) =>
        {
            CloseFlyout();
            onOpenSignIn();
        };
        signInStack.Children.Add(_lblSignInTitle);
        signInStack.Children.Add(_lblSignInDesc);
        signInStack.Children.Add(_signInBtn);
        signInCard.Child = signInStack;
        _accountPage.Children.Add(signInCard);

        _lblUnlockNote = new TextBlock
        {
            Foreground = BrushFromHex("#E2E8F0"),
            FontSize = 11,
            TextWrapping = TextWrapping.Wrap,
            LineHeight = 16,
            Text = Loc.T("settings.unlock.note").Replace("{key}", _currentLockKeyText)
        };
        _accountPage.Children.Add(new Border
        {
            Background = BrushFromHex("#141B29"),
            BorderBrush = BrushFromHex("#E11D48"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Padding = new Thickness(10, 8, 10, 8),
            Margin = new Thickness(0, 0, 0, 10),
            Child = _lblUnlockNote
        });

        _lblHotkeysSection = MakeSectionLabel(Loc.T("settings.section.hotkeys"));
        _accountPage.Children.Add(_lblHotkeysSection);
        var hkStack = new StackPanel();
        var (lockRow, lockKeyPill) = MakeDynamicHotkeyRow(_currentLockKeyText, "hk.lock");
        _hkLockKeyPillText = lockKeyPill;
        hkStack.Children.Add(lockRow);
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + H", "hk.hide"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + 1 / 2 / 3 / 4", "hk.corners"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + Space", "hk.play"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + M", "hk.mute"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + ↑ / ↓", "hk.opacity"));
        hkStack.Children.Add(MakeHotkeyRow("Ctrl + Alt + ← / →", "hk.seek"));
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
        UpdateLanguageToggleStyle();

        Deactivated += (_, _) =>
        {
            if (IsVisible)
                CloseFlyout();
        };
    }

    public void ApplyLanguage()
    {
        _tabGeneralBtn.Content = Loc.T("settings.tab.general");
        _tabAccountBtn.Content = Loc.T("settings.tab.account");
        _closeBtn.ToolTip = Loc.T("settings.close.tip");

        _lblLockKeyLabel.Text = Loc.T("settings.lockkey.label");
        _changeLockKeyBtn.Content = Loc.T("settings.lockkey.change");
        _lblLockKeyBadge.Text = _currentLockKeyText;
        _hkLockKeyPillText.Text = _currentLockKeyText;

        _lblCornerSection.Text = Loc.T("settings.section.corner");
        _cornerButtons[OverlayCorner.TopLeft].Content = Loc.T("settings.corner.tl");
        _cornerButtons[OverlayCorner.TopRight].Content = Loc.T("settings.corner.tr");
        _cornerButtons[OverlayCorner.BottomLeft].Content = Loc.T("settings.corner.bl");
        _cornerButtons[OverlayCorner.BottomRight].Content = Loc.T("settings.corner.br");

        _lblSizeSection.Text = Loc.T("settings.section.size");
        _sizeButtons[280].Content = Loc.T("settings.size.xs");
        _sizeButtons[360].Content = Loc.T("settings.size.s");
        _sizeButtons[480].Content = Loc.T("settings.size.m");
        _sizeButtons[640].Content = Loc.T("settings.size.l");

        _lblMarginSection.Text = Loc.T("settings.section.margin");
        _lblOpacity.Text = Loc.T("settings.slider.opacity");
        _lblVolume.Text = Loc.T("settings.slider.volume");

        _videoOnlyToggle.Content = Loc.T("settings.toggle.videoonly");
        _autoSkipToggle.Content = Loc.T("settings.toggle.autoskip");
        _animationsToggle.Content = Loc.T("settings.toggle.animations");
        _startupToggle.Content = Loc.T("settings.toggle.startup");

        _lblSignInTitle.Text = Loc.T("settings.signin.title");
        _lblSignInDesc.Text = Loc.T("settings.signin.desc");
        _signInBtn.Content = Loc.T("settings.signin.btn");
        _lblUnlockNote.Text = Loc.T("settings.unlock.note").Replace("{key}", _currentLockKeyText);
        _lblHotkeysSection.Text = Loc.T("settings.section.hotkeys");

        foreach (var (desc, key) in _hotkeyDescLabels)
            desc.Text = Loc.T(key);

        UpdateLanguageToggleStyle();
    }

    private void UpdateLanguageToggleStyle()
    {
        var active = BrushFromHex("#E11D48");
        var inactive = System.Windows.Media.Brushes.Transparent;
        var white = BrushFromHex("#FFFFFF");
        var muted = BrushFromHex("#94A3B8");

        _langTrBtn.Background = Loc.IsTurkish ? active : inactive;
        _langTrBtn.Foreground = Loc.IsTurkish ? white : muted;
        _langEnBtn.Background = !Loc.IsTurkish ? active : inactive;
        _langEnBtn.Foreground = !Loc.IsTurkish ? white : muted;
    }

    public void SyncState(AppSettings settings)
    {
        _suppressEvents = true;

        _currentLockKeyText = settings.GetLockHotkey().ToDisplayString();
        _lblLockKeyBadge.Text = _currentLockKeyText;
        _hkLockKeyPillText.Text = _currentLockKeyText;
        _lblUnlockNote.Text = Loc.T("settings.unlock.note").Replace("{key}", _currentLockKeyText);

        _opacitySlider.Value = Math.Clamp(settings.Opacity, 0.30, 1.0);
        _opacityText.Text = $"{Math.Round(_opacitySlider.Value * 100)}%";

        _volumeSlider.Value = Math.Clamp(settings.Volume, 0, 100);
        _volumeText.Text = $"{settings.Volume}%";

        _videoOnlyToggle.IsChecked = settings.VideoOnlyMode;
        _autoSkipToggle.IsChecked = settings.AutoSkipAds;
        _animationsToggle.IsChecked = settings.SmoothAnimations;
        _startupToggle.IsChecked = AppSettings.GetStartWithWindows();

        HighlightActivePills(settings);
        UpdateLanguageToggleStyle();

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
        ApplyLanguage();
        SyncState(settings);
        SwitchTab(!openAccountTab);
        RepositionNear(anchor);

        _card.Opacity = 0;
        _slideTransform.Y = -8;

        Show();
        Activate();
        // Refine position cleanly once actual HWND dimensions are available
        RepositionNear(anchor);

        var hwnd = new WindowInteropHelper(this).Handle;
        NativeMethods.EnforceTopMost(hwnd);

        var ease = new CubicEase { EasingMode = EasingMode.EaseOut };
        _card.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(160)) { EasingFunction = ease });
        _slideTransform.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8, 0, TimeSpan.FromMilliseconds(180)) { EasingFunction = ease });
    }

    public void RepositionNear(Window anchor)
    {
        // IMPORTANT: Measure _card (Border), NEVER call Window.Measure() before Show() — calling Window.Measure()
        // without an HWND hits WPF's internal Window.GetWindowMinMax() -> Invariant.FailFast crash!
        _card.Measure(new System.Windows.Size(double.PositiveInfinity, double.PositiveInfinity));

        double w = ActualWidth > 10 ? ActualWidth : (_card.DesiredSize.Width > 10 ? _card.DesiredSize.Width : 362);
        double h = ActualHeight > 10 ? ActualHeight : (_card.DesiredSize.Height > 10 ? _card.DesiredSize.Height : 415);

        double anchorW = anchor.ActualWidth > 0 ? anchor.ActualWidth : anchor.Width;
        double targetLeft = anchor.Left + anchorW - w;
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
        _isGeneralTab = isGeneral;
        _generalPage.Visibility = isGeneral ? Visibility.Visible : Visibility.Collapsed;
        _accountPage.Visibility = isGeneral ? Visibility.Collapsed : Visibility.Visible;

        var active = (Style)System.Windows.Application.Current.FindResource("HudPillButtonActive");
        var normal = (Style)System.Windows.Application.Current.FindResource("HudPillButton");
        _tabGeneralBtn.Style = _isGeneralTab ? active : normal;
        _tabAccountBtn.Style = _isGeneralTab ? normal : active;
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
            Padding = new Thickness(9, 2, 9, 2),
            Margin = new Thickness(0, 0, 5, 0)
        };
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static System.Windows.Controls.Button MakeLangBtn(string text, Action onClick)
    {
        var btn = new System.Windows.Controls.Button
        {
            Content = text,
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
            FontSize = 10.5,
            Width = 26,
            Height = 20,
            BorderThickness = new Thickness(0),
            Cursor = System.Windows.Input.Cursors.Hand,
            Padding = new Thickness(0)
        };
        btn.Template = CreateCompactLangTemplate();
        btn.Click += (_, _) => onClick();
        return btn;
    }

    private static ControlTemplate CreateCompactLangTemplate()
    {
        var template = new ControlTemplate(typeof(System.Windows.Controls.Button));
        var border = new FrameworkElementFactory(typeof(Border));
        border.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
        border.SetValue(Border.CornerRadiusProperty, new CornerRadius(4));
        var presenter = new FrameworkElementFactory(typeof(ContentPresenter));
        presenter.SetValue(ContentPresenter.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
        presenter.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
        border.AppendChild(presenter);
        template.VisualTree = border;
        return template;
    }

    private static TextBlock MakeSectionLabel(string text) => new()
    {
        Text = text,
        Foreground = BrushFromHex("#94A3B8"),
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
        FontSize = 11,
        Margin = new Thickness(2, 0, 0, 5)
    };

    private static TextBlock MakeSliderLabel(string text) => new()
    {
        Text = text,
        Foreground = BrushFromHex("#CBD5E1"),
        FontSize = 11.5,
        VerticalAlignment = VerticalAlignment.Center
    };

    private static TextBlock MakeValueText(string text) => new()
    {
        Text = text,
        Foreground = BrushFromHex("#F8FAFC"),
        FontFamily = new System.Windows.Media.FontFamily("Segoe UI Semibold"),
        FontSize = 11.5,
        TextAlignment = TextAlignment.Right,
        VerticalAlignment = VerticalAlignment.Center
    };

    private static Grid MakeSliderRow(TextBlock label, Slider slider, TextBlock valueText)
    {
        var g = new Grid { Margin = new Thickness(2, 2, 2, 6) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(74) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });

        g.Children.Add(label);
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

    private (Grid row, TextBlock keyText) MakeDynamicHotkeyRow(string keys, string descKey)
    {
        var g = new Grid { Margin = new Thickness(0, 2, 0, 2) };
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(132) });
        g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

        var keyTb = new TextBlock
        {
            Text = keys,
            Foreground = BrushFromHex("#FB7185"),
            FontFamily = new System.Windows.Media.FontFamily("Consolas"),
            FontSize = 10.5,
            FontWeight = FontWeights.SemiBold
        };
        var pill = new Border
        {
            Background = BrushFromHex("#1A2030"),
            BorderBrush = BrushFromHex("#E11D48"),
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(5),
            Padding = new Thickness(6, 2, 6, 2),
            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
            Child = keyTb
        };
        g.Children.Add(pill);

        var text = new TextBlock
        {
            Text = Loc.T(descKey),
            Foreground = BrushFromHex("#CBD5E1"),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _hotkeyDescLabels.Add((text, descKey));
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        return (g, keyTb);
    }

    private Grid MakeHotkeyRow(string keys, string descKey)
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
            Text = Loc.T(descKey),
            Foreground = BrushFromHex("#CBD5E1"),
            FontSize = 11,
            VerticalAlignment = VerticalAlignment.Center,
            TextTrimming = TextTrimming.CharacterEllipsis
        };
        _hotkeyDescLabels.Add((text, descKey));
        Grid.SetColumn(text, 1);
        g.Children.Add(text);
        return g;
    }

    private static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
