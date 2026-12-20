using System;
using System.Text.RegularExpressions;

namespace GamePiP;

internal static class YouTubeHelper
{
    private static readonly Regex VideoIdRegex = new(@"^[a-zA-Z0-9_-]{11}$", RegexOptions.Compiled);

    /// <summary>
    /// Normalizes user input (YouTube URL, youtu.be link, Shorts, bare video ID, search query, or any web URL).
    /// </summary>
    public static string NormalizeInputToUrl(string input)
    {
        var trimmed = (input ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
            return "https://www.youtube.com";

        // Bare 11-char YouTube Video ID
        if (VideoIdRegex.IsMatch(trimmed))
            return $"https://www.youtube.com/watch?v={trimmed}";

        // Add https if user pasted domain without scheme
        if (!trimmed.Contains("://", StringComparison.Ordinal))
        {
            if (trimmed.Contains('.') && !trimmed.Contains(' '))
                trimmed = "https://" + trimmed;
            else
                return "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(trimmed);
        }

        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            // Convert youtu.be/ID into standard youtube.com/watch?v=ID so our clean video mode & login work consistently
            if (uri.Host.Equals("youtu.be", StringComparison.OrdinalIgnoreCase))
            {
                var id = uri.AbsolutePath.Trim('/');
                if (!string.IsNullOrEmpty(id))
                {
                    var query = uri.Query;
                    return string.IsNullOrEmpty(query)
                        ? $"https://www.youtube.com/watch?v={id}"
                        : $"https://www.youtube.com/watch?v={id}&{query.TrimStart('?')}";
                }
            }

            return uri.ToString();
        }

        return "https://www.youtube.com/results?search_query=" + Uri.EscapeDataString(trimmed);
    }

    /// <summary>
    /// Script injected on every YouTube document to toggle pure full-viewport video mode on /watch and /live pages
    /// while leaving YouTube homepage and search completely browsable.
    /// </summary>
    public static string GetCleanModeScript(bool enabled)
    {
        string enabledLiteral = enabled ? "true" : "false";
        return $$"""
        (function() {
            window.__gamePipVideoOnly = {{enabledLiteral}};

            function ensureStyleTag() {
                let style = document.getElementById('gamepip-clean-style');
                if (!style) {
                    style = document.createElement('style');
                    style.id = 'gamepip-clean-style';
                    (document.head || document.documentElement).appendChild(style);
                }
                return style;
            }

            function isWatchPage() {
                const host = location.hostname;
                if (!host.includes('youtube.com')) return false;
                return location.pathname === '/watch' || location.pathname.startsWith('/live/');
            }

            function applyGamePipLayout() {
                const style = ensureStyleTag();
                if (window.__gamePipVideoOnly && isWatchPage()) {
                    style.textContent = `
                        html, body {
                            overflow: hidden !important;
                            background: #000 !important;
                            margin: 0 !important;
                            padding: 0 !important;
                        }
                        #masthead-container,
                        ytd-masthead,
                        #secondary,
                        #below,
                        #comments,
                        #guide,
                        tp-yt-app-drawer,
                        ytd-mini-guide-renderer,
                        ytd-merch-shelf-renderer,
                        #chat-container,
                        ytd-live-chat-frame {
                            display: none !important;
                        }
                        #page-manager, ytd-watch-flexy, ytd-app, #content, #columns, #primary, #primary-inner {
                            margin: 0 !important;
                            padding: 0 !important;
                            transform: none !important;
                            contain: none !important;
                        }
                        #full-bleed-container,
                        #player-theater-container,
                        #player,
                        #player-container,
                        #player-container-outer,
                        #player-container-inner,
                        #ytd-player,
                        #movie_player {
                            position: fixed !important;
                            top: 0 !important;
                            left: 0 !important;
                            width: 100vw !important;
                            height: 100vh !important;
                            min-height: 100vh !important;
                            max-width: 100vw !important;
                            max-height: 100vh !important;
                            margin: 0 !important;
                            padding: 0 !important;
                            z-index: 999999 !important;
                            background: #000 !important;
                        }
                        .html5-video-container,
                        video.html5-main-video {
                            width: 100vw !important;
                            height: 100vh !important;
                            left: 0 !important;
                            top: 0 !important;
                            object-fit: contain !important;
                        }
                        .ytp-chrome-bottom {
                            width: calc(100vw - 24px) !important;
                            left: 12px !important;
                        }
                        .ytp-fullscreen-button,
                        .ytp-size-button,
                        .ytp-miniplayer-button {
                            display: none !important;
                        }
                    `;
                } else {
                    style.textContent = `
                        ::-webkit-scrollbar { width: 6px; height: 6px; }
                        ::-webkit-scrollbar-track { background: #0f1117; }
                        ::-webkit-scrollbar-thumb { background: #334155; border-radius: 3px; }
                    `;
                }

                // Trigger YouTube player resize recalculation
                window.dispatchEvent(new Event('resize'));
            }

            if (!window.__gamePipHooked) {
                window.__gamePipHooked = true;
                window.addEventListener('yt-navigate-finish', () => {
                    applyGamePipLayout();
                    setTimeout(applyGamePipLayout, 350);
                });
                let lastHref = location.href;
                setInterval(() => {
                    if (location.href !== lastHref) {
                        lastHref = location.href;
                        applyGamePipLayout();
                        setTimeout(applyGamePipLayout, 350);
                    }
                }, 500);
            }

            applyGamePipLayout();
            setTimeout(applyGamePipLayout, 400);
        })();
        """;
    }

    public const string TogglePlayPauseScript = """
        (function() {
            const v = document.querySelector('video');
            if (!v) return 'NO_VIDEO';
            if (v.paused) { v.play(); return 'PLAYING'; }
            else { v.pause(); return 'PAUSED'; }
        })();
        """;

    public const string ToggleMuteScript = """
        (function() {
            const v = document.querySelector('video');
            if (!v) return 'NO_VIDEO';
            v.muted = !v.muted;
            return v.muted ? 'MUTED' : 'UNMUTED';
        })();
        """;

    public static string SeekScript(int seconds) => $$"""
        (function() {
            const v = document.querySelector('video');
            if (!v) return 'NO_VIDEO';
            v.currentTime = Math.max(0, Math.min(v.duration || 1e9, v.currentTime + ({{seconds}})));
            return 'OK';
        })();
        """;
}
