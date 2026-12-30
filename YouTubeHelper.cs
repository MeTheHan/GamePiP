using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace GamePiP;

internal static class YouTubeHelper
{
    public const string DesktopChromeUserAgent =
        "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/134.0.0.0 Safari/537.36 Edg/134.0.0.0";

    public const string GoogleSignInUrl =
        "https://accounts.google.com/ServiceLogin?service=youtube&uilel=3&passive=true&continue=https%3A%2F%2Fwww.youtube.com%2Fsignin%3Faction_handle_signin%3Dtrue%26app%3Ddesktop%26next%3Dhttps%253A%252F%252Fwww.youtube.com%252F";

    public const string YouTubeHomeUrl = "https://www.youtube.com";
    public const string TwitchHomeUrl = "https://www.twitch.tv";
    public const string KickHomeUrl = "https://kick.com";

    private static readonly Regex VideoIdRegex = new(@"^[a-zA-Z0-9_-]{11}$", RegexOptions.Compiled);

    public static string NormalizeInputToUrl(string input)
    {
        var trimmed = (input ?? string.Empty).Trim();
        if (string.IsNullOrEmpty(trimmed))
            return YouTubeHomeUrl;

        if (VideoIdRegex.IsMatch(trimmed))
            return $"https://www.youtube.com/watch?v={trimmed}";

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
    /// Event-driven Pure Video / Pure Stream injector for YouTube, Twitch, and Kick.
    /// Keeps homepages & browse directories completely usable while pinning active videos/streams edge-to-edge.
    /// </summary>
    public static string GetCleanModeScript(bool videoOnlyEnabled, bool autoSkipAds, int volumePercent, double playbackSpeed)
    {
        string videoOnlyLit = videoOnlyEnabled ? "true" : "false";
        string autoSkipLit = autoSkipAds ? "true" : "false";
        double volNormalized = Math.Clamp(volumePercent / 100.0, 0.0, 1.0);
        string volLit = volNormalized.ToString("0.##", CultureInfo.InvariantCulture);
        string speedLit = Math.Clamp(playbackSpeed, 0.5, 2.0).ToString("0.##", CultureInfo.InvariantCulture);

        return $$"""
        (function() {
            window.__gamePipVideoOnly = {{videoOnlyLit}};
            window.__gamePipAutoSkip = {{autoSkipLit}};
            window.__gamePipVolume = {{volLit}};
            window.__gamePipSpeed = {{speedLit}};

            function ensureStyleTag() {
                let style = document.getElementById('gamepip-clean-style');
                if (!style) {
                    style = document.createElement('style');
                    style.id = 'gamepip-clean-style';
                    (document.head || document.documentElement).appendChild(style);
                }
                return style;
            }

            function detectCleanPlatform() {
                const host = location.hostname.toLowerCase();
                const path = location.pathname.toLowerCase();

                if (host.includes('youtube.com')) {
                    if (path === '/watch' || path.startsWith('/live/')) return 'youtube';
                    return 'none';
                }

                if (host.includes('twitch.tv')) {
                    const seg = path.replace(/^\/+|\/+$/g, '').split('/')[0] || '';
                    const reserved = ['', 'directory', 'downloads', 'jobs', 'turbo', 'settings', 'subscriptions', 'inventory', 'wallet', 'search', 'login', 'signup', 'p'];
                    if (seg && !reserved.includes(seg)) return 'twitch';
                    return 'none';
                }

                if (host.includes('kick.com')) {
                    const seg = path.replace(/^\/+|\/+$/g, '').split('/')[0] || '';
                    const reserved = ['', 'browse', 'categories', 'following', 'dashboard', 'settings', 'search', 'transactions', 'subscriptions', 'auth'];
                    if (seg && !reserved.includes(seg)) return 'kick';
                    return 'none';
                }

                return 'none';
            }

            function applyMediaSettings() {
                const v = document.querySelector('video');
                if (!v) return;
                if (typeof window.__gamePipVolume === 'number' && Math.abs(v.volume - window.__gamePipVolume) > 0.02) {
                    v.volume = window.__gamePipVolume;
                }
                if (typeof window.__gamePipSpeed === 'number' && !location.hostname.includes('twitch.tv') && !location.hostname.includes('kick.com')) {
                    if (Math.abs(v.playbackRate - window.__gamePipSpeed) > 0.02) {
                        v.playbackRate = window.__gamePipSpeed;
                    }
                }
            }

            function trySkipAd() {
                if (!window.__gamePipAutoSkip || !location.hostname.includes('youtube.com')) return;
                const skipBtn = document.querySelector('.ytp-skip-ad-button, .ytp-ad-skip-button, .ytp-ad-skip-button-modern');
                if (skipBtn && skipBtn.offsetParent !== null) {
                    skipBtn.click();
                }
            }

            function applyGamePipLayout() {
                const style = ensureStyleTag();
                const platform = window.__gamePipVideoOnly ? detectCleanPlatform() : 'none';
                if (style.dataset.mode !== platform) {
                    style.dataset.mode = platform;

                    if (platform === 'youtube') {
                        style.textContent = `
                            html, body { overflow: hidden !important; background: #000 !important; margin: 0 !important; padding: 0 !important; }
                            #masthead-container, ytd-masthead, #secondary, #below, #comments, #guide,
                            tp-yt-app-drawer, ytd-mini-guide-renderer, ytd-merch-shelf-renderer,
                            #chat-container, ytd-live-chat-frame { display: none !important; }
                            #page-manager, ytd-watch-flexy, ytd-app, #content, #columns, #primary, #primary-inner {
                                margin: 0 !important; padding: 0 !important; transform: none !important; contain: none !important;
                            }
                            #full-bleed-container, #player-theater-container, #player, #player-container,
                            #player-container-outer, #player-container-inner, #ytd-player, #movie_player {
                                position: fixed !important; top: 0 !important; left: 0 !important;
                                width: 100vw !important; height: 100vh !important; min-height: 100vh !important;
                                max-width: 100vw !important; max-height: 100vh !important;
                                margin: 0 !important; padding: 0 !important; z-index: 999999 !important; background: #000 !important;
                            }
                            .html5-video-container, video.html5-main-video {
                                width: 100vw !important; height: 100vh !important; left: 0 !important; top: 0 !important; object-fit: contain !important;
                            }
                            .ytp-chrome-bottom { width: calc(100vw - 24px) !important; left: 12px !important; }
                            .ytp-fullscreen-button, .ytp-size-button, .ytp-miniplayer-button { display: none !important; }
                        `;
                    } else if (platform === 'twitch') {
                        style.textContent = `
                            html, body { overflow: hidden !important; background: #000 !important; margin: 0 !important; padding: 0 !important; }
                            nav.top-nav, .side-nav, .right-column, .channel-root__right-column,
                            .channel-info-content, .home-header-sticky, [data-a-target="right-column-chat-bar"] {
                                display: none !important;
                            }
                            .persistent-player, .video-player, .video-player__container {
                                position: fixed !important; top: 0 !important; left: 0 !important;
                                width: 100vw !important; height: 100vh !important; max-height: 100vh !important;
                                z-index: 999999 !important; background: #000 !important;
                            }
                            video { width: 100vw !important; height: 100vh !important; object-fit: contain !important; }
                        `;
                    } else if (platform === 'kick') {
                        style.textContent = `
                            html, body { overflow: hidden !important; background: #000 !important; margin: 0 !important; padding: 0 !important; }
                            nav, header, aside, #channel-chatroom, [data-testid="chatroom"], .chatroom-container {
                                display: none !important;
                            }
                            #video-player, .video-js, [data-testid="video-player"], video {
                                position: fixed !important; top: 0 !important; left: 0 !important;
                                width: 100vw !important; height: 100vh !important; max-height: 100vh !important;
                                z-index: 999999 !important; background: #000 !important; object-fit: contain !important;
                            }
                        `;
                    } else {
                        style.textContent = `
                            ::-webkit-scrollbar { width: 6px; height: 6px; }
                            ::-webkit-scrollbar-track { background: #0f1117; }
                            ::-webkit-scrollbar-thumb { background: #334155; border-radius: 3px; }
                        `;
                    }

                    requestAnimationFrame(() => window.dispatchEvent(new Event('resize')));
                }

                applyMediaSettings();
                trySkipAd();
            }

            if (!window.__gamePipHooked) {
                window.__gamePipHooked = true;
                window.addEventListener('yt-navigate-finish', applyGamePipLayout);
                window.addEventListener('yt-page-data-updated', applyGamePipLayout);
                window.addEventListener('popstate', applyGamePipLayout);

                // Also catch SPA pushState navigations on Twitch & Kick
                const origPush = history.pushState;
                history.pushState = function() {
                    const res = origPush.apply(this, arguments);
                    setTimeout(applyGamePipLayout, 180);
                    return res;
                };

                if (location.hostname.includes('youtube.com')) {
                    const adObs = new MutationObserver(() => trySkipAd());
                    const attachObserver = () => {
                        const player = document.getElementById('movie_player');
                        if (player && !player.__gamePipObserved) {
                            player.__gamePipObserved = true;
                            adObs.observe(player, { childList: true, subtree: true });
                        }
                    };
                    window.addEventListener('yt-navigate-finish', attachObserver);
                    attachObserver();
                }
            }

            applyGamePipLayout();
        })();
        """;
    }

    public static string SetVolumeScript(int volumePercent)
    {
        double v = Math.Clamp(volumePercent / 100.0, 0.0, 1.0);
        string lit = v.ToString("0.##", CultureInfo.InvariantCulture);
        return $$"""
        (function() {
            window.__gamePipVolume = {{lit}};
            const v = document.querySelector('video');
            if (v) { v.volume = {{lit}}; if ({{lit}} > 0 && v.muted) v.muted = false; }
        })();
        """;
    }

    public static string SetPlaybackSpeedScript(double speed)
    {
        double clamped = Math.Clamp(speed, 0.5, 2.0);
        string lit = clamped.ToString("0.##", CultureInfo.InvariantCulture);
        return $$"""
        (function() {
            window.__gamePipSpeed = {{lit}};
            const v = document.querySelector('video');
            if (v) v.playbackRate = {{lit}};
        })();
        """;
    }

    public const string CheckLoggedInScript = """
        (function() {
            if (!location.hostname.includes('youtube.com')) return 'OTHER';
            const avatar = document.querySelector('#avatar-btn, button#avatar-btn, img#img.yt-img-shadow[alt="Avatar image"]');
            return avatar ? 'LOGGED_IN' : 'LOGGED_OUT';
        })();
        """;

    public static string SetPointerBlockScript(bool locked, string unlockKeyDisplay)
    {
        string enabled = locked ? "true" : "false";
        string escapedKey = (unlockKeyDisplay ?? string.Empty)
            .Replace("\\", "\\\\")
            .Replace("'", "\\'");

        return $$"""
        (function() {
            let s = document.getElementById('gamepip-lock-style');
            let hint = document.getElementById('gamepip-unlock-hint');
            if ({{enabled}}) {
                if (!s) {
                    s = document.createElement('style');
                    s.id = 'gamepip-lock-style';
                    (document.head || document.documentElement).appendChild(s);
                }
                s.textContent = 'html, body, * { pointer-events: none !important; user-select: none !important; cursor: default !important; }';
                if (document.activeElement && document.activeElement.blur) document.activeElement.blur();

                if (!hint) {
                    hint = document.createElement('div');
                    hint.id = 'gamepip-unlock-hint';
                    hint.style.cssText = [
                        'position:fixed',
                        'right:6px',
                        'bottom:5px',
                        'z-index:2147483647',
                        'font:600 9.5px/1.1 Consolas,"Segoe UI",sans-serif',
                        'color:rgba(248,250,252,0.52)',
                        'background:rgba(10,13,20,0.42)',
                        'border:1px solid rgba(255,255,255,0.09)',
                        'border-radius:4px',
                        'padding:2px 5px',
                        'letter-spacing:0.3px',
                        'pointer-events:none',
                        'user-select:none'
                    ].join('!important;') + '!important;';
                    (document.body || document.documentElement).appendChild(hint);
                }
                hint.textContent = '{{escapedKey}}';
            } else {
                if (s) s.remove();
                if (hint) hint.remove();
            }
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
