# Dual Monitor Splitter

Windows 11 utility for splitting one PC between two users on two monitors:
one person works with keyboard/mouse on the office monitor, the other plays
a game with an Xbox controller on the second monitor (TV).

📦 **Download the latest release (.exe):** [Releases](https://github.com/semak2010-dev/DualMonitorSplitter/releases)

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

## Описание (русский)

**Dual Monitor Splitter** — утилита для Windows 11, которая позволяет одному ПК работать как два рабочих места на двух мониторах: один человек работает с клавиатурой и мышью на офисном мониторе, второй в это же время играет в игру с Xbox-контроллером на втором мониторе (телевизоре).

📦 **Скачать последнюю версию (.exe):** [Раздел релизов](https://github.com/semak2010-dev/DualMonitorSplitter/releases)

### Возможности

- Полноэкранный интерфейс без рамок для выбора режима работы (ОФИС / ИГРА).
- Определяет мониторы по их реальным именам (например, BenQ GW2255, SAMSUNG TV).
- Позволяет выбрать, какой монитор предназначен для работы, а какой для игры (кнопками или клавишами `Alt+←` / `Alt+→`).
- Режим ИГРА:
  - автоматически переносит полноэкранное окно игры на игровой монитор;
  - удерживает курсор мыши в границах офисного монитора (`ClipCursor`);
  - блокирует ввод с клавиатуры, когда в фокусе находится окно на игровом мониторе (низкоуровневый хук клавиатуры);
  - направляет звук игры на телевизор (HDMI) через переназначение аудиовыхода для приложения, при этом остальные приложения продолжают звучать через динамики (аудиопорт);
  - сворачивается в системный трей.
- Поддержка Xbox-контроллера через XInput (`xinput1_4.dll`) — стандартные контроллеры Xbox 360/One/Series, дополнительные драйверы не нужны.
- Горячие клавиши: `Ctrl+G` — переключить режим, `Alt+←` / `Alt+→` — выбрать монитор офиса, `Esc` — выйти из игрового режима.
- Интерфейс на английском и русском языках (английский по умолчанию), переключатель языка в правом верхнем углу.
- Значок в трее с меню: Открыть панель / Режим ОФИС / Режим ИГРА / Выход.

### Сборка

Требуется .NET 8 SDK на Windows:

```
dotnet build
dotnet run
```

### Файлы

- `Program.cs` — точка входа, DPI-осведомлённость.
- `MainForm.cs` — интерфейс, логика режимов, поиск и перенос окна игры.
- `InputIsolation.cs` — удержание курсора и хук клавиатуры.
- `AudioRouting.cs` — маршрутизация звука по приложениям (Core Audio / IAudioPolicyConfigFactory / IPolicyConfig).
- `MonitorInfo.cs` — имена мониторов и режим «Расширить».
- `XboxController.cs` — обёртка над XInput.
- `Localization.cs` — строки на английском/русском и сохранение настроек.

### Примечание

В Windows один фокус ввода на сессию: геймпад получает та игра, чьё окно в фокусе. Для полностью независимой одновременной работы двух пользователей требуется второй сеанс Windows (многоместный режим).

## Notes

Windows has a single input focus per session: the game receives gamepad input
while its window is focused. For fully independent two-user sessions a second
Windows session (multi-seat software) is required.
