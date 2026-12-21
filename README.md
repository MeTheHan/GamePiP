<div align="center">

<img src="./assets/header.svg" alt="GamePiP — Click-Through YouTube Overlay for Windows Gaming" width="100%" />

<br /><br />

<a href="https://github.com/MeTheHan/GamePiP/releases/latest">
  <img src="https://img.shields.io/badge/⬇_Download_GamePiP-Latest_Release-E11D48?style=for-the-badge&logo=windows11&logoColor=white" alt="Download GamePiP Latest Release" />
</a>

<br /><br />

[![GitHub Stars](https://img.shields.io/github/stars/MeTheHan/GamePiP?style=flat-square&logo=github&color=E11D48&labelColor=131722)](https://github.com/MeTheHan/GamePiP/stargazers)
[![GitHub Forks](https://img.shields.io/github/forks/MeTheHan/GamePiP?style=flat-square&logo=github&color=3B82F6&labelColor=131722)](https://github.com/MeTheHan/GamePiP/network/members)
[![Latest Release](https://img.shields.io/github/v/release/MeTheHan/GamePiP?style=flat-square&color=22C55E&labelColor=131722)](https://github.com/MeTheHan/GamePiP/releases/latest)
[![License: MIT](https://img.shields.io/badge/License-MIT-F59E0B?style=flat-square&labelColor=131722)](./LICENSE)
[![Platform](https://img.shields.io/badge/Platform-Windows_10%2F11-0078D4?style=flat-square&logo=windows&logoColor=white&labelColor=131722)](#quick-start)
[![Languages](https://img.shields.io/badge/UI-EN_%7C_TR-10B981?style=flat-square&labelColor=131722)](#features)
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

> Sign in effortlessly via the spacious Google/YouTube window or expand into Browse Mode to pick a video, pick **your own custom Hard-Lock hotkey** (e.g., `F8`, `F9`, or `Alt+L`), lock the overlay so the mouse can **never** touch or steal focus, and glide smoothly between corners mid-match.

---

## Why GamePiP?

Standard browser Picture-in-Picture breaks down the moment you launch a game like **Rocket League** or **Fortnite**: it drops behind the game window on focus change, steals mouse clicks near the corner, lacks click-through or opacity hotkeys, and cannot be controlled without Alt-Tabbing. Meanwhile, DirectX DLL overlay injectors trigger **Easy Anti-Cheat** / **Vanguard** bans, and Electron-based overlays burn hundreds of megabytes of RAM in the background.

**GamePiP** solves this cleanly using native **Win32 window styles** (`WS_EX_TOPMOST`, `WS_EX_TRANSPARENT`, `WS_EX_NOACTIVATE`, `WS_EX_TOOLWINDOW`, conditional `LWA_ALPHA`) paired with Windows' built-in hardware-accelerated **Edge WebView2** runtime with Chromium anti-throttling flags.

| Capability | **GamePiP** | Browser PiP (Chrome / Edge) | DirectX / DLL Injectors | Electron Overlay Apps |
| :--- | :---: | :---: | :---: | :---: |
| **Stays on top of Borderless Fullscreen games** | **Yes** (1.5s lightweight TopMost watchdog) | Unreliable / drops behind | Yes | Partial |
| **Mouse-Proof Click-Through (Zero Focus Steal)** | **Yes** (`WS_EX_TRANSPARENT`) | No (steals game focus) | Yes | Limited |
| **User-Chosen Hard-Lock Hotkey** | **Yes** (Prompted on first lock — e.g. `F8`/`F9`) | N/A | Fixed hotkey | Fixed hotkey |
| **100% Anti-Cheat Safe (EAC / Fortnite / RL)** | **Yes** (Zero DLL injection) | Yes | **Ban risk** | Yes |
| **Easy Google Sign-In &amp; Pure Video Mode** | **Yes** (`SignInWindow` + Auto-Skip Ads) | Partial | N/A | Often blocked by embeds |
| **In-Game Global Hotkeys &amp; Live EN/TR UI** | **Yes** (12 Win32 hotkeys + `EN`/`TR`) | No | Varies | Partial |
| **Runtime Footprint** | **Ultra-Light** (`1.3 MB` Lite / native WPF) | Full browser required | Low | Heavy (~250–400 MB RAM) |

---

## Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>🔒 True Hard Lock &amp; User-Chosen Unlock Key</h3>
      On your first lock, GamePiP asks you to record <b>your own shortcut</b> (like <code>F8</code>, <code>F9</code>, or <code>Alt+L</code>). While locked, <code>WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW</code> plus <code>WM_NCHITTEST</code>/<code>WM_MOUSEACTIVATE</code> blocking makes it <b>100% impossible</b> for your mouse to touch, hover, or steal focus — only your chosen key unlocks it!
    </td>
    <td width="50%" valign="top">
      <h3>🎬 1-Click Google Sign-In, Browse Mode &amp; Auto-Skip Ads</h3>
      Click the <b>Account icon</b> (or YouTube's own Sign-In button) to open a roomy <code>960×700</code> desktop <code>SignInWindow</code> sharing your WebView2 profile cookies — supports 2FA &amp; Passkeys and auto-syncs on completion. Expand to a <code>940×580</code> browse window anytime, control video volume directly, and let <b>Auto-Skip Ads</b> click YouTube's skip button automatically mid-match.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>📐 Vsync Glide Animations, Custom Controls &amp; EN/TR UI</h3>
      Corner snaps (<code>Ctrl+Alt+1–4</code>), 4 size presets (<code>Mini</code> / <code>S</code> / <code>M</code> / <code>L</code>), margin presets (<code>0–24px</code>), and Expand/Collapse glide smoothly at monitor refresh rate via atomic <code>SetWindowPos</code> frames with quintic ease-out. Switch live between <b>English</b> and <b>Türkçe</b> (auto-detected from Windows on first launch) and toggle Start with Windows from a sleek dark flyout.
    </td>
    <td width="50%" valign="top">
      <h3>⚡ Silky-Smooth 60fps Gaming Architecture</h3>
      Bypasses DWM layered-surface overhead at 100% opacity, passes Chromium anti-throttling flags so YouTube stays 60fps while your game holds foreground focus, isolates settings in an owned floating <code>SettingsFlyoutWindow</code> (zero WebView2 resize stutter), and debounces all settings writes asynchronously off the UI thread.
    </td>
  </tr>
</table>

---

## Architecture

GamePiP runs as a single-instance native WPF process with IPC wake-unlock, vsync-locked Win32 glide animations, shared WebView2 profile authentication, and live `EN / TR` localization:

```mermaid
flowchart TD
    UserInput["Global Hotkeys (WM_HOTKEY) + IPC Wake-Unlock"] --> Coordinator["MainWindow Coordinator"]
    Controls["TopBar UI + HotkeyPromptWindow + TrayManager"] --> Coordinator

    Coordinator --> Win32["NativeMethods (Win32 User32 / DWM)"]
    Win32 --> Styles["WS_EX_TOPMOST + WS_EX_TRANSPARENT + WS_EX_NOACTIVATE + WS_EX_TOOLWINDOW"]
    Win32 --> Alpha["Conditional LWA_ALPHA (Zero Overhead at 100%)"]
    Win32 --> Watchdog["1.5s TopMost Watchdog (SWP_NOACTIVATE + SWP_NOSENDCHANGING)"]

    Coordinator --> WV2["Edge WebView2 (GPU Anti-Throttling + Shared Profile)"]
    WV2 --> YTHelper["YouTubeHelper (Pure-Video CSS + Auto-Skip Ads + Volume)"]
    WV2 --> MediaCtrl["In-Game JS Media Control (Play / Mute / Seek)"]

    Coordinator --> Anim["WindowAnimator (Vsync Atomic Glide)"]
    Coordinator --> SignIn["SignInWindow (960x700 Google/YouTube Login)"]
    Coordinator --> Flyout["SettingsFlyoutWindow + Animated ToastWindow"]
    Coordinator --> LocSettings["Localization (Live EN/TR) + AppSettings (Async JSON + Startup)"]
```

---

## Deep Dive & Reference

<details id="global-hotkeys-reference">
<summary><strong>⌨️ Global Hotkeys Reference (12 In-Game Shortcuts)</strong></summary>

<br />

All shortcuts are registered globally via Win32 `RegisterHotKey` (`MOD_NOREPEAT`) so they work directly inside your game — your **Hard-Lock** key is completely customizable on first lock:

| Shortcut | Action |
| :--- | :--- |
| **Your Custom Key** (prompted on first lock, e.g. `F8` / `F9`) | Toggle **Hard Lock** (mouse completely disabled, hides chrome & Taskbar) |
| `Ctrl + Alt + H` | **Hide / Show** overlay window |
| `Ctrl + Alt + 1` | Glide to **Top-Left** corner |
| `Ctrl + Alt + 2` | Glide to **Top-Right** corner |
| `Ctrl + Alt + 3` | Glide to **Bottom-Left** corner |
| `Ctrl + Alt + 4` | Glide to **Bottom-Right** corner |
| `Ctrl + Alt + Space` | **Play / Pause** YouTube video |
| `Ctrl + Alt + M` | **Mute / Unmute** video audio |
| `Ctrl + Alt + Up` | Increase opacity (`+10%`, up to `100%`) |
| `Ctrl + Alt + Down` | Decrease opacity (`-10%`, down to `30%`) |
| `Ctrl + Alt + Left` | Seek backward (`-10s`) |
| `Ctrl + Alt + Right` | Seek forward (`+10s`) |

</details>

<details>
<summary><strong>🛡️ Technical &amp; Anti-Cheat Deep Dive (Fullscreen, DirectComposition &amp; Airspace)</strong></summary>

<br />

- **Why Exclusive Fullscreen blocks normal PiP:** In legacy *True Exclusive Fullscreen*, DirectX takes exclusive ownership of the display output. The only way software can draw over it is by injecting a DLL into the game process and hooking `IDXGISwapChain::Present` — which modern kernel anti-cheats (**Easy Anti-Cheat** in Fortnite, **Vanguard**, etc.) block or flag.
- **Why Borderless Windowed is ideal on Windows 10/11:** Setting your game to **Windowed Fullscreen / Borderless** looks identical to fullscreen, leverages Windows 11's **Flip Model / Optimizations for Windowed Games** (matching exclusive fullscreen frame pacing and latency), and allows GamePiP's standard `HWND_TOPMOST` + `WS_EX_TRANSPARENT` window to sit cleanly on top with **zero anti-cheat risk**.
- **Zero-Overhead DirectComposition &amp; Anti-Throttling:** GamePiP keeps `AllowsTransparency="False"`, enables Windows 11 rounded corners via `DwmSetWindowAttribute` (`DWMWA_WINDOW_CORNER_PREFERENCE`), and **only** enables `WS_EX_LAYERED` when locked or below 100% opacity so WebView2 renders through native DirectComposition at 100%. WebView2 launches with `--disable-background-timer-throttling`, `--disable-renderer-backgrounding`, `--disable-backgrounding-occluded-windows`, and `--enable-gpu-rasterization` so video stays 60fps while your game is focused.
- **Vsync Atomic Glide &amp; Airspace Isolation:** `WindowAnimator` interpolates bounds on `CompositionTarget.Rendering` with a single atomic `SetWindowPos` per frame (zero diagonal stair-stepping), while `ToastWindow` and `SettingsFlyoutWindow` live in dedicated top-level windows so they never clip behind WebView2's HWND airspace.

</details>

<details>
<summary><strong>❓ FAQ &amp; Troubleshooting</strong></summary>

<br />

- **The video doesn't appear on top of my game.**
  Open your game's Video / Display settings and switch Display Mode from *Fullscreen* to **Windowed Fullscreen** (or **Borderless**).
- **How do I sign in to my YouTube / Google account?**
  Click the **Account icon** in the top bar (or simply click YouTube's own *Sign in* button inside the player). GamePiP automatically opens a spacious `960×700` desktop login window sharing the exact same cookie profile and refreshes your overlay the moment login completes.
- **How do I unlock or change my Lock Hotkey?**
  When you lock for the first time, GamePiP asks you to pick **your own key** (like `F8`, `F9`, or `Alt+L`). Press that key anytime to unlock. You can change it anytime in **Settings → Lock / Unlock Key → Change** (or right-click the System Tray icon).
- **How do I switch between English and Turkish?**
  Open **Settings** (sliders icon) and click **`EN`** or **`TR`** in the top-right header. Every tooltip, panel, tray item, and toast updates live without restarting.
- **Where are my YouTube login cookies and settings stored?**
  Everything stays 100% local on your machine under `%LocalAppData%\GamePiP\` (`settings.json` and `WebView2Profile`). GamePiP collects zero telemetry and makes no external network calls outside the pages you open in WebView2.
- **Can I open Twitch, Kick, or another site instead of YouTube?**
  Yes! Paste any `http://` or `https://` URL into the top bar and press `Enter`. Pure Video CSS only activates on `youtube.com/watch` and `youtube.com/live/*` pages.

</details>

---

## Quick Start

### Option 1: Download Prebuilt `.exe` (Recommended)

Grab your preferred build from the [**Latest GitHub Release**](https://github.com/MeTheHan/GamePiP/releases/latest):

- **`GamePiP-Lite.exe` (~1.3 MB):** Instant startup — best if you already have [.NET 9 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/9.0) installed.
- **`GamePiP.exe` (~76 MB, ReadyToRun AOT):** Standalone `win-x64` single-file executable — works out of the box on any Windows 10/11 PC with zero extra installs.

Then:
1. Double-click `GamePiP-Lite.exe` (or `GamePiP.exe`).
2. In **Rocket League**, **Fortnite**, or any other game, set Display Mode to **Windowed Fullscreen / Borderless**.
3. Pick a YouTube video (click `⛶` to browse comfortably or `👤` to sign in), snap it to your preferred corner, and click the crimson **Lock** button — pick your own unlock shortcut (e.g., `F8`, `F9`, or `Alt + L`) on the first lock — and play!

### Option 2: Local Development & Building from Source

**Prerequisites:** Windows 10/11 (x64), [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0), and Microsoft Edge WebView2 Runtime (built into Windows 11).

```powershell
# 1. Clone the repository
git clone https://github.com/MeTheHan/GamePiP.git
cd GamePiP

# 2. Run in Release mode
dotnet run -c Release
```

**Build standalone ReadyToRun `GamePiP.exe` (zero runtime dependencies):**

```powershell
dotnet publish GamePiP.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:EnableCompressionInSingleFile=true `
  -p:PublishReadyToRun=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -o publish
```

**Build ultra-light `GamePiP-Lite.exe` (~1.3 MB, requires .NET 9 Desktop Runtime):**

```powershell
dotnet publish GamePiP.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false `
  -o publish-lite
```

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
