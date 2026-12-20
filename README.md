<div align="center">

<img src="./assets/header.svg" alt="GamePiP — Click-Through YouTube Overlay for Windows Gaming" width="100%" />

<br /><br />

<a href="https://github.com/MeTheHan/GamePiP/releases/latest">
  <img src="https://img.shields.io/badge/⬇_Download_GamePiP.exe-Latest_Release-E11D48?style=for-the-badge&logo=windows11&logoColor=white" alt="Download GamePiP.exe" />
</a>

<br /><br />

[![GitHub Stars](https://img.shields.io/github/stars/MeTheHan/GamePiP?style=flat-square&logo=github&color=E11D48&labelColor=131722)](https://github.com/MeTheHan/GamePiP/stargazers)
[![GitHub Forks](https://img.shields.io/github/forks/MeTheHan/GamePiP?style=flat-square&logo=github&color=3B82F6&labelColor=131722)](https://github.com/MeTheHan/GamePiP/network/members)
[![Latest Release](https://img.shields.io/github/v/release/MeTheHan/GamePiP?style=flat-square&color=22C55E&labelColor=131722)](https://github.com/MeTheHan/GamePiP/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-F59E0B?style=flat-square&labelColor=131722)](./LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows_10%2F11-0078D4?style=flat-square&logo=windows&logoColor=white&labelColor=131722)](#quick-start)
[![.NET 9](https://img.shields.io/badge/.NET-9.0_WPF-512BD4?style=flat-square&logo=dotnet&logoColor=white&labelColor=131722)](./GamePiP.csproj)
[![WebView2](https://img.shields.io/badge/Engine-Edge_WebView2-0078D7?style=flat-square&logo=microsoftedge&logoColor=white&labelColor=131722)](#architecture)

<br />

[Features](#features) &bull;
[See It In Action](#see-it-in-action) &bull;
[Why GamePiP?](#why-gamepip) &bull;
[Architecture](#architecture) &bull;
[Hotkeys](#global-hotkeys-reference) &bull;
[Quick Start](#quick-start)

</div>

<br />

<div align="center">
  <a href="https://github.com/MeTheHan/GamePiP/releases/latest">
    <img src="./assets/hero-banner.jpg" alt="GamePiP Hero Showcase — Floating Click-Through YouTube Overlay Over Gameplay" width="100%" />
  </a>
</div>

<br />

## See It In Action

<div align="center">
  <img src="./assets/demo.gif" alt="GamePiP Live Workflow Demo" width="100%" />
</div>

> Paste any YouTube link or browse right inside the corner window, press **`Ctrl + Alt + L`** to hide all chrome and engage full click-through mode, snap between corners with **`Ctrl + Alt + 1–4`**, and control playback or opacity live without ever Alt-Tabbing out of your match.

---

## Why GamePiP?

Standard browser Picture-in-Picture breaks down the moment you launch a game like **Rocket League** or **Fortnite**: it drops behind the game window on focus change, steals mouse clicks near the corner, lacks click-through or opacity hotkeys, and cannot be controlled without Alt-Tabbing. Meanwhile, DirectX DLL overlay injectors trigger **Easy Anti-Cheat** / **Vanguard** bans, and Electron-based overlays burn hundreds of megabytes of RAM in the background.

**GamePiP** solves this cleanly using native **Win32 window styles** (`WS_EX_TOPMOST`, `WS_EX_TRANSPARENT`, `WS_EX_NOACTIVATE`, `LWA_ALPHA`) paired with Windows' built-in hardware-accelerated **Edge WebView2** runtime.

| Capability | **GamePiP** | Browser PiP (Chrome / Edge) | DirectX / DLL Injectors | Electron Overlay Apps |
| :--- | :---: | :---: | :---: | :---: |
| **Stays on top of Borderless Fullscreen games** | **Yes** (1.5s lightweight TopMost watchdog) | Unreliable / drops behind | Yes | Partial |
| **True Click-Through (Zero Focus Steal)** | **Yes** (`WS_EX_TRANSPARENT`) | No (steals game focus) | Yes | Limited |
| **100% Anti-Cheat Safe (EAC / Fortnite / RL)** | **Yes** (Zero DLL injection) | Yes | **Ban risk** | Yes |
| **Pure Video Mode (No Embed Restrictions)** | **Yes** (Real YouTube + CSS lock) | Partial | N/A | Often blocked by embeds |
| **In-Game Global Hotkeys (Corner / Play / Opacity)** | **Yes** (12 Win32 hotkeys) | No | Varies | Partial |
| **Runtime Footprint** | **Lightweight** (Native WPF + system WebView2) | Full browser required | Low | Heavy (~250–400 MB RAM) |

---

## Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>🔒 Mouse-Proof Lock &amp; Never-Stuck Unlock</h3>
      Locking collapses all chrome to <code>0px</code> and enables Win32 <code>WS_EX_TRANSPARENT</code> so mouse movement and clicks pass 100% straight to your game. Forgot the hotkey? Just <b>click GamePiP on the Taskbar</b>, <b>single-click the Tray icon</b>, or re-open <code>GamePiP.exe</code> to unlock instantly.
    </td>
    <td width="50%" valign="top">
      <h3>🎬 1-Click Google Sign-In, Browse Mode &amp; Auto-Skip Ads</h3>
      Signing in inside a tiny corner box is painful — click the <b>Account icon</b> (or YouTube's own Sign-In button) to open a roomy desktop <code>SignInWindow</code> that shares your profile cookies and auto-syncs on completion. Expand to a <code>940×580</code> browse window anytime, adjust video volume directly, and let <b>Auto-Skip Ads</b> click YouTube's skip button automatically mid-match.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>📐 Vsync-Locked Glide Animations, Custom Controls &amp; EN/TR UI</h3>
      Corner snaps (<code>Ctrl+Alt+1–4</code>), size presets (<code>Mini</code> / <code>S</code> / <code>M</code> / <code>L</code>), margin presets (<code>0–24px</code>), and Expand/Collapse transitions glide smoothly via vsync-locked atomic <code>SetWindowPos</code> frames with quintic ease-out. Switch live between <b>English</b> and <b>Türkçe</b> (auto-detected from Windows on first launch) and tune opacity, volume, auto-skip ads, and Start with Windows from a sleek dark flyout.
    </td>
    <td width="50%" valign="top">
      <h3>⚡ Silky-Smooth 60fps Gaming Architecture</h3>
      Bypasses DWM layered-surface overhead at 100% opacity, passes Chromium anti-throttling flags so video stays 60fps while your game has focus, uses a floating <code>SettingsFlyoutWindow</code> (zero WebView2 resize stutter), and debounces all settings writes off the UI thread.
    </td>
  </tr>
</table>

---

## Architecture

GamePiP runs as a single-instance native WPF process with strict separation between Win32 window-layer control, WebView2 video rendering, and non-activating HUD feedback:

```mermaid
flowchart TD
    UserInput["Global Hotkeys (WM_HOTKEY)"] --> Coordinator["MainWindow Coordinator"]
    Controls["TopBar UI + TrayManager (NotifyIcon)"] --> Coordinator

    Coordinator --> Win32["NativeMethods (Win32 User32 / DWM)"]
    Win32 --> Styles["WS_EX_TOPMOST + WS_EX_TRANSPARENT (Mouse-Proof Lock)"]
    Win32 --> Alpha["Conditional LWA_ALPHA (Zero Overhead at 100%)"]
    Win32 --> Watchdog["1.5s TopMost Watchdog (SWP_NOACTIVATE + SWP_NOSENDCHANGING)"]

    Coordinator --> WV2["Edge WebView2 (GPU Anti-Throttling Flags)"]
    WV2 --> YTHelper["YouTubeHelper (Event-Driven Pure-Video CSS/JS)"]
    WV2 --> MediaCtrl["In-Game JS Media Control (Play / Mute / Seek)"]

    Coordinator --> Anim["WindowAnimator (Vsync Atomic Glide)"]
    Coordinator --> SignIn["SignInWindow (Shared WebView2 Profile Login)"]
    Coordinator --> Flyout["SettingsFlyoutWindow + Animated ToastWindow"]
    Coordinator --> Settings["AppSettings (Debounced Async JSON + Startup)"]
```

---

## Deep Dive & Reference

<details id="global-hotkeys-reference">
<summary><strong>⌨️ Global Hotkeys Reference (12 In-Game Shortcuts)</strong></summary>

<br />

All shortcuts are registered globally via Win32 `RegisterHotKey` (`MOD_CONTROL | MOD_ALT | MOD_NOREPEAT`) so they work directly inside your game:

| Shortcut | Action |
| :--- | :--- |
| `Ctrl + Alt + L` | Toggle **Click-Through Lock** (hides top bar & passes clicks to game) |
| `Ctrl + Alt + H` | **Hide / Show** overlay window |
| `Ctrl + Alt + 1` | Snap to **Top-Left** corner |
| `Ctrl + Alt + 2` | Snap to **Top-Right** corner |
| `Ctrl + Alt + 3` | Snap to **Bottom-Left** corner |
| `Ctrl + Alt + 4` | Snap to **Bottom-Right** corner |
| `Ctrl + Alt + Space` | **Play / Pause** YouTube video |
| `Ctrl + Alt + M` | **Mute / Unmute** video audio |
| `Ctrl + Alt + Up` | Increase opacity (`+10%`, up to `100%`) |
| `Ctrl + Alt + Down` | Decrease opacity (`-10%`, down to `30%`) |
| `Ctrl + Alt + Left` | Seek backward (`-10s`) |
| `Ctrl + Alt + Right` | Seek forward (`+10s`) |

</details>

<details>
<summary><strong>🛡️ Technical &amp; Anti-Cheat Deep Dive (Fullscreen vs. Borderless Windowed)</strong></summary>

<br />

- **Why Exclusive Fullscreen blocks normal PiP:** In legacy *True Exclusive Fullscreen*, DirectX takes exclusive ownership of the display output. The only way software can draw over it is by injecting a DLL into the game process and hooking `IDXGISwapChain::Present` — which modern kernel anti-cheats (**Easy Anti-Cheat** in Fortnite, **Vanguard**, etc.) block or flag.
- **Why Borderless Windowed is ideal on Windows 10/11:** Setting your game to **Windowed Fullscreen / Borderless** looks identical to fullscreen, leverages Windows 11's **Flip Model / Optimizations for Windowed Games** (matching exclusive fullscreen frame pacing and latency), and allows GamePiP's standard `HWND_TOPMOST` + `WS_EX_TRANSPARENT` window to sit cleanly on top with **zero anti-cheat risk**.
- **Solving the WPF + WebView2 Airspace Trap:** Setting `AllowsTransparency="True"` on a WPF window hosting WebView2 switches to `UpdateLayeredWindow`, which makes native child HWNDs invisible. GamePiP intentionally keeps `AllowsTransparency="False"`, enables Windows 11 rounded corners via `DwmSetWindowAttribute` (`DWMWA_WINDOW_CORNER_PREFERENCE`), controls transparency natively via `SetLayeredWindowAttributes(LWA_ALPHA)`, and isolates HUD notifications into a separate click-through `ToastWindow`.

</details>

<details>
<summary><strong>❓ FAQ &amp; Troubleshooting</strong></summary>

<br />

- **The video doesn't appear on top of my game.**
  Open your game's Video / Display settings and switch Display Mode from *Fullscreen* to **Windowed Fullscreen** (or **Borderless**).
- **I locked the overlay and forgot the shortcut to unlock it.**
  You never need to memorize hotkeys: simply **click GamePiP on the Windows Taskbar**, **single-click the GamePiP tray icon**, or **open `GamePiP.exe` again** — any of those immediately restores and unlocks the controls!
- **Where are my YouTube login cookies and settings stored?**
  Everything stays 100% local on your machine under `%LocalAppData%\GamePiP\` (`settings.json` and `WebView2Profile`). GamePiP collects zero telemetry and makes no external network calls outside the pages you open in WebView2.
- **Can I open Twitch, Kick, or another site instead of YouTube?**
  Yes! Paste any `http://` or `https://` URL into the top bar and press `Enter`. Pure Video CSS only activates on `youtube.com/watch` and `youtube.com/live/*` pages.

</details>

---

## Quick Start

### Option 1: Download Prebuilt Single-File `.exe` (Recommended)

1. Download **`GamePiP.exe`** from the [**Latest GitHub Release**](https://github.com/MeTheHan/GamePiP/releases/latest) (self-contained `win-x64` executable — no .NET runtime installation required).
2. Double-click `GamePiP.exe`.
3. In **Rocket League**, **Fortnite**, or any other game, set Display Mode to **Windowed Fullscreen / Borderless**.
4. Pick a YouTube video, snap it to your preferred corner (`↖` / `↗`), and press **`Ctrl + Alt + L`** to lock click-through mode and play!

### Option 2: Local Development & Building from Source

**Prerequisites:** Windows 10/11 (x64), [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), and Microsoft Edge WebView2 Runtime (built into Windows 11).

```powershell
# 1. Clone the repository
git clone https://github.com/MeTheHan/GamePiP.git
cd GamePiP

# 2. Run in Release mode
dotnet run -c Release
```

**Build a standalone single-file `GamePiP.exe`:**

```powershell
dotnet publish GamePiP.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -o publish
```

The standalone executable will be generated at `publish\GamePiP.exe`.

---

## Star History

<div align="center">
  <a href="https://star-history.com/#MeTheHan/GamePiP&Date">
    <img src="https://api.star-history.com/svg?repos=MeTheHan/GamePiP&type=Date&theme=dark" alt="Star History Chart" width="100%" />
  </a>
</div>

---

<div align="center">

If **GamePiP** makes your gaming sessions better, consider giving the repo a **⭐ Star**!

Released under the [MIT License](./LICENSE) &bull; Built with native Win32, .NET 9 WPF &amp; Edge WebView2.

</div>
