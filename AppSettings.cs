using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;

namespace GamePiP;

public enum OverlayCorner
{
    TopLeft,
    TopRight,
    BottomLeft,
    BottomRight,
    Custom
}

public sealed class AppSettings
{
    private const string RunRegistryPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string RunValueName = "GamePiP";

    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private CancellationTokenSource? _saveDebounceCts;
    private readonly object _saveLock = new();

    public string LastUrl { get; set; } = "https://www.youtube.com";
    public OverlayCorner Corner { get; set; } = OverlayCorner.TopRight;
    public double Left { get; set; } = -1;
    public double Top { get; set; } = -1;
    public double VideoWidth { get; set; } = 480;
    public double VideoHeight { get; set; } = 270;
    public double Opacity { get; set; } = 1.0;
    public int Volume { get; set; } = 75;
    public double PlaybackSpeed { get; set; } = 1.0;
    public bool VideoOnlyMode { get; set; } = true;
    public bool AutoSkipAds { get; set; } = true;
    public bool LockAspectRatio { get; set; } = true;
    public bool SmoothAnimations { get; set; } = true;
    public bool EnableHelperHotkeys { get; set; } = true;
    public int ScreenMargin { get; set; } = 16;
    public string Language { get; set; } = "auto";
    public bool HasConfiguredLockHotkey { get; set; } = false;
    public uint LockHotkeyModifiers { get; set; } = NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT;
    public uint LockHotkeyVirtualKey { get; set; } = 0x4C; // L

    public HotkeyBinding GetLockHotkey() => new()
    {
        Modifiers = LockHotkeyModifiers,
        VirtualKey = LockHotkeyVirtualKey == 0 ? 0x4Cu : LockHotkeyVirtualKey
    };

    public void SetLockHotkey(HotkeyBinding binding)
    {
        LockHotkeyModifiers = binding.Modifiers;
        LockHotkeyVirtualKey = binding.VirtualKey;
        HasConfiguredLockHotkey = true;
    }

    public static string AppDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GamePiP");

    public static string SettingsFilePath => Path.Combine(AppDataFolder, "settings.json");

    public static string WebViewProfileFolder => Path.Combine(AppDataFolder, "WebView2Profile");

    public static bool GetStartWithWindows()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: false);
            var val = key?.GetValue(RunValueName) as string;
            return !string.IsNullOrWhiteSpace(val);
        }
        catch
        {
            return false;
        }
    }

    public static void SetStartWithWindows(bool enable)
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunRegistryPath, writable: true)
                         ?? Registry.CurrentUser.CreateSubKey(RunRegistryPath);
            if (key == null) return;

            if (enable)
            {
                var exePath = Environment.ProcessPath;
                if (!string.IsNullOrWhiteSpace(exePath))
                    key.SetValue(RunValueName, $"\"{exePath}\"");
            }
            else
            {
                key.DeleteValue(RunValueName, throwOnMissingValue: false);
            }
        }
        catch
        {
            // Ignore registry permission errors
        }
    }

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var json = File.ReadAllText(SettingsFilePath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded != null)
                {
                    loaded.Opacity = Math.Clamp(loaded.Opacity, 0.30, 1.0);
                    loaded.Volume = Math.Clamp(loaded.Volume, 0, 100);
                    loaded.PlaybackSpeed = Math.Clamp(loaded.PlaybackSpeed, 0.5, 2.0);
                    loaded.VideoWidth = Math.Clamp(loaded.VideoWidth, 280, 1400);
                    loaded.VideoHeight = Math.Clamp(loaded.VideoHeight, 158, 900);
                    loaded.ScreenMargin = Math.Clamp(loaded.ScreenMargin, 0, 64);
                    if (string.IsNullOrWhiteSpace(loaded.LastUrl))
                        loaded.LastUrl = "https://www.youtube.com";
                    return loaded;
                }
            }
        }
        catch
        {
            // Fallback to defaults if config is corrupted
        }

        return new AppSettings();
    }

    public void ScheduleSave(int delayMs = 400)
    {
        CancellationToken token;
        lock (_saveLock)
        {
            _saveDebounceCts?.Cancel();
            _saveDebounceCts?.Dispose();
            _saveDebounceCts = new CancellationTokenSource();
            token = _saveDebounceCts.Token;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                await Task.Delay(delayMs, token);
                if (!token.IsCancellationRequested)
                    SaveImmediate();
            }
            catch (OperationCanceledException) { }
        }, token);
    }

    public void SaveImmediate()
    {
        lock (_saveLock)
        {
            try
            {
                Directory.CreateDirectory(AppDataFolder);
                var json = JsonSerializer.Serialize(this, JsonOptions);
                File.WriteAllText(SettingsFilePath, json);
            }
            catch { }
        }
    }
}
