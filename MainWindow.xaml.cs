using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Forms;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Web.WebView2.Core;

namespace GamePiP;

public partial class MainWindow : Window
{
    private const double TopBarHeight = 34.0;
    private const double AspectRatio = 16.0 / 9.0;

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
    private const int HK_VOL_UP = 9013;
    private const int HK_VOL_DOWN = 9014;
    private const int HK_TEST_PROBE = 9099;

    private readonly AppSettings _settings;
    private readonly DispatcherTimer _topMostTimer;
    private readonly ToastWindow _toastWindow;
    private readonly WindowAnimator _animator;
    private SettingsFlyoutWindow? _settingsFlyout;
    private TrayManager? _trayManager;
    private CoreWebView2Environment? _webViewEnvironment;

    private IntPtr _hwnd;
    private HwndSource? _hwndSource;
    private bool _isLocked;
    private bool _isExpandedBrowse;
    private bool _isModalOpen;
    private bool _isInitialized;
    private bool _suppressSizeSave;

    public MainWindow()
    {
        InitializeComponent();
        WebView.DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 11, 13, 19);

        _settings = AppSettings.Load();
        Loc.SetLanguage(_settings.Language);

        _toastWindow = new ToastWindow();
        _animator = new WindowAnimator(this);

        try
        {
            using var icon = TrayManager.CreateAppIcon();
            Icon = Imaging.CreateBitmapSourceFromHIcon(
                icon.Handle,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }
        catch { }

        ApplyLanguage();

        UrlTextBox.Text = _settings.LastUrl;
        UpdateUrlPlaceholder();

        _suppressSizeSave = true;
        Width = _settings.VideoWidth;
        Height = _settings.VideoHeight + TopBarHeight;
        _suppressSizeSave = false;

        _topMostTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(1500)
        };
        _topMostTimer.Tick += (_, _) =>
        {
            if (IsVisible &&
                _hwnd != IntPtr.Zero &&
                !_isModalOpen &&
                !_animator.IsAnimating &&
                (_settingsFlyout == null || !_settingsFlyout.IsVisible))
            {
                if (_isLocked)
                    NativeMethods.ApplyOverlayWindowStyles(_hwnd, true, _settings.Opacity);
                else
                    NativeMethods.EnforceTopMost(_hwnd);
            }
        };

