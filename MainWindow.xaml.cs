using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GamePiP;

public partial class MainWindow : Window
{
    private const double TopBarHeight = 34.0;

    // Global Hotkey IDs
    private const int HK_TOGGLE_VISIBILITY = 9001;
    private const int HK_TOGGLE_LOCK = 9002;
    private const int HK_SNAP_TL = 9003;
    private const int HK_SNAP_TR = 9004;
    private const int HK_SNAP_BL = 9005;
    private const int HK_SNAP_BR = 9006;
    private const int HK_PLAY_PAUSE = 9007;
    private const int HK_MUTE = 9008;
    private const int HK_OPACITY_UP = 9009;
    private const int HK_OPACITY_DOWN = 9010;
    private const int HK_SEEK_BACK = 9011;
    private const int HK_SEEK_FWD = 9012;

    private readonly AppSettings _settings;
    private readonly DispatcherTimer _topMostTimer;
    private readonly ToastWindow _toastWindow;
    private TrayManager? _trayManager;

    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private bool _isLocked;
    private bool _isInitialized;
    private bool _suppressSizeSave;
    private bool _suppressOpacityChange;
    private bool _isReallyClosing;

    public MainWindow()
    {
        InitializeComponent();
        WebView.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 11, 13, 19);

        _settings = AppSettings.Load();
        _toastWindow = new ToastWindow();

        // Sync UI controls with saved settings
        _suppressOpacityChange = true;
        OpacitySlider.Value = _settings.Opacity;
        OpacityValueText.Text = $"{Math.Round(_settings.Opacity * 100)}%";
        VideoOnlyCheckBox.IsChecked = _settings.VideoOnlyMode;
        UrlTextBox.Text = _settings.LastUrl;
        UpdateUrlPlaceholder();
        _suppressOpacityChange = false;

        // Set initial size (video area + top bar)
        _suppressSizeSave = true;
        Width = _settings.VideoWidth;
        Height = _settings.VideoHeight + TopBarHeight;
        _suppressSizeSave = false;

