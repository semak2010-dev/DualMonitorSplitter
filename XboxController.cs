using System;
using System.Runtime.InteropServices;

namespace DualMonitorSplitter
{
    /// <summary>
    /// Чтение стандартного Xbox-контроллера через XInput (xinput1_4.dll).
    /// Работает с Xbox 360 / Xbox One / Xbox Series X|S без дополнительных драйверов.
    /// </summary>
    public class XboxController
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_GAMEPAD
        {
            public ushort wButtons;
            public byte bLeftTrigger;
            public byte bRightTrigger;
            public short sThumbLX;
            public short sThumbLY;
            public short sThumbRX;
            public short sThumbRY;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct XINPUT_STATE
        {
            public uint dwPacketNumber;
            public XINPUT_GAMEPAD Gamepad;
        }

        [DllImport("xinput1_4.dll", EntryPoint = "XInputGetState")]
        private static extern uint XInputGetState(uint dwUserIndex, out XINPUT_STATE pState);

        public const ushort BTN_DPAD_UP = 0x0001;
        public const ushort BTN_DPAD_DOWN = 0x0002;
        public const ushort BTN_DPAD_LEFT = 0x0004;
        public const ushort BTN_DPAD_RIGHT = 0x0008;
        public const ushort BTN_START = 0x0010;
        public const ushort BTN_BACK = 0x0020;
        public const ushort BTN_LEFT_THUMB = 0x0040;
        public const ushort BTN_RIGHT_THUMB = 0x0080;
        public const ushort BTN_LEFT_SHOULDER = 0x0100;
        public const ushort BTN_RIGHT_SHOULDER = 0x0200;
        public const ushort BTN_A = 0x1000;
        public const ushort BTN_B = 0x2000;
        public const ushort BTN_X = 0x4000;
        public const ushort BTN_Y = 0x8000;

        public bool IsConnected { get; private set; }
        public int Slot { get; private set; } = -1;
        public ushort Buttons { get; private set; }
        public byte LeftTrigger { get; private set; }
        public byte RightTrigger { get; private set; }
        public short LeftX { get; private set; }
        public short LeftY { get; private set; }
        public short RightX { get; private set; }
        public short RightY { get; private set; }

        public void Poll()
        {
            try
            {
                for (uint i = 0; i < 4; i++)
                {
                    if (XInputGetState(i, out XINPUT_STATE state) == 0)
                    {
                        IsConnected = true;
                        Slot = (int)i;
                        XINPUT_GAMEPAD g = state.Gamepad;
                        Buttons = g.wButtons;
                        LeftTrigger = g.bLeftTrigger;
                        RightTrigger = g.bRightTrigger;
                        LeftX = g.sThumbLX;
                        LeftY = g.sThumbLY;
                        RightX = g.sThumbRX;
                        RightY = g.sThumbRY;
                        return;
                    }
                }
            }
            catch (DllNotFoundException)
            {
                // xinput1_4.dll отсутствует (очень старая ОС) — считаем, что геймпад не подключён
            }

            IsConnected = false;
            Slot = -1;
            Buttons = 0;
            LeftTrigger = 0;
            RightTrigger = 0;
            LeftX = 0;
            LeftY = 0;
            RightX = 0;
            RightY = 0;
        }
    }
}