        SourceInitialized += MainWindow_SourceInitialized;
        Loaded += MainWindow_Loaded;
        SizeChanged += MainWindow_SizeChanged;
        LocationChanged += MainWindow_LocationChanged;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;
        UrlTextBox.TextChanged += (_, _) => UpdateUrlPlaceholder();
    }

    private string LockKeyText => _settings.GetLockHotkey().ToDisplayString();

    private void ApplyLanguage()
    {
        Title = _isLocked ? Loc.T("app.title.locked") : Loc.T("app.title");
        StatusDot.ToolTip = Loc.T("topbar.status.tip");
        BackBtn.ToolTip = Loc.T("topbar.back.tip");
        HomeBtn.ToolTip = Loc.T("topbar.home.tip");
        UrlTextBox.ToolTip = Loc.T("topbar.url.tip");
        UrlPlaceholder.Text = Loc.T("topbar.url.placeholder");
        SignInBtn.ToolTip = Loc.T("topbar.signin.tip");
        ExpandBtn.ToolTip = Loc.T("topbar.expand.tip");
        TopLeftBtn.ToolTip = Loc.T("topbar.tl.tip");
        TopRightBtn.ToolTip = Loc.T("topbar.tr.tip");
        SettingsBtn.ToolTip = Loc.T("topbar.settings.tip");
        LockBtn.ToolTip = Loc.T("topbar.lock.tip").Replace("{key}", LockKeyText);
        HideBtn.ToolTip = Loc.T("topbar.hide.tip");
        CloseBtn.ToolTip = Loc.T("topbar.close.tip");
        if (LoadingText.Visibility == Visibility.Visible)
            LoadingText.Text = Loc.T("loading.youtube");

        _settingsFlyout?.SyncState(_settings);
        _settingsFlyout?.ApplyLanguage();
        _trayManager?.SetLockHotkeyText(LockKeyText);
        _trayManager?.ApplyLanguage();
    }

    private void ChangeLanguage(string langCode)
    {
        _settings.Language = langCode;
        Loc.SetLanguage(langCode);
        _settings.ScheduleSave();
        ApplyLanguage();
        ShowHudToast(Loc.T("toast.lang"), 1300);
    }

    private void MainWindow_SourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        _hwndSource = HwndSource.FromHwnd(_hwnd);
        _hwndSource?.AddHook(WndProc);

        NativeMethods.EnableRoundedCorners(_hwnd);
        NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);

        RegisterAllHotKeys();

        _settingsFlyout = new SettingsFlyoutWindow(
            owner: this,
            onNavigateSource: NavigateDirectUrl,
            onSnapCorner: corner =>
            {
                if (_isExpandedBrowse) ExitExpandedBrowse(animate: false);
                SnapToCorner(corner, showToast: true, animate: _settings.SmoothAnimations);
                _settingsFlyout?.SyncState(_settings);
            },
            onSetSize: (w, h) =>
            {
                if (_isExpandedBrowse) ExitExpandedBrowse(animate: false);
                ApplyVideoSizePreset(w, h, animate: _settings.SmoothAnimations);
                _settingsFlyout?.SyncState(_settings);
            },
            onMarginChanged: margin =>
            {
                _settings.ScreenMargin = margin;
                _settings.ScheduleSave();
                if (!_isExpandedBrowse && _settings.Corner != OverlayCorner.Custom)
                    SnapToCorner(_settings.Corner, showToast: false, animate: _settings.SmoothAnimations);
                _settingsFlyout?.SyncState(_settings);
            },
            onOpacityChanged: SetOpacityLive,
            onVolumeChanged: SetVolumeLive,
            onSpeedChanged: SetPlaybackSpeedLive,
            onVideoOnlyChanged: SetVideoOnlyMode,
            onAutoSkipChanged: SetAutoSkipAds,
            onAspectRatioChanged: enabled =>
            {
                _settings.LockAspectRatio = enabled;
                _settings.ScheduleSave();
                ShowHudToast(enabled ? Loc.T("toast.aspect.on") : Loc.T("toast.aspect.off"), 1400);
            },
            onAnimationsChanged: enabled =>
            {
                _settings.SmoothAnimations = enabled;
                _settings.ScheduleSave();
                ShowHudToast(enabled ? Loc.T("toast.anim.on") : Loc.T("toast.anim.off"), 1300);
            },
            onStartupChanged: enabled =>
            {
                AppSettings.SetStartWithWindows(enabled);
                ShowHudToast(enabled ? Loc.T("toast.startup.on") : Loc.T("toast.startup.off"), 1400);
            },
            onHelperHotkeysChanged: enabled =>
            {
                _settings.EnableHelperHotkeys = enabled;
                _settings.ScheduleSave();
                UnregisterAllHotKeys();
                RegisterAllHotKeys();
                ShowHudToast(enabled ? Loc.T("toast.helpers.on") : Loc.T("toast.helpers.off"), 1500);
            },
            onLanguageChanged: ChangeLanguage,
            onChangeLockHotkey: () => PromptUserForLockHotkey(isLockingNow: false),
            onOpenSignIn: OpenSignInWindow);

        if (_settings.Corner == OverlayCorner.Custom && _settings.Left >= 0 && _settings.Top >= 0)
        {
            Left = _settings.Left;
            Top = _settings.Top;
        }
        else
        {
            SnapToCorner(
                _settings.Corner == OverlayCorner.Custom ? OverlayCorner.TopRight : _settings.Corner,
                showToast: false,
                animate: false);
        }

        _trayManager = new TrayManager(
            onToggleVisibility: () => Dispatcher.Invoke(ToggleVisibility),
            onToggleLock: () => Dispatcher.Invoke(ToggleLockRequested),
            onChangeLockHotkey: () => Dispatcher.Invoke(() => PromptUserForLockHotkey(isLockingNow: false)),
            onSnapCorner: corner => Dispatcher.Invoke(() => SnapToCorner(corner, showToast: true, animate: _settings.SmoothAnimations)),
            onSetSize: (w, h) => Dispatcher.Invoke(() => ApplyVideoSizePreset(w, h, animate: _settings.SmoothAnimations)),
            onPlayPause: () => Dispatcher.Invoke(() => _ = TogglePlayPauseAsync()),
            onExit: () => Dispatcher.Invoke(Close));

        _trayManager.SetLockHotkeyText(LockKeyText);
        _trayManager.UpdateState(IsVisible, _isLocked);
        _topMostTimer.Start();
        _isInitialized = true;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await InitializeWebViewAsync();
        _ = CheckForUpdatesSilentlyAsync();
    }

    private async Task CheckForUpdatesSilentlyAsync()
    {
        await Task.Delay(3500);
        var update = await UpdateChecker.CheckForUpdateAsync();
        if (update == null || !IsLoaded) return;

        Dispatcher.Invoke(() =>
        {
            _settingsFlyout?.SetAvailableUpdate(update);
            ShowHudToast(Loc.T("toast.update").Replace("{ver}", update.LatestVersion), 3200);
        });
    }

    private async Task InitializeWebViewAsync()
    {
        try
        {
            Directory.CreateDirectory(AppSettings.WebViewProfileFolder);

            var options = new CoreWebView2EnvironmentOptions(
                additionalBrowserArguments:
                "--disable-background-timer-throttling " +
                "--disable-renderer-backgrounding " +
                "--disable-backgrounding-occluded-windows " +
                "--enable-gpu-rasterization");

            _webViewEnvironment = await CoreWebView2Environment.CreateAsync(
                browserExecutableFolder: null,
                userDataFolder: AppSettings.WebViewProfileFolder,
                options: options);

            await WebView.EnsureCoreWebView2Async(_webViewEnvironment);

            var core = WebView.CoreWebView2;
            core.Settings.UserAgent = YouTubeHelper.DesktopChromeUserAgent;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.AreDevToolsEnabled = false;
            core.Settings.IsStatusBarEnabled = false;
            core.Settings.IsZoomControlEnabled = true;

            core.NavigationStarting += (_, args) =>
            {
                if (!string.IsNullOrEmpty(args.Uri) &&
                    args.Uri.StartsWith("https://accounts.google.com/", StringComparison.OrdinalIgnoreCase) &&
                    !_isModalOpen)
                {
                    args.Cancel = true;
                    Dispatcher.BeginInvoke(new Action(OpenSignInWindow));
                }
            };

            core.NewWindowRequested += (_, args) =>
            {
                args.Handled = true;
                if (!string.IsNullOrWhiteSpace(args.Uri))
                {
                    if (args.Uri.StartsWith("https://accounts.google.com/", StringComparison.OrdinalIgnoreCase))
                        Dispatcher.BeginInvoke(new Action(OpenSignInWindow));
                    else
                        core.Navigate(args.Uri);
                }
            };

            core.SourceChanged += (_, _) =>
            {
                var currentUrl = core.Source;
                if (!string.IsNullOrWhiteSpace(currentUrl) && !currentUrl.StartsWith("about:", StringComparison.OrdinalIgnoreCase))
                {
                    _settings.LastUrl = currentUrl;
                    _settings.ScheduleSave();
                    if (!UrlTextBox.IsKeyboardFocusWithin)
                        UrlTextBox.Text = currentUrl;
                }
            };

            core.NavigationCompleted += async (_, args) =>
            {
                LoadingText.Visibility = Visibility.Collapsed;
                if (args.IsSuccess)
                {
                    await ApplyCleanVideoScriptAsync();
                    if (_isLocked)
                    {
                        NativeMethods.ApplyOverlayWindowStyles(_hwnd, true, _settings.Opacity);
                        await ApplyPointerBlockScriptAsync(true);
                    }
                }
            };

            core.HistoryChanged += async (_, _) =>
            {
                await ApplyCleanVideoScriptAsync();
            };

            core.Navigate(YouTubeHelper.NormalizeInputToUrl(_settings.LastUrl));
        }
        catch (Exception ex)
        {
            LoadingText.Text = $"{Loc.T("loading.error")}\n{ex.Message}";
        }
    }

    private void NavigateDirectUrl(string url)
    {
        if (WebView.CoreWebView2 == null) return;
        _settings.LastUrl = url;
        _settings.ScheduleSave();
        WebView.CoreWebView2.Navigate(url);
    }

    private bool PromptUserForLockHotkey(bool isLockingNow)
    {
        if (_isModalOpen) return false;

        _settingsFlyout?.CloseFlyout();
        if (_isLocked) SetLockMode(false);

        _isModalOpen = true;
        UnregisterAllHotKeys();

        bool saved = false;
        try
        {
            var modal = new HotkeyPromptWindow(
                owner: this,
                currentBinding: _settings.GetLockHotkey(),
                isLockingNow: isLockingNow,
                validateHotkey: ProbeHotkeyAvailable);

            if (modal.ShowDialog() == true && modal.ResultBinding != null)
            {
                _settings.SetLockHotkey(modal.ResultBinding);
                _settings.SaveImmediate();
                saved = true;
            }
        }
        finally
        {
            RegisterAllHotKeys();
            ApplyLanguage();
            _isModalOpen = false;
            NativeMethods.EnforceTopMost(_hwnd);
        }

        if (saved && !isLockingNow)
            ShowHudToast(Loc.T("toast.keyupdated").Replace("{key}", LockKeyText), 2000);

        return saved;
    }

    private bool ProbeHotkeyAvailable(HotkeyBinding candidate)
    {
        if (_hwnd == IntPtr.Zero || !candidate.IsValid) return false;

        bool ok = NativeMethods.RegisterHotKey(
            _hwnd,
            HK_TEST_PROBE,
            candidate.Modifiers | NativeMethods.MOD_NOREPEAT,
            candidate.VirtualKey);

        if (ok)
            NativeMethods.UnregisterHotKey(_hwnd, HK_TEST_PROBE);

        return ok;
    }

    private void ToggleLockRequested()
    {
        if (_isLocked)
        {
            SetLockMode(false);
            return;
        }

        if (!_settings.HasConfiguredLockHotkey)
        {
            if (!PromptUserForLockHotkey(isLockingNow: true))
                return;
        }

        SetLockMode(true);
    }

    private void OpenSignInWindow()
    {
        if (_webViewEnvironment == null || _isModalOpen) return;

        _settingsFlyout?.CloseFlyout();
        if (_isLocked) SetLockMode(false);

        _isModalOpen = true;
        try
        {
            var signIn = new SignInWindow(_webViewEnvironment, this);
            signIn.ShowDialog();

            if (signIn.SignedInSuccessfully)
            {
                WebView.CoreWebView2?.Reload();
                ShowHudToast(Loc.T("toast.signin.done"), 2400);
            }
        }
        finally
        {
            _isModalOpen = false;
            NativeMethods.EnforceTopMost(_hwnd);
        }
    }

    private async Task ApplyCleanVideoScriptAsync()
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            bool useCleanVideo = _settings.VideoOnlyMode && !_isExpandedBrowse;
            await WebView.CoreWebView2.ExecuteScriptAsync(
                YouTubeHelper.GetCleanModeScript(useCleanVideo, _settings.AutoSkipAds, _settings.Volume, _settings.PlaybackSpeed));
        }
        catch { }
    }

    private async Task ApplyPointerBlockScriptAsync(bool locked)
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.SetPointerBlockScript(locked, LockKeyText));
        }
        catch { }
    }

    private void RegisterAllHotKeys()
    {
        if (_hwnd == IntPtr.Zero) return;

        // 1. Always register the user's custom Lock/Unlock hotkey first
        var lockHk = _settings.GetLockHotkey();
        NativeMethods.RegisterHotKey(_hwnd, HK_TOGGLE_LOCK, lockHk.Modifiers | NativeMethods.MOD_NOREPEAT, lockHk.VirtualKey);

        // 2. Register helper shortcuts only when enabled in Settings
        if (!_settings.EnableHelperHotkeys) return;

        uint ctrlAlt = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT | NativeMethods.MOD_NOREPEAT;

        NativeMethods.RegisterHotKey(_hwnd, HK_TOGGLE_VISIBILITY, ctrlAlt, 0x48); // H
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
        NativeMethods.RegisterHotKey(_hwnd, HK_VOL_UP, ctrlAlt, 0x21);            // PageUp
        NativeMethods.RegisterHotKey(_hwnd, HK_VOL_DOWN, ctrlAlt, 0x22);          // PageDown
    }

    private void UnregisterAllHotKeys()
    {
        if (_hwnd == IntPtr.Zero) return;

        int[] ids =
        [
            HK_TOGGLE_VISIBILITY, HK_TOGGLE_LOCK,
            HK_SNAP_TL, HK_SNAP_TR, HK_SNAP_BL, HK_SNAP_BR,
            HK_PLAY_PAUSE, HK_MUTE, HK_OPACITY_UP, HK_OPACITY_DOWN,
            HK_SEEK_BACK, HK_SEEK_FWD, HK_VOL_UP, HK_VOL_DOWN
        ];

        foreach (int id in ids)
            NativeMethods.UnregisterHotKey(_hwnd, id);
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        // Defeat WPF's AllowsTransparency=False handler that strips WS_EX_LAYERED on WM_STYLECHANGING
        if (msg == NativeMethods.WM_STYLECHANGING && wParam.ToInt32() == NativeMethods.GWL_EXSTYLE && lParam != IntPtr.Zero)
        {
            int styleNew = Marshal.ReadInt32(lParam, 4);
            styleNew |= NativeMethods.WS_EX_LAYERED;
            Marshal.WriteInt32(lParam, 4, styleNew);
            handled = true;
            return IntPtr.Zero;
        }

        // Smooth native 16:9 aspect-ratio lock during manual edge/corner resize (zero letterbox bars!)
        if (msg == NativeMethods.WM_SIZING &&
            _settings.LockAspectRatio &&
            !_isLocked &&
            !_isExpandedBrowse &&
            lParam != IntPtr.Zero)
        {
            Enforce16By9Sizing(wParam.ToInt32(), lParam);
            handled = true;
            return new IntPtr(1);
        }

        // Hard-lock defense: eat any mouse hit-test or activate message while locked
        if (_isLocked)
        {
            if (msg == NativeMethods.WM_NCHITTEST)
            {
                handled = true;
                return new IntPtr(NativeMethods.HTTRANSPARENT);
            }
            if (msg == NativeMethods.WM_MOUSEACTIVATE)
            {
                handled = true;
                return new IntPtr(NativeMethods.MA_NOACTIVATEANDEAT);
            }
        }

        if (msg == NativeMethods.WM_HOTKEY)
        {
            int id = wParam.ToInt32();
            handled = true;

            switch (id)
            {
                case HK_TOGGLE_VISIBILITY: ToggleVisibility(); break;
                case HK_TOGGLE_LOCK: ToggleLockRequested(); break;
                case HK_SNAP_TL: SnapToCorner(OverlayCorner.TopLeft, showToast: true, animate: _settings.SmoothAnimations); break;
                case HK_SNAP_TR: SnapToCorner(OverlayCorner.TopRight, showToast: true, animate: _settings.SmoothAnimations); break;
                case HK_SNAP_BL: SnapToCorner(OverlayCorner.BottomLeft, showToast: true, animate: _settings.SmoothAnimations); break;
                case HK_SNAP_BR: SnapToCorner(OverlayCorner.BottomRight, showToast: true, animate: _settings.SmoothAnimations); break;
                case HK_PLAY_PAUSE: _ = TogglePlayPauseAsync(); break;
                case HK_MUTE: _ = ToggleMuteAsync(); break;
                case HK_OPACITY_UP: AdjustOpacity(+0.10); break;
                case HK_OPACITY_DOWN: AdjustOpacity(-0.10); break;
                case HK_VOL_UP: AdjustVolume(+10); break;
                case HK_VOL_DOWN: AdjustVolume(-10); break;
                case HK_SEEK_BACK: _ = SeekVideoAsync(-10); break;
                case HK_SEEK_FWD: _ = SeekVideoAsync(+10); break;
                default: handled = false; break;
            }
        }

        return IntPtr.Zero;
    }

    private void Enforce16By9Sizing(int edge, IntPtr rectPtr)
    {
        var rect = Marshal.PtrToStructure<NativeMethods.RECT>(rectPtr);

        double dpiY = 1.0;
        var src = PresentationSource.FromVisual(this);
        if (src?.CompositionTarget != null)
            dpiY = src.CompositionTarget.TransformToDevice.M22;

        int barPx = (int)Math.Round((TopBarHeight + 2) * dpiY);
        int minW = (int)Math.Round(280 * dpiY);
        int minVideoH = (int)Math.Round(158 * dpiY);

        int width = Math.Max(minW, rect.Right - rect.Left);
        int videoH = Math.Max(minVideoH, (rect.Bottom - rect.Top) - barPx);

        if (edge is NativeMethods.WMSZ_TOP or NativeMethods.WMSZ_BOTTOM)
        {
            int targetW = Math.Max(minW, (int)Math.Round(videoH * AspectRatio));
            rect.Right = rect.Left + targetW;
        }
        else
        {
            int targetTotalH = Math.Max(minVideoH, (int)Math.Round(width / AspectRatio)) + barPx;
            if (edge is NativeMethods.WMSZ_TOPLEFT or NativeMethods.WMSZ_TOPRIGHT)
                rect.Top = rect.Bottom - targetTotalH;
            else
                rect.Bottom = rect.Top + targetTotalH;
        }

        Marshal.StructureToPtr(rect, rectPtr, false);
    }

    public void ShowAndUnlock()
    {
        if (!IsVisible)
            Show();

        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;

        if (_isLocked)
            SetLockMode(false);
        else
            NativeMethods.ApplyOverlayWindowStyles(_hwnd, false, _settings.Opacity);

        Activate();
        _trayManager?.UpdateState(true, false);
    }

    private void ToggleExpandedBrowse()
    {
        if (_isLocked) SetLockMode(false);
        _settingsFlyout?.CloseFlyout();

        if (_isExpandedBrowse)
        {
            ExitExpandedBrowse(animate: _settings.SmoothAnimations);
            ShowHudToast(Loc.T("toast.browse.off"), 1300);
        }
        else
        {
            _isExpandedBrowse = true;
            var (screenLeft, screenTop, screenWidth, screenHeight) = GetCurrentMonitorDipBounds();
            double targetW = Math.Min(940, screenWidth - 80);
            double targetH = Math.Min(580, screenHeight - 80);
            double targetX = screenLeft + (screenWidth - targetW) / 2.0;
            double targetY = screenTop + (screenHeight - targetH) / 2.0;

            GlideBounds(targetX, targetY, targetW, targetH, _settings.SmoothAnimations, () => _ = ApplyCleanVideoScriptAsync());
            ShowHudToast(Loc.T("toast.browse.on"), 1800);
        }
    }

    private void ExitExpandedBrowse(bool animate)
    {
        _isExpandedBrowse = false;
        double targetW = _settings.VideoWidth;
        double targetH = _isLocked ? _settings.VideoHeight : _settings.VideoHeight + TopBarHeight;
        var (tx, ty) = ComputeTargetPosition(_settings.Corner, targetW, targetH);

        GlideBounds(tx, ty, targetW, targetH, animate, () => _ = ApplyCleanVideoScriptAsync());
    }

    private void SetLockMode(bool locked)
    {
        _isLocked = locked;

        if (locked)
        {
            _settingsFlyout?.CloseFlyout();
            _isExpandedBrowse = false;

            TopBar.Visibility = Visibility.Collapsed;
            OuterBorder.BorderThickness = new Thickness(0);
            IsHitTestVisible = false;
            Focusable = false;
            Title = Loc.T("app.title.locked");

            double targetW = _settings.VideoWidth;
            double targetH = _settings.VideoHeight;
            var (tx, ty) = ComputeTargetPosition(_settings.Corner, targetW, targetH);

            Keyboard.ClearFocus();
            NativeMethods.ApplyOverlayWindowStyles(_hwnd, true, _settings.Opacity);
            _ = ApplyPointerBlockScriptAsync(true);

            GlideBounds(tx, ty, targetW, targetH, _settings.SmoothAnimations, () =>
            {
                NativeMethods.ApplyOverlayWindowStyles(_hwnd, true, _settings.Opacity);
                _ = ApplyCleanVideoScriptAsync();
                _ = ApplyPointerBlockScriptAsync(true);
            });
        }
        else
        {
            IsHitTestVisible = true;
            Focusable = true;
            TopBar.Visibility = Visibility.Visible;
            OuterBorder.BorderThickness = new Thickness(1);
            Title = Loc.T("app.title");

            double targetW = _settings.VideoWidth;
            double targetH = _settings.VideoHeight + TopBarHeight;
            var (tx, ty) = ComputeTargetPosition(_settings.Corner, targetW, targetH);

            NativeMethods.ApplyOverlayWindowStyles(_hwnd, false, _settings.Opacity);
            _ = ApplyPointerBlockScriptAsync(false);
            GlideBounds(tx, ty, targetW, targetH, _settings.SmoothAnimations, () =>
            {
                _ = ApplyCleanVideoScriptAsync();
            });
        }

        _trayManager?.UpdateState(IsVisible, _isLocked);

        ShowHudToast(
            _isLocked
                ? Loc.T("toast.locked").Replace("{key}", LockKeyText)
                : Loc.T("toast.unlocked"),
            durationMs: _isLocked ? 3000 : 1500);
    }

    private void ToggleVisibility()
    {
        if (IsVisible)
        {
            _settingsFlyout?.CloseFlyout();
            Hide();
            _trayManager?.UpdateState(false, _isLocked);
            ShowHudToast(Loc.T("toast.hidden"));
        }
        else
        {
            Show();
            NativeMethods.ApplyOverlayWindowStyles(_hwnd, _isLocked, _settings.Opacity);
            _trayManager?.UpdateState(true, _isLocked);
            ShowHudToast(Loc.T("toast.shown"), 1300);
        }
    }

    private (double left, double top, double width, double height) GetCurrentMonitorDipBounds()
    {
        var screen = _hwnd != IntPtr.Zero
            ? Screen.FromHandle(_hwnd)
            : Screen.PrimaryScreen ?? Screen.AllScreens[0];

        var bounds = screen.Bounds;

        double scaleX = 1.0;
        double scaleY = 1.0;
        var source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget != null)
        {
            scaleX = source.CompositionTarget.TransformFromDevice.M11;
            scaleY = source.CompositionTarget.TransformFromDevice.M22;
        }

        return (bounds.Left * scaleX, bounds.Top * scaleY, bounds.Width * scaleX, bounds.Height * scaleY);
    }

    private (double x, double y) ComputeTargetPosition(OverlayCorner corner, double winW, double winH)
    {
        if (corner == OverlayCorner.Custom && _settings.Left >= 0 && _settings.Top >= 0)
            return (_settings.Left, _settings.Top);

        var (screenLeft, screenTop, screenWidth, screenHeight) = GetCurrentMonitorDipBounds();
        double margin = _settings.ScreenMargin;

        return corner switch
        {
            OverlayCorner.TopLeft => (screenLeft + margin, screenTop + margin),
            OverlayCorner.BottomLeft => (screenLeft + margin, screenTop + screenHeight - winH - margin),
            OverlayCorner.BottomRight => (screenLeft + screenWidth - winW - margin, screenTop + screenHeight - winH - margin),
            _ => (screenLeft + screenWidth - winW - margin, screenTop + margin)
        };
    }

    private void GlideBounds(double x, double y, double w, double h, bool animate, Action? onCompleted = null)
    {
        _suppressSizeSave = true;

        void Finish()
        {
            _suppressSizeSave = false;
            if (_settingsFlyout?.IsVisible == true)
                _settingsFlyout.RepositionNear(this);
            onCompleted?.Invoke();
        }

        if (animate && _isInitialized)
        {
            _animator.GlideTo(x, y, w, h, durationMs: 225, onCompleted: Finish);
        }
        else
        {
            _animator.Cancel();
            Left = x;
            Top = y;
            Width = w;
            Height = h;
            Finish();
        }
    }

    private void SnapToCorner(OverlayCorner corner, bool showToast, bool animate)
    {
        _settings.Corner = corner;

        double winW = _settings.VideoWidth;
        double winH = _isLocked ? _settings.VideoHeight : _settings.VideoHeight + TopBarHeight;
        var (tx, ty) = ComputeTargetPosition(corner, winW, winH);

        _settings.Left = tx;
        _settings.Top = ty;
        _settings.ScheduleSave();

        GlideBounds(tx, ty, winW, winH, animate);

        if (showToast)
        {
            string label = corner switch
            {
                OverlayCorner.TopLeft => Loc.T("toast.corner.tl"),
                OverlayCorner.TopRight => Loc.T("toast.corner.tr"),
                OverlayCorner.BottomLeft => Loc.T("toast.corner.bl"),
                OverlayCorner.BottomRight => Loc.T("toast.corner.br"),
                _ => Loc.T("toast.corner.tr")
            };
            _toastWindow.ShowToast(label, tx, ty, winW, 1300);
        }
    }

    private void ApplyVideoSizePreset(double videoWidth, double videoHeight, bool animate)
    {
        _settings.VideoWidth = videoWidth;
        _settings.VideoHeight = videoHeight;

        double winH = _isLocked ? videoHeight : videoHeight + TopBarHeight;
        var (tx, ty) = ComputeTargetPosition(_settings.Corner, videoWidth, winH);

        _settings.Left = tx;
        _settings.Top = ty;
        _settings.ScheduleSave();

        GlideBounds(tx, ty, videoWidth, winH, animate);
        _toastWindow.ShowToast($"{Loc.T("toast.size")}: {(int)videoWidth} × {(int)videoHeight}", tx, ty, videoWidth, 1300);
    }

    private void SetOpacityLive(double value)
    {
        double clamped = Math.Clamp(value, 0.30, 1.0);
        _settings.Opacity = clamped;
        NativeMethods.UpdateOpacityFast(_hwnd, _isLocked, clamped);
        _settings.ScheduleSave();
    }

    private void AdjustOpacity(double delta)
    {
        double next = Math.Clamp(Math.Round(_settings.Opacity + delta, 2), 0.30, 1.0);
        SetOpacityLive(next);
        _settingsFlyout?.SyncState(_settings);
        ShowHudToast($"{Loc.T("toast.opacity")}: {Math.Round(next * 100)}%", 1300);
    }

    private void SetVolumeLive(int volumePercent)
    {
        int clamped = Math.Clamp(volumePercent, 0, 100);
        _settings.Volume = clamped;
        _settings.ScheduleSave();
        if (WebView.CoreWebView2 != null)
            _ = WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.SetVolumeScript(clamped));
    }

    private void AdjustVolume(int delta)
    {
        int next = Math.Clamp(_settings.Volume + delta, 0, 100);
        SetVolumeLive(next);
        _settingsFlyout?.SyncState(_settings);
        ShowHudToast($"{Loc.T("toast.volume")}: {next}%", 1200);
    }

    private void SetPlaybackSpeedLive(double speed)
    {
        double clamped = Math.Clamp(speed, 0.5, 2.0);
        _settings.PlaybackSpeed = clamped;
        _settings.ScheduleSave();
        _settingsFlyout?.SyncState(_settings);
        if (WebView.CoreWebView2 != null)
            _ = WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.SetPlaybackSpeedScript(clamped));
        ShowHudToast($"{Loc.T("toast.speed")}: {clamped:0.##}x", 1200);
    }

    private void SetVideoOnlyMode(bool enabled)
    {
        _settings.VideoOnlyMode = enabled;
        _settings.ScheduleSave();
        _ = ApplyCleanVideoScriptAsync();
        ShowHudToast(enabled ? Loc.T("toast.videoonly.on") : Loc.T("toast.videoonly.off"), 1400);
    }

    private void SetAutoSkipAds(bool enabled)
    {
        _settings.AutoSkipAds = enabled;
        _settings.ScheduleSave();
        _ = ApplyCleanVideoScriptAsync();
        ShowHudToast(enabled ? Loc.T("toast.autoskip.on") : Loc.T("toast.autoskip.off"), 1400);
    }

    private async Task TogglePlayPauseAsync()
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            var result = await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.TogglePlayPauseScript);
            if (result.Contains("PLAYING", StringComparison.Ordinal))
                ShowHudToast(Loc.T("toast.playing"), 1200);
            else if (result.Contains("PAUSED", StringComparison.Ordinal))
                ShowHudToast(Loc.T("toast.paused"), 1200);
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
                ShowHudToast(Loc.T("toast.muted"), 1200);
            else if (result.Contains("UNMUTED", StringComparison.Ordinal))
                ShowHudToast(Loc.T("toast.unmuted"), 1200);
        }
        catch { }
    }

    private async Task SeekVideoAsync(int seconds)
    {
        if (WebView.CoreWebView2 == null) return;
        try
        {
            await WebView.CoreWebView2.ExecuteScriptAsync(YouTubeHelper.SeekScript(seconds));
            string unit = Loc.IsTurkish ? "sn" : "s";
            ShowHudToast(seconds > 0 ? $"+{seconds}{unit}" : $"{seconds}{unit}", 1100);
        }
        catch { }
    }

    private void ShowHudToast(string message, int durationMs = 2000)
    {
        _toastWindow.ShowToast(message, Left, Top, ActualWidth > 0 ? ActualWidth : Width, durationMs);
    }

    private void NavigateFromUrlBox()
    {
        if (WebView.CoreWebView2 == null) return;
        string url = YouTubeHelper.NormalizeInputToUrl(UrlTextBox.Text);
        _settings.LastUrl = url;
        _settings.ScheduleSave();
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
            if (_isExpandedBrowse)
            {
                ExitExpandedBrowse(animate: _settings.SmoothAnimations);
                return;
            }

            var nextCorner = _settings.Corner == OverlayCorner.TopRight
                ? OverlayCorner.TopLeft
                : OverlayCorner.TopRight;
            SnapToCorner(nextCorner, showToast: true, animate: _settings.SmoothAnimations);
            return;
        }

        if (e.ButtonState == MouseButtonState.Pressed)
        {
            try
            {
                _animator.Cancel();
                _settingsFlyout?.CloseFlyout();
                DragMove();
                if (!_isExpandedBrowse)
                {
                    _settings.Corner = OverlayCorner.Custom;
                    _settings.Left = Left;
                    _settings.Top = Top;
                    _settings.ScheduleSave();
                }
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
        WebView.CoreWebView2?.Navigate(YouTubeHelper.YouTubeHomeUrl);
    }

    private void SignInBtn_Click(object sender, RoutedEventArgs e) => OpenSignInWindow();

    private void ExpandBtn_Click(object sender, RoutedEventArgs e) => ToggleExpandedBrowse();

    private void SnapTopLeft_Click(object sender, RoutedEventArgs e)
    {
        if (_isExpandedBrowse) ExitExpandedBrowse(animate: false);
        SnapToCorner(OverlayCorner.TopLeft, showToast: true, animate: _settings.SmoothAnimations);
    }

    private void SnapTopRight_Click(object sender, RoutedEventArgs e)
    {
        if (_isExpandedBrowse) ExitExpandedBrowse(animate: false);
        SnapToCorner(OverlayCorner.TopRight, showToast: true, animate: _settings.SmoothAnimations);
    }

    private void SettingsBtn_Click(object sender, RoutedEventArgs e)
    {
        if (_settingsFlyout == null) return;

        if (_settingsFlyout.IsVisible || (DateTime.UtcNow - _settingsFlyout.LastClosedUtc).TotalMilliseconds < 260)
        {
            _settingsFlyout.CloseFlyout();
            return;
        }

        _settingsFlyout.ShowNear(this, _settings);
    }

    private void LockBtn_Click(object sender, RoutedEventArgs e) => ToggleLockRequested();

    private void HideBtn_Click(object sender, RoutedEventArgs e) => ToggleVisibility();

    private void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

    private void MainWindow_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (!_isInitialized || _suppressSizeSave || _isLocked || _isExpandedBrowse || _animator.IsAnimating) return;

        double vidH = Math.Max(158, ActualHeight - TopBarHeight);
        _settings.VideoWidth = Math.Clamp(ActualWidth, 280, 1400);
        _settings.VideoHeight = Math.Clamp(vidH, 158, 900);
        _settings.ScheduleSave();
    }

    private void MainWindow_LocationChanged(object? sender, EventArgs e)
    {
        if (!_isInitialized || _isExpandedBrowse || _animator.IsAnimating) return;
        _settings.Left = Left;
        _settings.Top = Top;
    }

    private void MainWindow_Closing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        _animator.Cancel();
        _settings.SaveImmediate();
    }

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        _topMostTimer.Stop();
        _animator.Cancel();
        UnregisterAllHotKeys();
        _hwndSource?.RemoveHook(WndProc);
        _trayManager?.Dispose();
        _settingsFlyout?.Close();
        _toastWindow.Close();
        WebView.Dispose();
    }
}