        _topMostTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(750)
        };
        _topMostTimer.Tick += (_, _) =>
        {
            if (IsVisible && _hwnd != IntPtr.Zero)
                NativeMethods.EnforceTopMost(_hwnd);
        };

        SourceInitialized += MainWindow_SourceInitialized;
        Loaded += MainWindow_Loaded;
        SizeChanged += MainWindow_SizeChanged;
        LocationChanged += MainWindow_LocationChanged;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;
        UrlTextBox.TextChanged += (_, _) => UpdateUrlPlaceholder();
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        NativeMethods.EnableRoundedCorners(_hwnd);
        NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);

        RegisterAllHotKeys();

        // Restore saved corner or custom position
        if (_settings.Corner == OverlayCorner.Custom && _settings.Left >= 0 && _settings.Top >= 0)
        {
            Left = _settings.Left;
            Top = _settings.Top;
        }
        else
        {
            SnapToCorner(_settings.Corner == OverlayCorner.Custom ? OverlayCorner.TopRight : _settings.Corner, showToast: false);
        }

        _trayManager = new TrayManager(
            onShowOrUnlock: () => Dispatcher.Invoke(ShowAndUnlock),
            onToggleVisibility: () => Dispatcher.Invoke(ToggleVisibility),
            onToggleLock: () => Dispatcher.Invoke(() => SetLockMode(!_isLocked)),
            onSnapCorner: corner => Dispatcher.Invoke(() => SnapToCorner(corner, showToast: true)),
            onSetSize: (w, h) => Dispatcher.Invoke(() => ApplyVideoSizePreset(w, h)),
            onPlayPause: () => Dispatcher.Invoke(() => _ = TogglePlayPauseAsync()),
            onExit: () => Dispatcher.Invoke(ForceClose));

        _trayManager.UpdateState(IsVisible, _isLocked);
        _topMostTimer.Start();
        _isInitialized = true;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await InitializeWebViewAsync();
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            Directory.CreateDirectory(AppSettings.WebViewProfileFolder);
            var env = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: AppSettings.WebViewProfileFolder);

            await WebView.EnsureCoreWebView2Async(env);

            var core = WebView.CoreWebView2;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = true;

            // Keep popups inside the same overlay window so games never lose focus to Edge
            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (!string.IsNullOrWhiteSpace(args.Uri))
                    core.Navigate(args.Uri);
            };

            core.SourceChanged += (_, _) =>
            {
                var currentUrl = core.Source;
                if (!string.IsNullOrWhiteSpace(currentUrl) && !currentUrl.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
                {
                    _settings.LastUrl = currentUrl;
                    if (!UrlTextBox.IsKeyboardFocusWithin)
                        UrlTextBox.Text = currentUrl;
                }
            };

            core.NavigationCompleted += async (_, args) =>
            {
                LoadingText.Visibility = Visibility.Collapsed;
                if (args.IsSuccess)
                    await ApplyCleanVideoScriptAsync();
            };

            // Also re-apply whenever YouTube SPA changes history
            core.HistoryChanged += async (_, _) =>
            {
                await ApplyCleanVideoScriptAsync();
            };

            core.Navigate(YouTubeHelper.NormalizeInputToUrl(_settings.LastUrl));
        }
        catch (Exception ex)
        {
            LoadingText.Text = $"WebView2 başlatılamadı:\n{ex.Message}";
        }
    }

    private async Task ApplyCleanVideoScriptAsync()
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(
                YouTubeHelper.GetCleanModeScript(_settings.VideoOnlyMode));
        }
        catch
        {
            // Ignore transient script errors during rapid navigation
        }
    }

    private void RegisterAllHotKeys()
    {
        if (_hwnd == IntPtr.Zero) return;

        uint ctrlAlt = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;

        NativeMethods.RegisterHotKey(_hwnd, HK_TOGGLE_VISIBILITY, ctrlAlt, 0x48); // H
        NativeMethods.RegisterHotKey(_hwnd, HK_TOGGLE_LOCK, ctrlAlt, 0x4C);       // L
        NativeMethods.RegisterHotKey(_hwnd, HK_SNAP_TL, ctrlAlt, 0x31);           // 1
        NativeMethods.RegisterHotKey(_hwnd, HK_SNAP_TR, ctrlAlt, 0x32);           // 2
        NativeMethods.RegisterHotKey(_hwnd, HK_SNAP_BL, ctrlAlt, 0x33);           // 3
        NativeMethods.RegisterHotKey(_hwnd, HK_SNAP_BR, ctrlAlt, 0x34);           // 4
        NativeMethods.RegisterHotKey(_hwnd, HK_PLAY_PAUSE, ctrlAlt, 0x20);        // Space
        NativeMethods.RegisterHotKey(_hwnd, HK_MUTE, ctrlAlt, 0x4D);              // M
        NativeMethods.RegisterHotKey(_hwnd, HK_OPACITY_UP, ctrlAlt, 0x26);        // Up
        NativeMethods.RegisterHotKey(_hwnd, HK_OPACITY_DOWN, ctrlAlt, 0x28);      // Down
        NativeMethods.RegisterHotKey(_hwnd, HK_SEEK_BACK, ctrlAlt, 0x25);         // Left
        NativeMethods.RegisterHotKey(_hwnd, HK_SEEK_FWD, ctrlAlt, 0x27);          // Right
    }

    private void UnregisterAllHotKeys()
    {
        if (_hwnd == IntPtr.Zero) return;

        int[] ids =
        [
            HK_TOGGLE_VISIBILITY, HK_TOGGLE_LOCK,
            HK_SNAP_TL, HK_SNAP_TR, HK_SNAP_BL, HK_SNAP_BR,
            HK_PLAY_PAUSE, HK_MUTE, HK_OPACITY_UP, HK_OPACITY_DOWN,
            HK_SEEK_BACK, HK_SEEK_FWD
        ];

        foreach (int id in ids)
            NativeMethods.UnregisterHotKey(_hwnd, id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            handled = true;

            switch (id)
            {
                case HK_TOGGLE_VISIBILITY:
                    ToggleVisibility();
                    break;
                case HK_TOGGLE_LOCK:
                    SetLockMode(!_isLocked);
                    break;
                case HK_SNAP_TL:
                    SnapToCorner(OverlayCorner.TopLeft, showToast: true);
                    break;
                case HK_SNAP_TR:
                    SnapToCorner(OverlayCorner.TopRight, showToast: true);
                    break;
                case HK_SNAP_BL:
                    SnapToCorner(OverlayCorner.BottomLeft, showToast: true);
                    break;
                case HK_SNAP_BR:
                    SnapToCorner(OverlayCorner.BottomRight, showToast: true);
                    break;
                case HK_PLAY_PAUSE:
                    _ = TogglePlayPauseAsync();
                    break;
                case HK_MUTE:
                    _ = ToggleMuteAsync();
                    break;
                case HK_OPACITY_UP:
                    AdjustOpacity(+0.10);
                    break;
                case HK_OPACITY_DOWN:
                    AdjustOpacity(-0.10);
                    break;
                case HK_SEEK_BACK:
                    _ = SeekVideoAsync(-10);
                    break;
                case HK_SEEK_FWD:
                    _ = SeekVideoAsync(+10);
                    break;
                default:
                    handled = false;
                    break;
            }
        }

        return IntPtr.Zero;
    }

    private void SetLockMode(bool locked)
    {
        _isLocked = locked;

        if (locked)
        {
            // Collapse all chrome so ONLY the pure video floats in the corner
            SettingsPanel.Visibility = Visibility.Collapsed;
            HelpPanel.Visibility = Visibility.Collapsed;
            TopBar.Visibility = Visibility.Collapsed;
            OuterBorder.BorderThickness = new Thickness(0);
            ResizeMode = ResizeMode.NoResize;

            _suppressSizeSave = true;
            Height = _settings.VideoHeight;
            _suppressSizeSave = false;
        }
        else
        {
            TopBar.Visibility = Visibility.Visible;
            OuterBorder.BorderThickness = new Thickness(1);
            ResizeMode = ResizeMode.CanResize;

            _suppressSizeSave = true;
            Height = _settings.VideoHeight + TopBarHeight;
            _suppressSizeSave = false;
        }

        if (_settings.Corner != OverlayCorner.Custom)
            SnapToCorner(_settings.Corner, showToast: false);

        NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);
        _trayManager?.UpdateState(IsVisible, _isLocked);

        ShowHudToast(_isLocked
            ? "🔒 Kilitli — Tıklamalar oyuna geçer (Ctrl+Alt+L ile aç)"
            : "🔓 Kilit Açıldı — Düzenleme modu");
    }

    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            Hide();
            _trayManager?.UpdateState(false, _isLocked);
            ShowHudToast("👁 GamePiP Gizlendi (Ctrl+Alt+H ile göster)");
        }
        else
        {
            Show();
            NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);
            _trayManager?.UpdateState(true, _isLocked);
            ShowHudToast("📺 GamePiP Gösteriliyor");
        }
    }

    private void ShowAndUnlock()
    {
        if (!IsVisible)
            Show();

        if (_isLocked)
            SetLockMode(false);
        else
            NativeMethods.ApplyOverlayWindowStyles(_hwnd, false, _settings.Opacity);

        Activate();
        _trayManager?.UpdateState(true, false);
    }

    private void SnapToCorner(OverlayCorner corner, bool showToast)
    {
        _settings.Corner = corner;

        var screen = _hwnd != IntPtr.Zero
            ? Screen.FromHandle(_hwnd)
            : Screen.PrimaryScreen ?? Screen.AllScreens[0];

        var bounds = screen.Bounds;

        // Convert physical screen pixels to WPF DIPs accurately for high-DPI monitors
        double scaleX = 1.0;
        double scaleY = 1.0;
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget != null)
        {
            scaleX = source.CompositionTarget.TransformFromDevice.M11;
            scaleY = source.CompositionTarget.TransformFromDevice.M22;
        }

        double screenLeft = bounds.Left * scaleX;
        double screenTop = bounds.Top * scaleY;
        double screenWidth = bounds.Width * scaleX;
        double screenHeight = bounds.Height * scaleY;

        double winW = ActualWidth > 0 ? ActualWidth : Width;
        double winH = ActualHeight > 0 ? ActualHeight : Height;
        double margin = _settings.ScreenMargin;

        switch (corner)
        {
            case OverlayCorner.TopLeft:
                Left = screenLeft + margin;
                Top = screenTop + margin;
                if (showToast) ShowHudToast("↖ Sol Üst Köşe");
                break;

            case OverlayCorner.TopRight:
                Left = screenLeft + screenWidth - winW - margin;
                Top = screenTop + margin;
                if (showToast) ShowHudToast("↗ Sağ Üst Köşe");
                break;

            case OverlayCorner.BottomLeft:
                Left = screenLeft + margin;
                Top = screenTop + screenHeight - winH - margin;
                if (showToast) ShowHudToast("↙ Sol Alt Köşe");
                break;

            case OverlayCorner.BottomRight:
                Left = screenLeft + screenWidth - winW - margin;
                Top = screenTop + screenHeight - winH - margin;
                if (showToast) ShowHudToast("↘ Sağ Alt Köşe");
                break;
        }

        _settings.Left = Left;
        _settings.Top = Top;
        _settings.Save();
    }

    private void ApplyVideoSizePreset(double videoWidth, double videoHeight)
    {
        _settings.VideoWidth = videoWidth;
        _settings.VideoHeight = videoHeight;

        _suppressSizeSave = true;
        Width = videoWidth;
        Height = _isLocked ? videoHeight : videoHeight + GetChromeHeight();
        _suppressSizeSave = false;

        if (_settings.Corner != OverlayCorner.Custom)
            SnapToCorner(_settings.Corner, showToast: false);

        _settings.Save();
        ShowHudToast($"📐 Boyut: {(int)videoWidth} × {(int)videoHeight}");
    }

    private double GetChromeHeight()
    {
        double h = 0;
        if (TopBar.Visibility == Visibility.Visible)
            h += TopBarHeight;
        if (SettingsPanel.Visibility == Visibility.Visible)
            h += SettingsPanel.ActualHeight > 0 ? SettingsPanel.ActualHeight : (SettingsPanel.DesiredSize.Height > 0 ? SettingsPanel.DesiredSize.Height : 66);
        if (HelpPanel.Visibility == Visibility.Visible)
            h += HelpPanel.ActualHeight > 0 ? HelpPanel.ActualHeight : (HelpPanel.DesiredSize.Height > 0 ? HelpPanel.DesiredSize.Height : 120);
        return h;
    }

    private void AdjustOpacity(double delta)
    {
        double next = Math.Clamp(Math.Round(_settings.Opacity + delta, 2), 0.30, 1.0);
        _settings.Opacity = next;

        _suppressOpacityChange = true;
        OpacitySlider.Value = next;
        OpacityValueText.Text = $"{Math.Round(next * 100)}%";
        _suppressOpacityChange = false;

        NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, next);
        _settings.Save();
        ShowHudToast($"◐ Opaklık: {Math.Round(next * 100)}%");
    }

    private async Task TogglePlayPauseAsync()
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            var result = await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.TogglePlayPauseScript);
            if (result.Contains("PLAYING", StringComparison.Ordinal))
                ShowHudToast("▶ Oynatılıyor");
            else if (result.Contains("PAUSED", StringComparison.Ordinal))
                ShowHudToast("⏸ Duraklatıldı");
        }
        catch { }
    }

    private async Task ToggleMuteAsync()
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            var result = await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.ToggleMuteScript);
            if (result.Contains("MUTED", StringComparison.Ordinal))
                ShowHudToast("🔇 Ses Kapatıldı");
            else if (result.Contains("UNMUTED", StringComparison.Ordinal))
                ShowHudToast("🔊 Ses Açıldı");
        }
        catch { }
    }

    private async Task SeekVideoAsync(int seconds)
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.SeekScript(seconds));
            ShowHudToast(seconds > 0 ? $"⏩ +{seconds}sn" : $"⏪ {seconds}sn");
        }
        catch { }
    }

    private void ShowHudToast(string message)
    {
        _toastWindow.ShowToast(message, Left, Top, ActualWidth > 0 ? ActualWidth : Width);
    }

    private void NavigateFromUrlBox()
    {
        if (WebView.CoreWebView2 == null) return;
        string url = YouTubeHelper.NormalizeInputToUrl(UrlTextBox.Text);
        _settings.LastUrl = url;
        _settings.Save();
        WebView.CoreWebView2.Navigate(url);
        Keyboard.ClearFocus();
    }

    private void UpdateUrlPlaceholder()
    {
        UrlPlaceholder.Visibility = string.IsNullOrEmpty(UrlTextBox.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // --- UI Event Handlers ---

    private void TopBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (_isLocked) return;
        if (e.ClickCount == 2)
        {
            // Double-click top bar toggles between TopRight and TopLeft quickly!
            var nextCorner = _settings.Corner == OverlayCorner.TopRight
                ? OverlayCorner.TopLeft
                : OverlayCorner.TopRight;
            SnapToCorner(nextCorner, showToast: true);
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                DragMove();
                _settings.Corner = OverlayCorner.Custom;
                _settings.Left = Left;
                _settings.Top = Top;
                _settings.Save();
            }
            catch { }
        }
    }

    private void UrlTextBox_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            NavigateFromUrlBox();
        }
    }

    private void UrlTextBox_GotKeyboardFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        UrlTextBox.SelectAll();
    }

    private void BackBtn_Click(object sender, RoutedEventArgs e)
    {
        if (WebView.CoreWebView2?.CanGoBack == true)
            WebView.CoreWebView2.GoBack();
    }

    private void HomeBtn_Click(object sender, RoutedEventArgs e)
    {
        WebView.CoreWebView2?.Navigate("https://www.youtube.com");
    }

    private void SnapTopLeft_Click(object sender, RoutedEventArgs e) => SnapToCorner(OverlayCorner.TopLeft, showToast: true);
    private void SnapTopRight_Click(object sender, RoutedEventArgs e) => SnapToCorner(OverlayCorner.TopRight, showToast: true);
    private void SnapBottomLeft_Click(object sender, RoutedEventArgs e) => SnapToCorner(OverlayCorner.BottomLeft, showToast: true);
    private void SnapBottomRight_Click(object sender, RoutedEventArgs e) => SnapToCorner(OverlayCorner.BottomRight, showToast: true);

    private void SizeSmall_Click(object sender, RoutedEventArgs e) => ApplyVideoSizePreset(320, 180);
    private void SizeMedium_Click(object sender, RoutedEventArgs e) => ApplyVideoSizePreset(480, 270);
    private void SizeLarge_Click(object sender, RoutedEventArgs e) => ApplyVideoSizePreset(640, 360);

    private void SettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        bool open = SettingsPanel.Visibility != Visibility.Visible;
        SettingsPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        if (!open)
            HelpPanel.Visibility = Visibility.Collapsed;

        AdjustHeightForPanels();
    }

    private void HelpBtn_Click(object sender, RoutedEventArgs e)
    {
        HelpPanel.Visibility = HelpPanel.Visibility == Visibility.Visible
            ? Visibility.Collapsed
            : Visibility.Visible;

        AdjustHeightForPanels();
    }

    private void AdjustHeightForPanels()
    {
        UpdateLayout();
        _suppressSizeSave = true;
        Height = _settings.VideoHeight + GetChromeHeight();
        _suppressSizeSave = false;

        if (_settings.Corner is OverlayCorner.BottomLeft or OverlayCorner.BottomRight)
            SnapToCorner(_settings.Corner, showToast: false);
    }

    private void VideoOnlyCheckBox_Changed(object sender, RoutedEventArgs e)
    {
        if (!_isInitialized) return;
        _settings.VideoOnlyMode = VideoOnlyCheckBox.IsChecked == true;
        _settings.Save();
        _ = ApplyCleanVideoScriptAsync();
        ShowHudToast(_settings.VideoOnlyMode ? "🎬 Sadece Video Modu Açık" : "🌐 Normal YouTube Görünümü");
    }

    private void OpacitySlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (_suppressOpacityChange || !_isInitialized) return;
        _settings.Opacity = Math.Clamp(e.NewValue, 0.30, 1.0);
        OpacityValueText.Text = $"{Math.Round(_settings.Opacity * 100)}%";
        NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);
        _settings.Save();
    }

    private void LockBtn_Click(object sender, RoutedEventArgs e) => SetLockMode(true);

    private void HideBtn_Click(object sender, RoutedEventArgs e) => ToggleVisibility();

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => ForceClose();

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_isInitialized || _suppressSizeSave || _isLocked) return;

        double chromeH = GetChromeHeight();
        double vidH = Math.Max(135, ActualHeight - chromeH);
        _settings.VideoWidth = Math.Clamp(ActualWidth, 320, 1400);
        _settings.VideoHeight = Math.Clamp(vidH, 135, 900);
        _settings.Save();
    }

    private void MainWindow_LocationChanged(object? sender, EventArgs e)
    {
        if (!_isInitialized) return;
        _settings.Left = Left;
        _settings.Top = Top;
    }

    private void ForceClose()
    {
        _isReallyClosing = true;
        Close();
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        // Save settings cleanly on close
        _settings.Save();

        if (!_isReallyClosing)
        {
            // Alt+F4 or taskbar close exits cleanly as well
            _isReallyClosing = true;
        }
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _topMostTimer.Stop();
        UnregisterAllHotKeys();
        _hwndSource?.RemoveHook(WndProc);
        _trayManager?.Dispose();
        _toastWindow.Close();
        WebView.Dispose();
    }
}
