using System;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.Wpf;

namespace GamePiP;

/// <summary>
/// Spacious, centered desktop browser window sharing the exact same WebView2 profile as MainWindow.
/// Makes Google / YouTube Sign-In (including 2FA, Passkey, and Brand Account selection) effortless.
/// </summary>
public sealed class SignInWindow : Window
{
    private readonly CoreWebView2Environment _sharedEnvironment;
    private readonly WebView2 _webView;
    private readonly TextBlock _statusText;
    private readonly Border _statusDot;
    private bool _autoClosing;

    public bool SignedInSuccessfully { get; private set; }

    public SignInWindow(CoreWebView2Environment sharedEnvironment, Window owner)
    {
        _sharedEnvironment = sharedEnvironment;
        Owner = owner;
        Title = "GamePiP — Google / YouTube Hesabına Giriş";
        Width = 960;
        Height = 700;
        MinWidth = 680;
        MinHeight = 520;
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        Background = BrushFromHex("#0B0D13");
        Topmost = true;

        var layout = new Grid();
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(48) });
        layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });

        // Top info & Done bar
        var header = new Border
        {
            Background = BrushFromHex("#121622"),
            BorderBrush = BrushFromHex("#252D42"),
            BorderThickness = new Thickness(0, 0, 0, 1),
            Padding = new Thickness(14, 0, 14, 0)
        };

        var headerGrid = new Grid();
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

        var leftStack = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
        _statusDot = new Border
        {
            Width = 8,
            Height = 8,
            CornerRadius = new CornerRadius(4),
            Background = BrushFromHex("#F59E0B"),
            Margin = new Thickness(0, 0, 9, 0),
            VerticalAlignment = VerticalAlignment.Center
        };
        _statusText = new TextBlock
        {
            Text = "Google / YouTube hesabınıza giriş yapın — oturumunuz otomatik olarak overlay ile senkronlanır.",
            Foreground = BrushFromHex("#E2E8F0"),
            FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
            FontSize = 12,
            VerticalAlignment = VerticalAlignment.Center
        };
        leftStack.Children.Add(_statusDot);
        leftStack.Children.Add(_statusText);
        headerGrid.Children.Add(leftStack);

        var doneBtn = new System.Windows.Controls.Button
        {
            Content = "Giriş Tamamlandı — Overlay'e Dön",
            Height = 30,
            Padding = new Thickness(12, 0, 12, 0),
            Style = (Style)System.Windows.Application.Current.FindResource("HudPrimaryButton"),
            Background = BrushFromHex("#16A34A"),
            VerticalAlignment = VerticalAlignment.Center
        };
        doneBtn.Click += (_, _) =>
        {
            SignedInSuccessfully = true;
            Close();
        };
        Grid.SetColumn(doneBtn, 1);
        headerGrid.Children.Add(doneBtn);
        header.Child = headerGrid;
        layout.Children.Add(header);

        // WebView2 sharing the main overlay's cookie/profile jar
        _webView = new WebView2
        {
            DefaultBackgroundColor = System.Drawing.Color.FromArgb(255, 11, 13, 19)
        };
        Grid.SetRow(_webView, 1);
        layout.Children.Add(_webView);

        Content = layout;

        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            NativeMethods.EnableRoundedCorners(hwnd);
        };

        Loaded += async (_, _) => await InitializeAsync();
        Closed += (_, _) => _webView.Dispose();
    }

    private async Task InitializeAsync()
    {
        try
        {
            await _webView.EnsureCoreWebView2Async(_sharedEnvironment);
            var core = _webView.CoreWebView2;

            // Standard Desktop Edge User-Agent so Google never flags WebView as unsupported
            core.Settings.UserAgent = YouTubeHelper.DesktopChromeUserAgent;
            core.Settings.AreDefaultContextMenusEnabled = true;
            core.Settings.IsStatusBarEnabled = false;

            core.NavigationCompleted += async (_, args) =>
            {
                if (!args.IsSuccess || _autoClosing) return;

                string src = core.Source ?? string.Empty;
                if (src.Contains("youtube.com", StringComparison.OrdinalIgnoreCase) &&
                    !src.Contains("accounts.google.com", StringComparison.OrdinalIgnoreCase))
                {
                    // Check if user is now signed in on YouTube
                    await Task.Delay(700);
                    try
                    {
                        var check = await core.ExecuteScriptAsync(YouTubeHelper.CheckLoggedInScript);
                        if (check.Contains("LOGGED_IN", StringComparison.Ordinal))
                        {
                            _autoClosing = true;
                            SignedInSuccessfully = true;
                            _statusDot.Background = BrushFromHex("#22C55E");
                            _statusText.Text = "Giriş başarılı! Overlay güncelleniyor...";
                            await Task.Delay(850);
                            Close();
                        }
                    }
                    catch { }
                }
            };

            core.Navigate(YouTubeHelper.GoogleSignInUrl);
        }
        catch (Exception ex)
        {
            _statusText.Text = $"Giriş penceresi başlatılamadı: {ex.Message}";
        }
    }

    private static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
