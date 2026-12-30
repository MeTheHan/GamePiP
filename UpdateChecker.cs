using System;
using System.Diagnostics;
using System.Net.Http;
using System.Reflection;
using System.Text.Json;
using System.Threading.Tasks;

namespace GamePiP;

public sealed record UpdateInfo(string LatestVersion, string ReleaseUrl);

internal static class UpdateChecker
{
    private const string LatestReleaseApiUrl = "https://api.github.com/repos/MeTheHan/GamePiP/releases/latest";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(5)
    };

    static UpdateChecker()
    {
        Http.DefaultRequestHeaders.UserAgent.ParseAdd("GamePiP-UpdateCheck/2.3");
        Http.DefaultRequestHeaders.Accept.ParseAdd("application/vnd.github+json");
    }

    public static Version CurrentVersion =>
        Assembly.GetExecutingAssembly().GetName().Version ?? new Version(2, 3, 0);

    public static async Task<UpdateInfo?> CheckForUpdateAsync()
    {
        try
        {
            using var resp = await Http.GetAsync(LatestReleaseApiUrl).ConfigureAwait(false);
            if (!resp.IsSuccessStatusCode) return null;

            var json = await resp.Content.ReadAsStringAsync().ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            if (!root.TryGetProperty("tag_name", out var tagProp)) return null;
            string tag = (tagProp.GetString() ?? string.Empty).Trim();
            string cleanVer = tag.TrimStart('v', 'V');

            if (!Version.TryParse(cleanVer, out var latest)) return null;

            var cur = CurrentVersion;
            var normalizedCur = new Version(cur.Major, Math.Max(0, cur.Minor), Math.Max(0, cur.Build));
            var normalizedLatest = new Version(latest.Major, Math.Max(0, latest.Minor), Math.Max(0, latest.Build));

            if (normalizedLatest <= normalizedCur) return null;

            string htmlUrl = root.TryGetProperty("html_url", out var urlProp)
                ? (urlProp.GetString() ?? "https://github.com/MeTheHan/GamePiP/releases/latest")
                : "https://github.com/MeTheHan/GamePiP/releases/latest";

            return new UpdateInfo(tag.StartsWith('v') ? tag : $"v{cleanVer}", htmlUrl);
        }
        catch
        {
            // Silently ignore offline / rate-limit / timeout errors
            return null;
        }
    }

    public static void OpenReleasePage(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = url,
                UseShellExecute = true
            });
        }
        catch { }
    }
}
