using System;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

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
    public bool VideoOnlyMode { get; set; } = true;
    public int ScreenMargin { get; set; } = 16;

    public static string AppDataFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GamePiP");

    public static string SettingsFilePath => Path.Combine(AppDataFolder, "settings.json");

    public static string WebViewProfileFolder => Path.Combine(AppDataFolder, "WebView2Profile");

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
                    loaded.VideoWidth = Math.Clamp(loaded.VideoWidth, 280, 1400);
                    loaded.VideoHeight = Math.Clamp(loaded.VideoHeight, 158, 900);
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

    /// <summary>
    /// Debounced background save so dragging, resizing, or sliding opacity never touches disk on the UI thread.
    /// </summary>
    public void ScheduleSave(int delayMs = 450)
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
            catch (OperationCanceledException)
            {
                // Superseded by newer change
            }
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
            catch
            {
                // Ignore transient write errors
            }
        }
    }
}
