using System;
using System.Collections.Generic;
using System.IO;

namespace DualMonitorSplitter
{
    public enum AppLanguage
    {
        English = 0,
        Russian = 1
    }

    /// <summary>
    /// Локализация интерфейса. Английский язык используется по умолчанию.
    /// </summary>
    public static class Localization
    {
        private static readonly Dictionary<string, string[]> Strings = new Dictionary<string, string[]>
        {
            // 0 = English, 1 = Russian
            ["subtitle"] = new[]
            {
                "Two users — two monitors. Choose a working mode.",
                "Два пользователя — два монитора. Выберите режим работы."
            },
            ["office_card"] = new[]
            {
                "🖥  OFFICE\n\n{0}\nKeyboard + mouse",
                "🖥  ОФИС\n\n{0}\nКлавиатура + мышь"
            },
            ["game_card"] = new[]
            {
                "🎮  GAME\n\n{0}\nXbox controller",
                "🎮  ИГРА\n\n{0}\nXbox контроллер"
            },
            ["mode_office"] = new[]
            {
                "Current mode: OFFICE (keyboard + mouse)",
                "Текущий режим: ОФИС (клавиатура + мышь)"
            },
            ["mode_game"] = new[]
            {
                "Current mode: GAME (second user — Xbox gamepad)",
                "Текущий режим: ИГРА (второй пользователь — геймпад Xbox)"
            },
            ["monitors"] = new[]
            {
                "Office: {0} monitor ({1})   •   Game: {2} monitor ({3})",
                "Офис: {0} монитор ({1})   •   Игра: {2} монитор ({3})"
            },
            ["left_upper"] = new[] { "LEFT", "ЛЕВЫЙ" },
            ["right_upper"] = new[] { "RIGHT", "ПРАВЫЙ" },
            ["left_monitor"] = new[] { "Left monitor", "Левый монитор" },
            ["right_monitor"] = new[] { "Right monitor", "Правый монитор" },
            ["pick_label"] = new[]
            {
                "Monitor for work (office):",
                "Монитор для работы (офиса):"
            },
            ["gp_wait"] = new[]
            {
                "Gamepad: waiting for connection...",
                "Геймпад: ожидание подключения..."
            },
            ["gp_disconnected"] = new[]
            {
                "🎮 Gamepad: not connected (connect an Xbox controller via USB/Bluetooth)",
                "🎮 Геймпад: не подключён (подключите Xbox-контроллер по USB/Bluetooth)"
            },
            ["gp_connected"] = new[]
            {
                "🎮 Xbox controller connected (slot {0})   •   LS: X={1,6} Y={2,6}   RS: X={3,6} Y={4,6}   RT={5,3} LT={6,3}   Buttons: {7}",
                "🎮 Xbox контроллер подключён (слот {0})   •   ЛС: X={1,6} Y={2,6}   ПС: X={3,6} Y={4,6}   RT={5,3} LT={6,3}   Кнопки: {7}"
            },
            ["audio_idle"] = new[]
            {
                "🔊 Audio: game → TV (HDMI), other apps → speakers (automatic in GAME mode)",
                "🔊 Звук: игра → TV (HDMI), остальные приложения → динамики (автоматически в режиме ИГРА)"
            },
            ["audio_routed"] = new[]
            {
                "🔊 Audio: game → {0} (HDMI)   •   other apps → {1}",
                "🔊 Звук: игра → {0} (HDMI)   •   остальные приложения → {1}"
            },
            ["audio_error"] = new[]
            {
                "🔊 Audio routing error: {0}",
                "🔊 Ошибка маршрутизации звука: {0}"
            },
            ["hotkeys"] = new[]
            {
                "Ctrl+G — switch mode   •   Alt+← / Alt+→ — choose office monitor   •   Esc — leave game mode",
                "Ctrl+G — переключить режим   •   Alt+← / Alt+→ — выбрать монитор офиса   •   Esc — выход из игрового режима"
            },
            ["minimize_check"] = new[]
            {
                "Minimize to tray after selecting a mode",
                "Сворачивать в трей после выбора режима"
            },
            ["hide_btn"] = new[] { "Minimize to tray", "Свернуть в трей" },
            ["move_btn"] = new[] { "Move game to TV", "Перенести игру на TV" },
            ["exit_btn"] = new[] { "Exit", "Выход" },
            ["tray_open"] = new[] { "Open panel", "Открыть панель" },
            ["tray_office"] = new[] { "Office mode", "Режим ОФИС" },
            ["tray_game"] = new[] { "Game mode", "Режим ИГРА" },
            ["tray_exit"] = new[] { "Exit", "Выход" },
            ["tray_tip_office"] = new[] { "Dual Monitor Splitter — OFFICE", "Dual Monitor Splitter — ОФИС" },
            ["tray_tip_game"] = new[] { "Dual Monitor Splitter — GAME", "Dual Monitor Splitter — ИГРА" },
            ["lang_en"] = new[] { "🌐 English", "🌐 English" },
            ["lang_ru"] = new[] { "🌐 Русский", "🌐 Русский" }
        };

        private static string SettingsPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "DualMonitorSplitter", "settings.ini");

        public static string Get(string key, AppLanguage lang)
        {
            return Strings.TryGetValue(key, out string[] values) ? values[(int)lang] : key;
        }

        public static string Format(string key, AppLanguage lang, params object[] args)
        {
            return string.Format(Get(key, lang), args);
        }

        public static AppLanguage LoadLanguage()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string text = File.ReadAllText(SettingsPath).Trim();
                    if (text.Equals("ru", StringComparison.OrdinalIgnoreCase))
                        return AppLanguage.Russian;
                }
            }
            catch
            {
                // игнорируем ошибки чтения — используем язык по умолчанию
            }
            return AppLanguage.English;
        }

        public static void SaveLanguage(AppLanguage lang)
        {
            try
            {
                string dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);
                File.WriteAllText(SettingsPath, lang == AppLanguage.Russian ? "ru" : "en");
            }
            catch
            {
                // игнорируем ошибки записи
            }
        }
    }
}
