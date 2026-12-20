using System;
using System.IO;
using System.Text.Json;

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
                    loaded.VideoWidth = Math.Clamp(loaded.VideoWidth, 240, 1280);
                    loaded.VideoHeight = Math.Clamp(loaded.VideoHeight, 135, 720);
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

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(AppDataFolder);
            var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Ignore write errors on shutdown
        }
    }
}
