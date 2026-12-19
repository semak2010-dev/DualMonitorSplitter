using System;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace DualMonitorSplitter
{
    public enum WorkMode
    {
        Office,
        Game
    }

    public class MainForm : Form
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_ALT = 0x0001;
        private const uint MOD_CONTROL = 0x0002;
        private const uint MOD_NOREPEAT = 0x4000;

        private const int HOTKEY_TOGGLE = 1001;
        private const int HOTKEY_OFFICE_LEFT = 1002;
        private const int HOTKEY_OFFICE_RIGHT = 1003;

        private WorkMode _mode = WorkMode.Office;
        private bool _officeIsLeft = true;
        private bool _inTray;
        private AppLanguage _lang = AppLanguage.English;

        private readonly XboxController _xbox = new XboxController();
        private System.Windows.Forms.Timer _timer;
        private NotifyIcon _tray;
        private ContextMenuStrip _trayMenu;

        private Label _title;
        private Label _subtitle;
        private Button _officeBtn;
        private Button _gameBtn;
        private Label _modeLabel;
        private Label _monitorsLabel;
        private Label _monitorPickLabel;
        private Button _officeLeftBtn;
        private Button _officeRightBtn;
        private Label _gamepadLabel;
        private Label _audioLabel;
        private Label _hotkeysLabel;
        private CheckBox _minimizeCheck;
        private Button _hideBtn;
        private Button _exitBtn;
        private Button _langBtn;
        private Button _moveBtn;

        private IntPtr _lastExternalWindow = IntPtr.Zero;
        private readonly uint _ownPid = (uint)Process.GetCurrentProcess().Id;
        private readonly System.Collections.Generic.List<uint> _audioRoutedPids = new System.Collections.Generic.List<uint>();
        private int _tickCount;
        private DateTime _lastToggle = DateTime.MinValue;

        private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vkey);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsZoomed(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        private const int GWL_STYLE = -16;
        private const int WS_CAPTION = 0x00C00000;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);

        [DllImport("user32.dll")]
        private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        private const uint SWP_NOZORDER = 0x0004;
        private const uint SWP_NOACTIVATE = 0x0010;
        private const uint SWP_SHOWWINDOW = 0x0040;
        private const int SW_RESTORE = 9;
        private const int SW_MAXIMIZE = 3;

        public MainForm()
        {
            Text = "Dual Monitor Splitter";
            BackColor = Color.FromArgb(24, 24, 30);
            ForeColor = Color.FromArgb(220, 220, 225);
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = Screen.PrimaryScreen.Bounds;
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            KeyPreview = true;
            DoubleBuffered = true;

            _lang = Localization.LoadLanguage();
            _officeIsLeft = Screen.PrimaryScreen.DeviceName == LeftScreen.DeviceName;

            BuildUi();
            BuildTray();
            ApplyLanguage();

            _timer = new System.Windows.Forms.Timer { Interval = 50 };
            _timer.Tick += Timer_Tick;
            _timer.Start();

            Load += (s, e) => { LayoutUi(); UpdateUi(); };
            Resize += (s, e) => LayoutUi();
            KeyDown += MainForm_KeyDown;
        }

        // ---------- Жизненный цикл окна ----------

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RegisterHotKey(Handle, HOTKEY_TOGGLE, MOD_CONTROL | MOD_NOREPEAT, (uint)Keys.G);
            RegisterHotKey(Handle, HOTKEY_OFFICE_LEFT, MOD_ALT | MOD_NOREPEAT, (uint)Keys.Left);
            RegisterHotKey(Handle, HOTKEY_OFFICE_RIGHT, MOD_ALT | MOD_NOREPEAT, (uint)Keys.Right);
        }

        protected override void OnHandleDestroyed(EventArgs e)
        {
            UnregisterHotKey(Handle, HOTKEY_TOGGLE);
            UnregisterHotKey(Handle, HOTKEY_OFFICE_LEFT);
            UnregisterHotKey(Handle, HOTKEY_OFFICE_RIGHT);
            base.OnHandleDestroyed(e);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_TOGGLE) ToggleMode();
                else if (id == HOTKEY_OFFICE_LEFT) SetOfficeLeft(true);
                else if (id == HOTKEY_OFFICE_RIGHT) SetOfficeLeft(false);
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            InputIsolation.Disable();
            foreach (uint p in _audioRoutedPids)
                AudioRouting.SetAppEndpoint(p, "");
            _audioRoutedPids.Clear();
            AudioRouting.Restore();
            if (_timer != null) _timer.Stop();
            if (_tray != null)
            {
                _tray.Visible = false;
                _tray.Dispose();
            }
            base.OnFormClosing(e);
        }

        // ---------- Построение интерфейса ----------

        private void BuildUi()
        {
            _title = MakeLabel("Dual Monitor Splitter", 34f, FontStyle.Bold, Color.FromArgb(97, 218, 251));

            _subtitle = MakeLabel("", 14f, FontStyle.Regular, Color.FromArgb(180, 180, 190));

            _officeBtn = MakeModeButton("", Color.FromArgb(40, 167, 69));
            _officeBtn.Click += (s, e) => SetMode(WorkMode.Office, true);

            _gameBtn = MakeModeButton("", Color.FromArgb(220, 53, 69));
            _gameBtn.Click += (s, e) => SetMode(WorkMode.Game, true);

            _modeLabel = MakeLabel("", 22f, FontStyle.Bold, Color.White);
            _monitorsLabel = MakeLabel("", 13f, FontStyle.Regular, Color.FromArgb(190, 190, 200));

            _monitorPickLabel = MakeLabel("", 12f, FontStyle.Regular, Color.FromArgb(170, 170, 180));
            _officeLeftBtn = MakePickButton("");
            _officeLeftBtn.Click += (s, e) => SetOfficeLeft(true);
            _officeRightBtn = MakePickButton("");
            _officeRightBtn.Click += (s, e) => SetOfficeLeft(false);

            _gamepadLabel = MakeLabel("", 14f, FontStyle.Regular, Color.FromArgb(190, 190, 200));
            _audioLabel = MakeLabel("", 13f, FontStyle.Regular, Color.FromArgb(170, 200, 230));
            _hotkeysLabel = MakeLabel("", 11f, FontStyle.Regular, Color.FromArgb(140, 140, 150));

            _minimizeCheck = new CheckBox
            {
                Text = "",
                AutoSize = true,
                Checked = true,
                ForeColor = Color.FromArgb(200, 200, 210),
                BackColor = Color.Transparent,
                Font = new Font("Segoe UI", 11f)
            };

            _hideBtn = new Button
            {
                Text = "",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 45, 55),
                ForeColor = Color.FromArgb(220, 220, 225),
                Font = new Font("Segoe UI", 11f),
                Size = new Size(170, 44)
            };
            _hideBtn.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 95);
            _hideBtn.Click += (s, e) => MinimizeToTray();

            _exitBtn = new Button
            {
                Text = "",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(120, 40, 45),
                ForeColor = Color.White,
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Size = new Size(120, 44)
            };
            _exitBtn.FlatAppearance.BorderColor = Color.FromArgb(160, 60, 65);
            _exitBtn.Click += (s, e) => Close();

            _langBtn = MakePickButton("");
            _langBtn.Click += (s, e) => ToggleLanguage();

            _moveBtn = new Button
            {
                Text = "",
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 45, 55),
                ForeColor = Color.FromArgb(220, 220, 225),
                Font = new Font("Segoe UI", 11f, FontStyle.Bold),
                Size = new Size(240, 44)
            };
            _moveBtn.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 95);
            _moveBtn.Click += (s, e) => MoveGameWindowToGameMonitor();

            Controls.AddRange(new Control[]
            {
                _title, _subtitle, _officeBtn, _gameBtn, _modeLabel, _monitorsLabel,
                _monitorPickLabel, _officeLeftBtn, _officeRightBtn,
                _gamepadLabel, _audioLabel, _hotkeysLabel, _minimizeCheck, _hideBtn, _exitBtn, _langBtn, _moveBtn
            });
            _langBtn.BringToFront();
        }

        private static Button MakePickButton(string text)
        {
            return new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 38, 48),
                ForeColor = Color.FromArgb(235, 235, 240),
                Font = new Font("Segoe UI", 12f, FontStyle.Bold),
                FlatAppearance = { BorderSize = 2, BorderColor = Color.FromArgb(100, 100, 115) }
            };
        }

        private static Label MakeLabel(string text, float size, FontStyle style, Color color)
        {
            return new Label
            {
                Text = text,
                Font = new Font("Segoe UI", size, style),
                ForeColor = color,
                BackColor = Color.Transparent,
                AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter
            };
        }

        private static Button MakeModeButton(string text, Color accent)
        {
            var b = new Button
            {
                Text = text,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(38, 38, 48),
                ForeColor = Color.FromArgb(235, 235, 240),
                Font = new Font("Segoe UI", 16f, FontStyle.Bold),
                FlatAppearance = { BorderSize = 3, BorderColor = accent }
            };
            return b;
        }

        private void LayoutUi()
        {
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            _title.SetBounds(0, 40, w, 60);
            _subtitle.SetBounds(0, 105, w, 30);

            int bw = Math.Min(440, (w - 120) / 2);
            int bh = 200;
            int by = 180;
            _officeBtn.SetBounds(w / 2 - bw - 15, by, bw, bh);
            _gameBtn.SetBounds(w / 2 + 15, by, bw, bh);

            _modeLabel.SetBounds(0, by + bh + 25, w, 40);
            _monitorsLabel.SetBounds(0, by + bh + 65, w, 30);
            _monitorPickLabel.SetBounds(0, by + bh + 105, w, 24);
            _officeLeftBtn.SetBounds(w / 2 - 230, by + bh + 132, 220, 40);
            _officeRightBtn.SetBounds(w / 2 + 10, by + bh + 132, 220, 40);
            _gamepadLabel.SetBounds(0, by + bh + 190, w, 30);
            _audioLabel.SetBounds(0, by + bh + 225, w, 30);

            _minimizeCheck.Location = new Point(40, h - 110);
            _hideBtn.Location = new Point(w - 170 - 120 - 30, h - 80);
            _exitBtn.Location = new Point(w - 120 - 30, h - 80);
            _langBtn.SetBounds(w - 180, 24, 150, 40);
            _moveBtn.Location = new Point(40, h - 165);

            _hotkeysLabel.SetBounds(0, h - 45, w, 25);
        }

        // ---------- Трей ----------

        private void BuildTray()
        {
            _trayMenu = new ContextMenuStrip();
            RefreshTrayMenu();

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Application,
                Text = "Dual Monitor Splitter",
                ContextMenuStrip = _trayMenu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => ShowUi();
        }

        private void RefreshTrayMenu()
        {
            if (_trayMenu == null) return;
            _trayMenu.Items.Clear();
            _trayMenu.Items.Add(L("tray_open"), null, (s, e) => ShowUi());
            _trayMenu.Items.Add(L("tray_office"), null, (s, e) => SetMode(WorkMode.Office, true));
            _trayMenu.Items.Add(L("tray_game"), null, (s, e) => SetMode(WorkMode.Game, true));
            _trayMenu.Items.Add(new ToolStripSeparator());
            _trayMenu.Items.Add(L("tray_exit"), null, (s, e) => Close());
        }

        private string L(string key) => Localization.Get(key, _lang);

        private void ApplyLanguage()
        {
            _subtitle.Text = L("subtitle");
            _monitorPickLabel.Text = L("pick_label");
            _officeLeftBtn.Text = L("left_monitor");
            _officeRightBtn.Text = L("right_monitor");
            _hotkeysLabel.Text = L("hotkeys");
            _minimizeCheck.Text = L("minimize_check");
            _hideBtn.Text = L("hide_btn");
            _moveBtn.Text = L("move_btn");
            _exitBtn.Text = L("exit_btn");
            _langBtn.Text = _lang == AppLanguage.English ? L("lang_en") : L("lang_ru");
            RefreshTrayMenu();
            UpdateUi();
            UpdateGamepadLabel();
            UpdateAudioLabel();
        }

        private void ToggleLanguage()
        {
            _lang = _lang == AppLanguage.English ? AppLanguage.Russian : AppLanguage.English;
            Localization.SaveLanguage(_lang);
            ApplyLanguage();
        }

        private void MinimizeToTray()
        {
            _inTray = true;
            ShowInTaskbar = false;
            Hide();
            if (_mode == WorkMode.Game)
                InputIsolation.ClipToOffice();
        }

        private void ShowUi()
        {
            _inTray = false;
            ShowInTaskbar = true;
            Show();
            Bounds = Screen.PrimaryScreen.Bounds;
            WindowState = FormWindowState.Maximized;
            TopMost = true;
            Activate();
            // Пока окно открыто, курсор не удерживаем, чтобы можно было нажимать кнопки
            InputIsolation.ReleaseClip();
        }

        // ---------- Режимы ----------

        private Screen LeftScreen => Screen.AllScreens.OrderBy(s => s.Bounds.X).First();
        private Screen RightScreen => Screen.AllScreens.OrderBy(s => s.Bounds.X).Last();
        private Screen OfficeScreen => _officeIsLeft ? LeftScreen : RightScreen;
        private Screen GameScreen => _officeIsLeft ? RightScreen : LeftScreen;

        private void ToggleMode()
        {
            // защита от двойного срабатывания (WM_HOTKEY + KeyDown приходят одновременно)
            if ((DateTime.Now - _lastToggle).TotalMilliseconds < 400) return;
            _lastToggle = DateTime.Now;
            SetMode(_mode == WorkMode.Office ? WorkMode.Game : WorkMode.Office, true);
        }

        private void SetOfficeLeft(bool left)
        {
            _officeIsLeft = left;
            if (_mode == WorkMode.Game)
            {
                InputIsolation.Enable(OfficeScreen.Bounds, GameScreen.Bounds);
                if (!_inTray) InputIsolation.ReleaseClip();
            }
            UpdateUi();
        }

        private void SetMode(WorkMode mode, bool minimize)
        {
            _mode = mode;

            if (mode == WorkMode.Game)
            {
                MonitorInfo.EnsureExtended();
                InputIsolation.Enable(OfficeScreen.Bounds, GameScreen.Bounds);
                RouteGameAudio();
            }
            else
            {
                InputIsolation.Disable();
                foreach (uint p in _audioRoutedPids)
                    AudioRouting.SetAppEndpoint(p, "");
                _audioRoutedPids.Clear();
                AudioRouting.Restore();
            }

            UpdateUi();
            UpdateAudioLabel();

            if (minimize && _minimizeCheck.Checked)
                MinimizeToTray();
            else if (mode == WorkMode.Game)
                InputIsolation.ReleaseClip();
        }

        private void TrackForegroundWindow()
        {
            IntPtr h = GetForegroundWindow();
            if (h == IntPtr.Zero || h == Handle) return;

            GetWindowThreadProcessId(h, out uint pid);
            if (pid == _ownPid) return;
            if (!IsWindowVisible(h)) return;

            var cls = new StringBuilder(128);
            GetClassName(h, cls, cls.Capacity);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd")
                return;

            if (!GetWindowRect(h, out RECT r)) return;
            if (r.Right - r.Left < 300 || r.Bottom - r.Top < 200) return;

            _lastExternalWindow = h;
        }

        private void MoveGameWindowToGameMonitor()
        {
            if (_lastExternalWindow == IntPtr.Zero || !IsWindow(_lastExternalWindow))
                return;

            Rectangle g = GameScreen.Bounds;
            if (IsZoomed(_lastExternalWindow))
                ShowWindow(_lastExternalWindow, SW_RESTORE);

            SetWindowPos(_lastExternalWindow, IntPtr.Zero, g.Left, g.Top, g.Width, g.Height,
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            ShowWindow(_lastExternalWindow, SW_MAXIMIZE);
        }

        // ---------- Маршрутизация звука ----------

        private string MonitorNameOf(Screen screen)
        {
            var names = MonitorInfo.GetFriendlyNames();
            Screen[] screens = Screen.AllScreens;
            int idx = Array.FindIndex(screens, s => s.DeviceName == screen.DeviceName);
            return MonitorInfo.ResolveName(names, screen, idx >= 0 ? idx : 0);
        }

        /// <summary>
        /// Подходит ли окно как «игра» на данном мониторе:
        /// видимое, без заголовка окна (полноэкранное), не рабочий стол/панель задач
        /// и целиком лежит в границах монитора (не растянуто на оба экрана).
        /// </summary>
        private bool IsFullscreenGameWindow(IntPtr h, RECT r, Rectangle monitor, int minCoveragePercent)
        {
            if (!IsWindowVisible(h)) return false;
            GetWindowThreadProcessId(h, out uint pid);
            if (pid == _ownPid || pid == 0) return false;

            var cls = new StringBuilder(128);
            GetClassName(h, cls, cls.Capacity);
            string c = cls.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd" ||
                c == "Windows.UI.Core.CoreWindow" || c == "ApplicationFrameWindow" ||
                c == "XamlExplorerHostIslandWindow_WASDK" || c == "EdgeUiInputTopWndClass" ||
                c == "CEF-OSC-WIDGET" || c == "MultitaskingViewFrame" || c == "TaskListThumbnailWnd")
                return false;

            // системные окна Windows (например, TextInputHost — панель ввода/эмодзи) не считаем игрой
            try
            {
                string path = Process.GetProcessById((int)pid).MainModule.FileName ?? "";
                if (path.StartsWith(Environment.GetFolderPath(Environment.SpecialFolder.Windows), StringComparison.OrdinalIgnoreCase))
                    return false;
            }
            catch
            {
                // не удалось получить путь процесса — пропускаем проверку
            }

            int style = GetWindowLong(h, GWL_STYLE);
            if ((style & WS_CAPTION) != 0) return false;

            // окно должно целиком помещаться в монитор (допуск на рамки 16 px)
            const int tol = 16;
            if (r.Left < monitor.Left - tol || r.Top < monitor.Top - tol ||
                r.Right > monitor.Right + tol || r.Bottom > monitor.Bottom + tol)
                return false;

            int ix1 = Math.Max(r.Left, monitor.Left);
            int iy1 = Math.Max(r.Top, monitor.Top);
            int ix2 = Math.Min(r.Right, monitor.Right);
            int iy2 = Math.Min(r.Bottom, monitor.Bottom);
            long inter = (long)Math.Max(0, ix2 - ix1) * Math.Max(0, iy2 - iy1);
            long area = Math.Max(1, (long)monitor.Width * monitor.Height);
            return inter * 100 / area >= minCoveragePercent;
        }

        /// <summary>
        /// Ищет процессы, чьи окна занимают большую часть игрового монитора (запущенная игра).
        /// </summary>
        private System.Collections.Generic.List<uint> FindFullscreenProcessesOnGameMonitor()
        {
            Rectangle g = GameScreen.Bounds;
            var result = new System.Collections.Generic.List<uint>();

            EnumWindows((h, l) =>
            {
                if (!GetWindowRect(h, out RECT r)) return true;
                if (!IsFullscreenGameWindow(h, r, g, 60)) return true;

                GetWindowThreadProcessId(h, out uint pid);
                if (!result.Contains(pid)) result.Add(pid);
                return true;
            }, IntPtr.Zero);

            return result;
        }

        private void RouteGameAudio()
        {
            if (_mode != WorkMode.Game) return;

            var pids = FindFullscreenProcessesOnGameMonitor();
            if (pids.Count == 0)
            {
                // Игра ещё на офисном мониторе — переносим её на игровой (TV)
                MoveFullscreenGameToGameMonitor();
                pids = FindFullscreenProcessesOnGameMonitor();
            }
            if (pids.Count == 0) return;

            bool same = pids.Count == _audioRoutedPids.Count;
            if (same)
            {
                foreach (uint p in pids)
                    if (!_audioRoutedPids.Contains(p)) { same = false; break; }
            }
            if (same && AudioRouting.IsGameRouted) return;

            // снять назначение с процессов, которых больше нет на игровом мониторе
            foreach (uint old in _audioRoutedPids)
                if (!pids.Contains(old)) AudioRouting.SetAppEndpoint(old, "");

            string gameMonitorName = MonitorNameOf(GameScreen);
            bool ok = AudioRouting.RouteGame(pids[0], gameMonitorName);
            if (ok && AudioRouting.TvDevice != null)
            {
                for (int i = 1; i < pids.Count; i++)
                    AudioRouting.SetAppEndpoint(pids[i], AudioRouting.TvDevice.Id);
                _audioRoutedPids.Clear();
                _audioRoutedPids.AddRange(pids);
            }

            UpdateAudioLabel();
        }

        /// <summary>
        /// Ищет полноэкранное окно (занимает ~весь экран) на офисном мониторе.
        /// </summary>
        private IntPtr FindFullscreenWindowOnOfficeMonitor()
        {
            Rectangle o = OfficeScreen.Bounds;
            IntPtr best = IntPtr.Zero;
            long bestArea = 0;

            EnumWindows((h, l) =>
            {
                if (!GetWindowRect(h, out RECT r)) return true;
                if (!IsFullscreenGameWindow(h, r, o, 98)) return true;

                int ix1 = Math.Max(r.Left, o.Left);
                int iy1 = Math.Max(r.Top, o.Top);
                int ix2 = Math.Min(r.Right, o.Right);
                int iy2 = Math.Min(r.Bottom, o.Bottom);
                long inter = (long)Math.Max(0, ix2 - ix1) * Math.Max(0, iy2 - iy1);
                if (inter > bestArea)
                {
                    bestArea = inter;
                    best = h;
                }
                return true;
            }, IntPtr.Zero);

            return best;
        }

        private void MoveFullscreenGameToGameMonitor()
        {
            IntPtr h = FindFullscreenWindowOnOfficeMonitor();
            if (h == IntPtr.Zero) return;

            Rectangle g = GameScreen.Bounds;
            if (IsZoomed(h))
                ShowWindow(h, SW_RESTORE);

            SetWindowPos(h, IntPtr.Zero, g.Left, g.Top, g.Width, g.Height,
                SWP_NOZORDER | SWP_NOACTIVATE | SWP_SHOWWINDOW);
            ShowWindow(h, SW_MAXIMIZE);
            _lastExternalWindow = h;
        }

        private void UpdateAudioLabel()
        {
            if (_audioLabel == null) return;

            if (_mode == WorkMode.Game && AudioRouting.IsGameRouted &&
                AudioRouting.TvDevice != null && AudioRouting.SpeakersDevice != null)
            {
                _audioLabel.Text = Localization.Format("audio_routed", _lang,
                    AudioRouting.TvDevice.Name, AudioRouting.SpeakersDevice.Name);
            }
            else if (_mode == WorkMode.Game && !string.IsNullOrEmpty(AudioRouting.LastError))
            {
                _audioLabel.Text = Localization.Format("audio_error", _lang, AudioRouting.LastError);
            }
            else
            {
                _audioLabel.Text = L("audio_idle");
            }
        }

        private void UpdateUi()
        {
            bool game = _mode == WorkMode.Game;

            _modeLabel.Text = game ? L("mode_game") : L("mode_office");
            _modeLabel.ForeColor = game ? Color.FromArgb(255, 120, 130) : Color.FromArgb(120, 230, 140);

            _officeBtn.BackColor = !game ? Color.FromArgb(40, 110, 55) : Color.FromArgb(38, 38, 48);
            _gameBtn.BackColor = game ? Color.FromArgb(130, 40, 50) : Color.FromArgb(38, 38, 48);

            var names = MonitorInfo.GetFriendlyNames();
            Screen[] screens = Screen.AllScreens;
            int li = Array.FindIndex(screens, s => s.DeviceName == LeftScreen.DeviceName);
            int ri = Array.FindIndex(screens, s => s.DeviceName == RightScreen.DeviceName);
            string leftName = MonitorInfo.ResolveName(names, LeftScreen, li >= 0 ? li : 0);
            string rightName = MonitorInfo.ResolveName(names, RightScreen, ri >= 0 ? ri : 1);

            string left = LeftScreen.Bounds.Width + "x" + LeftScreen.Bounds.Height;
            string right = RightScreen.Bounds.Width + "x" + RightScreen.Bounds.Height;
            string officeName = _officeIsLeft ? leftName : rightName;
            string gameName = _officeIsLeft ? rightName : leftName;
            string officeRes = _officeIsLeft ? left : right;
            string gameRes = _officeIsLeft ? right : left;

            _monitorsLabel.Text = Localization.Format("monitors", _lang, officeName, officeRes, gameName, gameRes);

            _officeBtn.Text = string.Format(L("office_card"), officeName);
            _gameBtn.Text = string.Format(L("game_card"), gameName);

            _officeLeftBtn.Text = leftName;
            _officeRightBtn.Text = rightName;

            _officeLeftBtn.BackColor = _officeIsLeft ? Color.FromArgb(40, 110, 55) : Color.FromArgb(38, 38, 48);
            _officeRightBtn.BackColor = !_officeIsLeft ? Color.FromArgb(40, 110, 55) : Color.FromArgb(38, 38, 48);

            if (_tray != null)
                _tray.Text = game ? L("tray_tip_game") : L("tray_tip_office");
        }

        // ---------- Таймер: опрос Xbox-контроллера ----------

        private void Timer_Tick(object sender, EventArgs e)
        {
            _xbox.Poll();
            UpdateGamepadLabel();
            TrackForegroundWindow();

            _tickCount++;
            if (_mode == WorkMode.Game && (_tickCount % 20) == 0)
                RouteGameAudio();
        }

        private void UpdateGamepadLabel()
        {
            if (!_xbox.IsConnected)
            {
                SetGamepadLabel(L("gp_disconnected"), Color.FromArgb(150, 150, 160));
                return;
            }

            var pressed = new StringBuilder();
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_A, "A");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_B, "B");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_X, "X");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_Y, "Y");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_LEFT_SHOULDER, "LB");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_RIGHT_SHOULDER, "RB");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_START, "Start");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_BACK, "Back");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_DPAD_UP, "D↑");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_DPAD_DOWN, "D↓");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_DPAD_LEFT, "D←");
            AppendIf(pressed, _xbox.Buttons, XboxController.BTN_DPAD_RIGHT, "D→");

            string text = Localization.Format("gp_connected", _lang,
                _xbox.Slot,
                _xbox.LeftX, _xbox.LeftY,
                _xbox.RightX, _xbox.RightY,
                _xbox.RightTrigger, _xbox.LeftTrigger,
                pressed.Length > 0 ? pressed.ToString() : "—");
            SetGamepadLabel(text, Color.FromArgb(140, 230, 160));
        }

        private string _lastGpText;
        private Color _lastGpColor;

        private void SetGamepadLabel(string text, Color color)
        {
            if (text == _lastGpText && color == _lastGpColor) return;
            _lastGpText = text;
            _lastGpColor = color;
            _gamepadLabel.Text = text;
            _gamepadLabel.ForeColor = color;
        }

        private static void AppendIf(StringBuilder sb, ushort buttons, ushort mask, string name)
        {
            if ((buttons & mask) != 0)
            {
                if (sb.Length > 0) sb.Append(' ');
                sb.Append(name);
            }
        }

        // ---------- Клавиатура ----------

        private void MainForm_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Escape)
            {
                if (_mode == WorkMode.Game)
                {
                    SetMode(WorkMode.Office, false);
                }
                else
                {
                    MinimizeToTray();
                }
                e.SuppressKeyPress = true;
            }
            else if (e.Control && e.KeyCode == Keys.G)
            {
                ToggleMode();
                e.SuppressKeyPress = true;
            }
        }
    }
}
