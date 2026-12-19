# Dual Monitor Splitter

[![Release](https://img.shields.io/github/v/release/semak2010-dev/DualMonitorSplitter?label=release)](https://github.com/semak2010-dev/DualMonitorSplitter/releases)
[![Downloads](https://img.shields.io/github/downloads/semak2010-dev/DualMonitorSplitter/total)](https://github.com/semak2010-dev/DualMonitorSplitter/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![.NET 8](https://img.shields.io/badge/.NET-8.0-purple.svg)](https://dotnet.microsoft.com/)
[![Platform: Windows](https://img.shields.io/badge/platform-Windows%2010%2F11%20x64-0078D6.svg)](#requirements)

Windows 10/11 utility for splitting one PC between two users on two monitors:
one person works with keyboard/mouse on the office monitor, the other plays
a game with an Xbox controller on the second monitor (TV).

📦 **Download the latest release (.exe):** [Releases](https://github.com/semak2010-dev/DualMonitorSplitter/releases)

![Demo: choose GAME mode — the panel minimizes and the game stays on the TV](docs/screenshots/demo.gif)

## Screenshots

| Mode selection panel | Two users, two monitors |
|---|---|
| ![UI](docs/screenshots/ui-office.png) | ![Dual monitor setup](docs/screenshots/dual-setup.png) |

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

## Download & run

1. Open [Releases](https://github.com/semak2010-dev/DualMonitorSplitter/releases) and download `DualMonitorSplitter.exe` (plus `SHA256.txt` to verify the checksum).
2. Run the `.exe` — no installation and no .NET runtime required (self-contained single file, Windows x64).
3. In the panel click **OFFICE** or **GAME**, or press `Ctrl+G`. With **GAME**, the game moves to the TV, the mouse stays on the office monitor, and audio is split automatically.

### Requirements

- Windows 10 or Windows 11, 64-bit.
- Two monitors connected in **Extend** mode (the app can switch to Extend automatically).
- Optional: standard Xbox controller (Xbox 360 / Xbox One / Xbox Series) via USB or Bluetooth.
- Two audio output devices for split sound: TV over HDMI + speakers/headphones on the audio jack.

### FAQ

**Windows SmartScreen says "Windows protected your PC".**
The exe is not code-signed (a certificate costs money), so SmartScreen warns about a new unsigned publisher.
Click **More info → Run anyway**. To be sure the file is intact, compare its SHA-256 with `SHA256.txt` from the release page:
`certutil -hashfile DualMonitorSplitter.exe SHA256`.

**The game does not react to the gamepad when I click on the office monitor.**
Windows has a single input focus per session: the gamepad goes to the game only while its window is focused.
For fully independent two-user sessions a second Windows session (multi-seat software) is required.

**The game does not appear on the TV.**
Make sure the game runs in borderless/fullscreen mode on the office monitor and press `Ctrl+G` again — the app moves the fullscreen window to the gaming monitor within a second.

## Build

Requires .NET 8 SDK on Windows:

```
dotnet build
dotnet run
```

Single-file release build:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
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

## License

[MIT](LICENSE) © 2026 semak2010-dev

---

## Описание (русский)

**Dual Monitor Splitter** — утилита для Windows 10/11, которая позволяет одному ПК работать как два рабочих места на двух мониторах: один человек работает с клавиатурой и мышью на офисном мониторе, второй в это же время играет в игру с Xbox-контроллером на втором мониторе (телевизоре).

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

### Скачать и запустить

1. Откройте [раздел релизов](https://github.com/semak2010-dev/DualMonitorSplitter/releases) и скачайте `DualMonitorSplitter.exe` (и `SHA256.txt` для проверки контрольной суммы).
2. Запустите `.exe` — установка и .NET Runtime не нужны (self-contained, один файл, Windows x64).
3. В панели нажмите **ОФИС** или **ИГРА** либо `Ctrl+G`. В режиме **ИГРА** игра переносится на TV, мышь остаётся на офисном мониторе, звук разделяется автоматически.

### Требования

- Windows 10 или Windows 11, 64 бита.
- Два монитора в режиме **«Расширить»** (приложение может включить этот режим само).
- Опционально: стандартный Xbox-контроллер (Xbox 360 / Xbox One / Xbox Series) по USB или Bluetooth.
- Два устройства вывода звука для раздельного звука: TV по HDMI + динамики/наушники в аудиопорту.

### Частые вопросы

**SmartScreen пишет «Windows защитила ваш компьютер».**
Exe не подписан сертификатом (это платно), поэтому SmartScreen предупреждает о новом издателе.
Нажмите **Подробнее → Выполнить в любом случае**. Чтобы убедиться в целостности файла, сверьте SHA-256 с `SHA256.txt` на странице релиза:
`certutil -hashfile DualMonitorSplitter.exe SHA256`.

**Игра не реагирует на геймпад, когда я кликаю на офисном мониторе.**
В Windows один фокус ввода на сессию: геймпад получает та игра, чьё окно в фокусе.
Для полностью независимой одновременной работы двух пользователей нужен второй сеанс Windows (многоместный режим).

**Игра не появляется на TV.**
Убедитесь, что игра запущена в полноэкранном/безрамочном режиме на офисном мониторе, и нажмите `Ctrl+G` ещё раз — приложение перенесёт полноэкранное окно на игровой монитор в течение секунды.

### Сборка

Требуется .NET 8 SDK на Windows:

```
dotnet build
dotnet run
```

Сборка релиза одним файлом:

```
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o publish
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

### Лицензия

[MIT](LICENSE) © 2026 semak2010-dev
