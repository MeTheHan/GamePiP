# Security Policy

## Anti-Cheat & Safety Guarantee

GamePiP is designed from the ground up to be **100% anti-cheat safe**:

- **No DLL injection** into game processes.
- **No DirectX, Vulkan, or OpenGL API hooking**.
- **No process memory reads or writes**.
- Uses only standard documented Windows User32 / DWM window-management APIs (`SetWindowLongPtr`, `SetWindowPos`, `SetLayeredWindowAttributes`, `RegisterHotKey`, `DwmSetWindowAttribute`) alongside Microsoft Edge WebView2.

## Supported Versions

| Version | Supported |
| ------- | --------- |
| 1.x     | Yes       |

## Reporting a Vulnerability

If you discover a security issue in GamePiP (such as an unsafe WebView2 configuration, script injection flaw, or unexpected privilege boundary issue):

1. **Do not** open a public GitHub issue with exploit details.
2. Report it privately using GitHub's **Security Advisories** (`Security` tab -> `Report a vulnerability`) on the `MeTheHan/GamePiP` repository.
3. Include clear reproduction steps, Windows version, WebView2 runtime version, and impact assessment.

You can expect an initial response within 72 hours.
