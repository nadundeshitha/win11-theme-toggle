# Win11 Theme Toggle

A lightweight (29 KB), zero-popup Windows 11 system tray utility that switches both **Windows (Taskbar and Start)** and **Apps** between Dark Mode and Light Mode with a single click.

## Download
Download `Win11ThemeToggle.exe` (or `win11-theme-toggle-v1.0.0.zip`) from the [Releases](https://github.com/nadundeshitha/win11-theme-toggle/releases) page. No installer or extra runtime is required on Windows 11.

> **Note:** Because the executable is not digitally signed, Windows SmartScreen may show a warning on first launch. Click **More info** and then **Run anyway**.

## Features
- **Instant 1-Click Toggle**: Left-click (or middle-click) the tray icon to switch Dark and Light mode immediately, with no popup window.
- **Live Sync**: Listens to Windows `WM_SETTINGCHANGE` broadcasts so the Sun/Moon tray icon stays in sync even if you change the theme in Windows Settings.
- **Minimal Right-Click Menu**: Adaptive Dark/Light context menu with **Switch Mode**, **Start with Windows**, and **Exit**.
- **Single-Instance Guard**: Launching the app again while it is running in the tray toggles the theme immediately without creating duplicate tray icons.
- **Tiny Footprint**: Pure C# WinForms + Win32 P/Invoke compiled to a standalone 29 KB executable using Windows' built-in .NET compiler.

## Quick Setup Tip
1. Move `Win11ThemeToggle.exe` to a permanent folder (for example, `Documents\Win11ThemeToggle\`).
2. Double-click to run it in the system tray.
3. Click the `^` arrow in your Windows 11 taskbar tray and drag the Sun/Moon icon onto the taskbar next to Wi-Fi and Volume for 1-click access anytime.
4. Right-click the icon and check **Start with Windows** if you want it to run automatically on login.

## Build from Source
No external SDK or dependencies required. Run the PowerShell build script using Windows' built-in `.NET` compiler (`csc.exe`):

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

## Optional Shortcuts
Create Desktop and Start Menu shortcuts:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\create-shortcuts.ps1
```

Remove shortcuts:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\create-shortcuts.ps1 -Remove
```

## License
MIT License. See [LICENSE](LICENSE) for details.
