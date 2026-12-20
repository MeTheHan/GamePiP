# Contributing to GamePiP

Thank you for your interest in contributing to **GamePiP**! Whether you're reporting a bug, suggesting a hotkey improvement, or submitting a pull request, your help is welcome.

## Development Prerequisites

- **Windows 10 / 11** (64-bit)
- **[.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)**
- **Microsoft Edge WebView2 Runtime** (pre-installed on Windows 11 and most Windows 10 machines)

## Getting Started

```powershell
git clone https://github.com/MeTheHan/GamePiP.git
cd GamePiP
dotnet run -c Release
```

## Core Design Principles

Before submitting a PR, please keep these rules in mind:

1. **Zero Anti-Cheat Risk**: Never introduce DLL injection, graphics API hooking, or game-process inspection. All overlay behavior must stay strictly within standard Win32 window styles.
2. **Protect WebView2 Airspace**: Keep `AllowsTransparency="False"` on `MainWindow.xaml` so WebView2 stays hardware-accelerated and visible. Use Win32 `SetLayeredWindowAttributes` (`LWA_ALPHA`) for window opacity and separate non-activating windows (like `ToastWindow`) for HUD notifications.
3. **Low Gaming Overhead**: Avoid unnecessary background polling, heavy third-party frameworks, or UI animations that consume GPU/CPU cycles while gaming.
4. **Never Steal Focus**: Any global hotkey action or TopMost enforcement must preserve `SWP_NOACTIVATE` / `WS_EX_NOACTIVATE` when locked.

## Submitting a Pull Request

1. Fork the repository and create a feature branch (`git checkout -b feat/my-improvement`).
2. Make focused, clean changes and verify `dotnet build -c Release` succeeds with zero warnings or errors.
3. Test both **Interactive Mode** and **Locked Click-Through Mode** (`Ctrl+Alt+L`) over a Borderless Windowed game or fullscreen application.
4. Open a Pull Request describing the motivation, behavior changes, and testing performed.
