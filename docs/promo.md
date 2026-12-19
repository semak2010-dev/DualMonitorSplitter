# Продвижение релиза Dual Monitor Splitter

Готовые тексты для публикации. Ссылка на релиз: https://github.com/semak2010-dev/DualMonitorSplitter/releases

---

## Reddit (EN)

**Title:** I made a tool that splits one Windows PC into two workspaces: work on one monitor, game on the TV with an Xbox controller

**Body:**

Hi everyone,

I wanted to play games on my TV while my partner/friend kept using the PC for work on the main monitor. Windows only has one focus per session, so I built a small open-source tool for it:

**Dual Monitor Splitter** — https://github.com/semak2010-dev/DualMonitorSplitter

What it does in GAME mode:
- Moves the fullscreen game window to the TV automatically
- Keeps the mouse cursor on the office monitor (you can keep working)
- Blocks keyboard input from reaching the game window on the TV
- Routes the game's audio to the TV (HDMI) and everything else to the speakers (per-app audio routing, no extra tools)
- Minimizes to the tray

Other features:
- Detects monitors by real names (BenQ, SAMSUNG, etc.), lets you swap office/game monitor
- Xbox controllers via XInput — no drivers
- Hotkeys: Ctrl+G toggle mode, Alt+←/→ switch office monitor
- English / Russian UI, single self-contained .exe, MIT license

Limitation: Windows has a single input focus per session, so the game receives gamepad input while its window is focused (a second Windows session is needed for fully independent users).

Feedback and bug reports are welcome!

---

## Habr (RU)

**Заголовок:** Как разделить один ПК на два рабочих места: работа с клавиатурой и мышью на одном мониторе + игра с Xbox-контроллером на телевизоре

**Тезисы:**

- Задача: один ПК, два монитора (BenQ + SAMSUNG TV), два пользователя одновременно: один работает за компьютером, второй играет на геймпаде на телевизоре.
- Проблемы: игра на TV забирает клавиатуру/мышь, звук идёт в одно устройство, игра сворачивается/теряет фокус, звук игры мешает работе.
- Решение — утилита **Dual Monitor Splitter** (C#, .NET 8, WinForms, открытый исходный код, MIT):
  - полноэкранная панель выбора режима ОФИС/ИГРА;
  - определение мониторов по именам и выбор рабочего монитора;
  - в режиме ИГРА: перенос полноэкранного окна игры на TV, удержание курсора на офисном мониторе (`ClipCursor`), низкоуровневый хук клавиатуры для окна на TV;
  - раздельный звук: игра — на TV по HDMI, остальные приложения — на динамики, через `IAudioPolicyConfigFactory` / `IPolicyConfig` (без сторонних утилит);
  - поддержка Xbox-контроллера через XInput;
  - горячие клавиши Ctrl+G, Alt+←/→, Esc; английский и русский интерфейс.
- Ограничение Windows: один фокус ввода на сессию — геймпад получает игра, пока её окно в фокусе; для полной независимости нужен второй сеанс Windows.
- Ссылки: репозиторий и релиз (exe одним файлом, без установки .NET).

---

## Pikabu / DTF / vc.ru (RU, короткий пост)

**Заголовок:** Разделил один ПК на два рабочих места: на мониторе работаю, на телевизоре идёт игра с геймпадом

Сделал небольшую утилиту для Windows: **Dual Monitor Splitter**.

В режиме ИГРА она:
— переносит полноэкранную игру на второй монитор (TV);
— оставляет мышь и клавиатуру на рабочем мониторе;
— отправляет звук игры на телевизор по HDMI, а звук остальных приложений — на динамики;
— сворачивается в трей.

Мониторы определяются по именам (BenQ, SAMSUNG), можно поменять местами. Xbox-контроллер подключается стандартно, без драйверов. Интерфейс на русском и английском.

Скачать .exe (без установки): https://github.com/semak2010-dev/DualMonitorSplitter/releases
Исходники: https://github.com/semak2010-dev/DualMonitorSplitter

Нюанс Windows: один фокус ввода на сессию — геймпад работает, пока окно игры в фокусе.

---

## 4PDA / Overclockers (RU)

**Тема:** Dual Monitor Splitter — два рабочих места на одном ПК (работа на мониторе + игра на TV с Xbox-контроллером)

**Описание:** Утилита для Windows 10/11 x64. Режим ОФИС/ИГРА, выбор рабочего монитора, изоляция ввода (курсор на офисном мониторе, блокировка клавиатуры для окна на TV), раздельная маршрутизация звука (игра → TV HDMI, остальное → динамики), поддержка Xbox-контроллеров (XInput), горячие клавиши Ctrl+G / Alt+←→ / Esc, интерфейс EN/RU, MIT.

**Скачать:** https://github.com/semak2010-dev/DualMonitorSplitter/releases
**Исходники:** https://github.com/semak2010-dev/DualMonitorSplitter

---

## Product Hunt / Show HN (EN)

**Tagline:** Split one PC into two workspaces: work on one monitor, game on the TV with an Xbox controller.

**Short description:** Dual Monitor Splitter is a free open-source Windows tool. In GAME mode it moves the fullscreen game to the TV, keeps your mouse on the office monitor, blocks keyboard input for the game window, and routes game audio to HDMI while other apps stay on speakers. Supports Xbox controllers via XInput, hotkeys, EN/RU UI, single portable .exe.

**Links:** GitHub repo + Releases.

---

## Telegram (RU)

🧩 **Dual Monitor Splitter** — один ПК, два рабочих места.

На мониторе работаете с клавиатурой и мышью, на телевизоре в это же время идёт игра с Xbox-контроллером:
• игра сама переносится на TV;
• мышь остаётся на рабочем мониторе;
• звук игры — на TV по HDMI, остальные звуки — на динамики;
• поддержка Xbox-контроллеров без драйверов, EN/RU, горячие клавиши.

Бесплатно, открытый код (MIT), .exe без установки:
https://github.com/semak2010-dev/DualMonitorSplitter/releases

---

## YouTube Shorts / Reels / TikTok — сценарий (20–40 сек)

1. (0–3 с) Два монитора: слева BenQ с открытым документом/браузером, справа TV с игрой.
2. (3–10 с) Рука на мышке на BenQ: курсор двигается только по рабочему монитору, на TV не уходит.
3. (10–20 с) Игра на TV идёт, звук игры слышен с телевизора; на фоне играет музыка с динамиков ПК.
4. (20–30 с) Нажатие `Ctrl+G` — панель выбора режима, переключение ОФИС/ИГРА.
5. (30–40 с) Титры: «Dual Monitor Splitter — бесплатно, ссылка в описании» + ссылка на GitHub Releases.
