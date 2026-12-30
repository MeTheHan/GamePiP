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

> Watch **YouTube, Twitch, or Kick** edge-to-edge in any corner over your game — pick **your own custom Hard-Lock hotkey** (e.g., `F8`, `F9`, or `Alt+L`), lock the overlay with kernel-verified click-through (plus a tiny unobtrusive corner key hint), and control playback, speed, volume, or opacity mid-match.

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
| **YouTube, Twitch &amp; Kick Pure Stream Mode** | **Yes** (`SignInWindow` + Auto-Skip Ads + Speed) | Partial | N/A | Often blocked by embeds |
| **In-Game Hotkeys (Toggleable) &amp; Live EN/TR UI** | **Yes** (Custom Lock + 13 helpers + `EN`/`TR`) | No | Varies | Partial |
| **Runtime Footprint** | **Ultra-Light** (`1.3 MB` Lite / native WPF) | Full browser required | Low | Heavy (~250–400 MB RAM) |

---

## Features

<table>
  <tr>
    <td width="50%" valign="top">
      <h3>🔒 Kernel-Verified Hard Lock &amp; Micro Corner Hint</h3>
      On your first lock, GamePiP asks you to pick <b>your own shortcut</b> (like <code>F8</code>, <code>F9</code>, or <code>Alt+L</code>). Defeating WPF's <code>WM_STYLECHANGING</code> stripping ensures genuine <code>WS_EX_LAYERED | WS_EX_TRANSPARENT</code> click-through — mouse clicks pass 100% straight to your game while a tiny <code>9.5px</code> semi-transparent corner watermark reminds you of your unlock key.
    </td>
    <td width="50%" valign="top">
      <h3>🎬 YouTube, Twitch &amp; Kick + 1-Click Sign-In &amp; Auto-Skip</h3>
      Switch between <b>YouTube</b>, <b>Twitch</b>, and <b>Kick</b> in 1 click from Settings — Pure Video/Stream mode strips chat &amp; sidebars automatically while keeping homepages browsable. Sign in effortlessly via the roomy <code>960×700</code> <code>SignInWindow</code>, control playback speed (<code>1x–2x</code>) &amp; volume, and auto-skip YouTube ads mid-match.
    </td>
  </tr>
  <tr>
    <td width="50%" valign="top">
      <h3>📐 Vsync Glide, 16:9 Ratio Lock &amp; Live EN/TR UI</h3>
      Corner snaps (<code>Ctrl+Alt+1–4</code>), 4 size presets, margin presets (<code>0–24px</code>), and Expand/Collapse glide smoothly at monitor refresh rate. Native Win32 <code>WM_SIZING</code> locks manual resizes to exact <b>16:9</b> (zero black bars), and you can toggle helper hotkeys, live <b>EN / TR</b> UI, or Start with Windows without cluttering the top bar.
    </td>
    <td width="50%" valign="top">
      <h3>⚡ 60fps Gaming Architecture &amp; Silent Update Check</h3>
      Runs WebView2 with Chromium GPU anti-throttling flags so video stays 60fps while your game holds foreground focus, isolates settings in an owned floating flyout (zero video stutter), debounces settings writes off the UI thread, and checks GitHub Releases silently on startup so you're always notified of new versions.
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
    Win32 --> Styles["WS_EX_LAYERED + WS_EX_TRANSPARENT + WM_STYLECHANGING Guard"]
    Win32 --> Alpha["Native LWA_ALPHA (30%-100%) + WM_SIZING 16:9 Lock"]
    Win32 --> Watchdog["1.5s TopMost Watchdog (SWP_NOACTIVATE + SWP_NOSENDCHANGING)"]

    Coordinator --> WV2["Edge WebView2 (GPU Anti-Throttling + Shared Profile)"]
    WV2 --> YTHelper["YouTubeHelper (YouTube / Twitch / Kick Pure Stream + Ad-Skip + Speed)"]
    WV2 --> MediaCtrl["In-Game JS Media Control (Play / Mute / Volume / Seek / Micro Key Hint)"]

    Coordinator --> Anim["WindowAnimator (Vsync Atomic Glide)"]
    Coordinator --> SignIn["SignInWindow (960x700 Google/YouTube Login)"]
    Coordinator --> Flyout["SettingsFlyoutWindow + ToastWindow + UpdateChecker"]
    Coordinator --> LocSettings["Localization (Live EN/TR) + AppSettings (Async JSON + Startup)"]
```

---

## Deep Dive & Reference

<details id="global-hotkeys-reference">
<summary><strong>⌨️ Global Hotkeys Reference (Custom Lock + 13 Toggleable Helper Shortcuts)</strong></summary>

<br />

All shortcuts are registered globally via Win32 `RegisterHotKey` (`MOD_NOREPEAT`) so they work directly inside your game — your **Hard-Lock** key is customizable on first lock, and helper shortcuts (`Ctrl + Alt + ...`) can be toggled off anytime in **Settings → Account & Hotkeys**:

| Shortcut | Action |
| :--- | :--- |
| **Your Custom Key** (prompted on first lock, e.g. `F8` / `F9`) | Toggle **Hard Lock** (mouse 100% click-through, hides chrome, shows micro corner hint) |
| `Ctrl + Alt + H` | **Hide / Show** overlay window |
| `Ctrl + Alt + 1` | Glide to **Top-Left** corner |
| `Ctrl + Alt + 2` | Glide to **Top-Right** corner |
| `Ctrl + Alt + 3` | Glide to **Bottom-Left** corner |
| `Ctrl + Alt + 4` | Glide to **Bottom-Right** corner |
| `Ctrl + Alt + Space` | **Play / Pause** video / stream |
| `Ctrl + Alt + M` | **Mute / Unmute** audio |
| `Ctrl + Alt + PgUp / PgDn` | Adjust video **Volume ±10%** |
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
- **Defeating WPF's `WS_EX_LAYERED` Stripping:** On WPF windows with `AllowsTransparency="False"` (required so WebView2's child HWND stays visible), WPF's internal `WM_STYLECHANGING` handler silently strips `WS_EX_LAYERED` — which breaks both `WS_EX_TRANSPARENT` click-through and `SetLayeredWindowAttributes(LWA_ALPHA)` opacity. GamePiP intercepts `WM_STYLECHANGING` (`GWL_EXSTYLE`) in `WndProc`, restores `WS_EX_LAYERED` directly in `STYLESTRUCT.styleNew`, and keeps WebView2's D3D child HWNDs enabled so unlocking never causes gray frames. WebView2 also launches with `--disable-background-timer-throttling`, `--disable-renderer-backgrounding`, `--disable-backgrounding-occluded-windows`, and `--enable-gpu-rasterization` so video stays 60fps while your game has focus.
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
- **Can I watch Twitch or Kick streams instead of YouTube?**
  Yes! Open **Settings → Quick Source** and click **YouTube**, **Twitch**, or **Kick** (or paste any URL into the top bar). Pure Video / Stream mode automatically hides chat &amp; navigation bars on YouTube `/watch` &amp; `/live`, Twitch channels, and Kick channels while keeping homepages &amp; directories browsable.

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
