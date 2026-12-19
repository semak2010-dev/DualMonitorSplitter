using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;

namespace DualMonitorSplitter
{
    /// <summary>
    /// Изоляция ввода в игровом режиме:
    ///  - курсор мыши удерживается на мониторе офиса (ClipCursor);
    ///  - клавиатура блокируется, когда в фокусе окно на игровом мониторе
    ///    (низкоуровневый хук WH_KEYBOARD_LL).
    /// Горячая клавиша Ctrl+G всегда пропускается, чтобы можно было выйти из режима.
    /// </summary>
    public static class InputIsolation
    {
        private const int WH_KEYBOARD_LL = 13;
        private const int VK_CONTROL = 0x11;

        private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc lpfn, IntPtr hMod, uint dwThreadId);

        [DllImport("user32.dll")]
        private static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        private static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", EntryPoint = "ClipCursor")]
        private static extern bool ClipCursorRect(ref RECT lpRect);

        [DllImport("user32.dll", EntryPoint = "ClipCursor")]
        private static extern bool ClipCursorNull(IntPtr lpRect);

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr GetModuleHandle(string lpModuleName);

        private static IntPtr _hook = IntPtr.Zero;
        private static LowLevelKeyboardProc _proc;
        private static Rectangle _office;
        private static Rectangle _game;
        private static bool _active;
        private static readonly uint OwnPid = (uint)Process.GetCurrentProcess().Id;

        public static bool Active => _active;

        public static void Enable(Rectangle office, Rectangle game)
        {
            _office = office;
            _game = game;
            _active = true;
            ClipToOffice();
            if (_hook == IntPtr.Zero)
            {
                _proc = HookCallback;
                _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _proc, GetModuleHandle(null), 0);
            }
        }

        public static void Disable()
        {
            _active = false;
            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
            ClipCursorNull(IntPtr.Zero);
        }

        public static void ClipToOffice()
        {
            if (!_active) return;
            var r = new RECT { Left = _office.Left, Top = _office.Top, Right = _office.Right, Bottom = _office.Bottom };
            ClipCursorRect(ref r);
        }

        public static void ReleaseClip()
        {
            ClipCursorNull(IntPtr.Zero);
        }

        private static IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && _active)
            {
                int vk = Marshal.ReadInt32(lParam);
                bool ctrl = (GetAsyncKeyState(VK_CONTROL) & 0x8000) != 0;
                // Разрешаем Ctrl+G (переключение режима) всегда
                if (ctrl && (vk == 'G' || vk == 'g'))
                    return CallNextHookEx(_hook, nCode, wParam, lParam);

                if (IsForegroundOnGameMonitor())
                    return (IntPtr)1; // блокируем клавишу
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        private static bool IsForegroundOnGameMonitor()
        {
            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return false;

            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == OwnPid) return false;

            if (!GetWindowRect(hwnd, out RECT r)) return false;
            int cx = (r.Left + r.Right) / 2;
            int cy = (r.Top + r.Bottom) / 2;
            return cx >= _game.Left && cx < _game.Right && cy >= _game.Top && cy < _game.Bottom;
        }
    }
}
