using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace DualMonitorSplitter
{
    /// <summary>
    /// Определение дружественных имён мониторов (BenQ, SAMSUNG и т.п.)
    /// и переключение Windows в режим расширенного рабочего стола (Extend).
    /// </summary>
    public static class MonitorInfo
    {
        private const uint QDC_ONLY_ACTIVE_PATHS = 2;
        private const int SDC_TOPOLOGY_EXTEND = 0x00000004;
        private const int SDC_APPLY = 0x00000080;

        [StructLayout(LayoutKind.Sequential)]
        private struct LUID { public uint LowPart; public int HighPart; }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_RATIONAL { public uint Numerator; public uint Denominator; }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_SOURCE_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_TARGET_INFO
        {
            public LUID adapterId;
            public uint id;
            public uint modeInfoIdx;
            public uint outputTechnology;
            public uint rotation;
            public uint scaling;
            public DISPLAYCONFIG_RATIONAL refreshRate;
            public uint scanLineOrdering;
            public int targetAvailable;
            public uint statusFlags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_PATH_INFO
        {
            public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo;
            public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo;
            public uint flags;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_MODE_INFO
        {
            public uint infoType;
            public uint id;
            public LUID adapterId;
            public ulong pad1, pad2, pad3, pad4, pad5, pad6;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DISPLAYCONFIG_DEVICE_INFO_HEADER
        {
            public uint type;
            public uint size;
            public LUID adapterId;
            public uint id;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_SOURCE_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string viewGdiDeviceName;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct DISPLAYCONFIG_TARGET_DEVICE_NAME
        {
            public DISPLAYCONFIG_DEVICE_INFO_HEADER header;
            public uint flags;
            public uint outputTechnology;
            public ushort edidManufactureId;
            public ushort edidProductCodeId;
            public uint connectorInstance;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string monitorFriendlyDeviceName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string monitorDevicePath;
        }

        [DllImport("user32.dll")]
        private static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);

        [DllImport("user32.dll")]
        private static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements,
            [Out] DISPLAYCONFIG_PATH_INFO[] pathInfoArray, ref uint numModeInfoArrayElements,
            [Out] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, IntPtr currentTopologyId);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_SOURCE_DEVICE_NAME deviceName);

        [DllImport("user32.dll")]
        private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_TARGET_DEVICE_NAME deviceName);

        [DllImport("user32.dll")]
        private static extern int SetDisplayConfig(uint numPathArrayElements, [In] DISPLAYCONFIG_PATH_INFO[] pathArray,
            uint numModeInfoArrayElements, [In] DISPLAYCONFIG_MODE_INFO[] modeInfoArray, uint flags);

        /// <summary>
        /// Возвращает карту: "\\.\DISPLAY1" -> "BenQ GW2255".
        /// </summary>
        public static Dictionary<string, string> GetFriendlyNames()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                int err = GetDisplayConfigBufferSizes(QDC_ONLY_ACTIVE_PATHS, out uint paths, out uint modes);
                if (err != 0 || paths == 0) return result;

                var pathArr = new DISPLAYCONFIG_PATH_INFO[paths];
                var modeArr = new DISPLAYCONFIG_MODE_INFO[modes];
                err = QueryDisplayConfig(QDC_ONLY_ACTIVE_PATHS, ref paths, pathArr, ref modes, modeArr, IntPtr.Zero);
                if (err != 0) return result;

                for (int i = 0; i < paths; i++)
                {
                    var src = new DISPLAYCONFIG_SOURCE_DEVICE_NAME();
                    src.header.type = 1;
                    src.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_SOURCE_DEVICE_NAME>();
                    src.header.adapterId = pathArr[i].sourceInfo.adapterId;
                    src.header.id = pathArr[i].sourceInfo.id;
                    if (DisplayConfigGetDeviceInfo(ref src) != 0) continue;

                    var tgt = new DISPLAYCONFIG_TARGET_DEVICE_NAME();
                    tgt.header.type = 2;
                    tgt.header.size = (uint)Marshal.SizeOf<DISPLAYCONFIG_TARGET_DEVICE_NAME>();
                    tgt.header.adapterId = pathArr[i].targetInfo.adapterId;
                    tgt.header.id = pathArr[i].targetInfo.id;
                    if (DisplayConfigGetDeviceInfo(ref tgt) != 0) continue;

                    string gdi = src.viewGdiDeviceName;
                    string name = tgt.monitorFriendlyDeviceName;
                    if (!string.IsNullOrEmpty(gdi) && !string.IsNullOrEmpty(name))
                        result[gdi] = name;
                }
            }
            catch
            {
                // при ошибке используем имена по умолчанию (Display 1 / Display 2)
            }
            return result;
        }

        public static string ResolveName(Dictionary<string, string> map, Screen screen, int index)
        {
            if (map != null && screen != null && map.TryGetValue(screen.DeviceName, out string name) && !string.IsNullOrEmpty(name))
                return name;
            return "Display " + (index + 1);
        }

        /// <summary>
        /// Если Windows показывает только один экран, пытается включить режим «Расширить».
        /// </summary>
        public static void EnsureExtended()
        {
            try
            {
                if (Screen.AllScreens.Length < 2)
                    SetDisplayConfig(0, null, 0, null, SDC_TOPOLOGY_EXTEND | SDC_APPLY);
            }
            catch
            {
                // игнорируем
            }
        }
    }
}
