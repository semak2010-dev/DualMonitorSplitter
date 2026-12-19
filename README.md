# Dual Monitor Splitter

Windows 11 utility for splitting one PC between two users on two monitors:
one person works with keyboard/mouse on the office monitor, the other plays
a game with an Xbox controller on the second monitor (TV).

## Features

- Fullscreen borderless UI for choosing the working mode (OFFICE / GAME).
- Detects monitors by their real names (e.g. BenQ GW2255, SAMSUNG TV).
- Lets you choose which monitor is for work and which is for gaming (buttons or Alt+← / Alt+→).
- GAME mode:
  - moves the fullscreen game window to the gaming monitor automatically;
  - confines the mouse cursor to the office monitor (`ClipCursor`);
  - blocks keyboard input when a window on the gaming monitor has focus (low-level keyboard hook);
  - routes the game's audio to the TV (HDMI) via Windows per-app audio endpoint,
    while all other applications keep playing through the speakers (audio jack);
  - minimizes to the system tray.
- Xbox controller support via XInput (`xinput1_4.dll`) — standard Xbox 360/One/Series controllers, no extra drivers.
- Hotkeys: `Ctrl+G` toggle mode, `Alt+←` / `Alt+→` choose office monitor, `Esc` leave game mode.
- English and Russian UI (English by default), language switcher in the top-right corner.
- Tray icon with menu: Open panel / Office mode / Game mode / Exit.

## Build

Requires .NET 8 SDK on Windows:

```
dotnet build
dotnet run
```

## Files

- `Program.cs` — entry point, DPI awareness.
- `MainForm.cs` — UI, mode logic, game window detection/moving.
- `InputIsolation.cs` — mouse clipping and keyboard hook.
- `AudioRouting.cs` — per-app audio output routing (Core Audio / IAudioPolicyConfigFactory / IPolicyConfig).
- `MonitorInfo.cs` — monitor friendly names and Extend mode.
- `XboxController.cs` — XInput wrapper.
- `Localization.cs` — English/Russian strings and settings persistence.

## Notes

Windows has a single input focus per session: the game receives gamepad input
while its window is focused. For fully independent two-user sessions a second
Windows session (multi-seat software) is required.
