using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace DualMonitorSplitter
{
    /// <summary>
    /// Управление аудиоустройствами Windows:
    ///  - выбор устройства вывода для конкретного приложения (игра -> HDMI телевизора);
    ///  - выбор системного устройства вывода по умолчанию (остальные приложения -> динамики).
    /// Используются встроенные API Windows (Core Audio / IPolicyConfig / IAudioPolicyConfigFactory),
    /// никаких внешних утилит не требуется.
    /// </summary>
    public static class AudioRouting
    {
        // ---------- Структуры и интерфейсы ----------

        [StructLayout(LayoutKind.Sequential)]
        private struct PROPERTYKEY
        {
            public Guid fmtid;
            public uint pid;
        }

        [ComImport, Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClient
        {
        }

        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
        private class MMDeviceEnumeratorComObject
        {
        }

        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice device);
            [PreserveSig] int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);
            [PreserveSig] int RegisterEndpointNotificationCallback(IntPtr client);
            [PreserveSig] int UnregisterEndpointNotificationCallback(IntPtr client);
        }

        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, out IntPtr iface);
            [PreserveSig] int OpenPropertyStore(int access, out IntPtr props);
            [PreserveSig] int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);
            [PreserveSig] int GetState(out int state);
        }

        [ComImport, Guid("F8679F50-850A-41CF-9C72-430F290290C8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfig
        {
            [PreserveSig] int GetMixFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr ppFormat);
            [PreserveSig] int GetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bDefault, IntPtr ppFormat);
            [PreserveSig] int ResetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName);
            [PreserveSig] int SetDeviceFormat([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pEndpointFormat, IntPtr mixFormat);
            [PreserveSig] int GetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bDefault, IntPtr pmftDefaultPeriod, IntPtr pmftMinimumPeriod);
            [PreserveSig] int SetProcessingPeriod([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pmftPeriod);
            [PreserveSig] int GetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr pMode);
            [PreserveSig] int SetShareMode([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, IntPtr mode);
            [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bFxStore, IntPtr key, IntPtr pv);
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, int role);
            [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string pszDeviceName, [MarshalAs(UnmanagedType.Bool)] bool bVisible);
        }

        // IAudioPolicyConfigFactory (Windows 11 21H2+)
        [ComImport, Guid("ab3d4648-e242-459f-b02f-541c70306324"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioPolicyConfigFactoryWin11
        {
            void GetIIdsSlot();
            void GetRuntimeClassNameSlot();
            void GetTrustLevelSlot();

            int __incomplete__add_CtxVolumeChange();
            int __incomplete__remove_CtxVolumeChanged();
            int __incomplete__add_RingerVibrateStateChanged();
            int __incomplete__remove_RingerVibrateStateChange();
            int __incomplete__SetVolumeGroupGainForId();
            int __incomplete__GetVolumeGroupGainForId();
            int __incomplete__GetActiveVolumeGroupForEndpointId();
            int __incomplete__GetVolumeGroupsForEndpoint();
            int __incomplete__GetCurrentVolumeContext();
            int __incomplete__SetVolumeGroupMuteForId();
            int __incomplete__GetVolumeGroupMuteForId();
            int __incomplete__SetRingerVibrateState();
            int __incomplete__GetRingerVibrateState();
            int __incomplete__SetPreferredChatApplication();
            int __incomplete__ResetPreferredChatApplication();
            int __incomplete__GetPreferredChatApplication();
            int __incomplete__GetCurrentChatApplications();
            int __incomplete__add_ChatContextChanged();
            int __incomplete__remove_ChatContextChanged();

            [PreserveSig] int SetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, IntPtr deviceId);
            [PreserveSig] int GetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, out IntPtr deviceId);
            [PreserveSig] int ClearAllPersistedApplicationDefaultEndpoints();
        }

        // IAudioPolicyConfigFactory (Windows 10 pre-21H2)
        [ComImport, Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioPolicyConfigFactoryDownlevel
        {
            void GetIIdsSlot();
            void GetRuntimeClassNameSlot();
            void GetTrustLevelSlot();

            int __incomplete__add_CtxVolumeChange();
            int __incomplete__remove_CtxVolumeChanged();
            int __incomplete__add_RingerVibrateStateChanged();
            int __incomplete__remove_RingerVibrateStateChange();
            int __incomplete__SetVolumeGroupGainForId();
            int __incomplete__GetVolumeGroupGainForId();
            int __incomplete__GetActiveVolumeGroupForEndpointId();
            int __incomplete__GetVolumeGroupsForEndpoint();
            int __incomplete__GetCurrentVolumeContext();
            int __incomplete__SetVolumeGroupMuteForId();
            int __incomplete__GetVolumeGroupMuteForId();
            int __incomplete__SetRingerVibrateState();
            int __incomplete__GetRingerVibrateState();
            int __incomplete__SetPreferredChatApplication();
            int __incomplete__ResetPreferredChatApplication();
            int __incomplete__GetPreferredChatApplication();
            int __incomplete__GetCurrentChatApplications();
            int __incomplete__add_ChatContextChanged();
            int __incomplete__remove_ChatContextChanged();

            [PreserveSig] int SetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, IntPtr deviceId);
            [PreserveSig] int GetPersistedDefaultAudioEndpoint(uint processId, int flow, int role, out IntPtr deviceId);
            [PreserveSig] int ClearAllPersistedApplicationDefaultEndpoints();
        }

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern int WindowsCreateString(string sourceString, uint length, out IntPtr hstring);

        [DllImport("combase.dll")]
        private static extern int WindowsDeleteString(IntPtr hstring);

        [DllImport("combase.dll")]
        private static extern int RoGetActivationFactory(IntPtr activatableClassId, ref Guid iid, out IntPtr factory);

        [DllImport("combase.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out uint length);

        private const int EDataFlowRender = 0;
        private const int ERoleConsole = 0;
        private const int ERoleMultimedia = 1;
        private const int ERoleCommunications = 2;

        // Формат идентификатора устройства для IAudioPolicyConfigFactory
        private const string DevInterfaceAudioRender = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
        private const string MMDevApiToken = @"\\?\SWD#MMDEVAPI#";

        private static string WrapDeviceId(string deviceId)
        {
            if (string.IsNullOrWhiteSpace(deviceId)) return "";
            return MMDevApiToken + deviceId + DevInterfaceAudioRender;
        }

        private static string UnwrapDeviceId(string id)
        {
            if (string.IsNullOrEmpty(id)) return "";
            if (id.StartsWith(MMDevApiToken)) id = id.Substring(MMDevApiToken.Length);
            if (id.EndsWith(DevInterfaceAudioRender)) id = id.Substring(0, id.Length - DevInterfaceAudioRender.Length);
            return id;
        }

        // ---------- Публичное состояние ----------

        public class AudioDevice
        {
            public string Id;
            public string Name;
            public string Adapter;
        }

        public static AudioDevice TvDevice { get; private set; }
        public static AudioDevice SpeakersDevice { get; private set; }
        public static string LastError { get; private set; }
        public static bool IsGameRouted { get; private set; }

        private static object _policyFactory; // IAudioPolicyConfigFactoryWin11 или ...Downlevel
        private static string _savedDefaultDeviceId;
        private static uint _routedPid;

        /// <summary>Текущее системное устройство вывода (eRender, eConsole).</summary>
        public static string GetDefaultRenderDeviceId()
        {
            try
            {
                var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorComObject();
                if (en.GetDefaultAudioEndpoint(EDataFlowRender, ERoleConsole, out IMMDevice dev) == 0 && dev != null)
                {
                    if (dev.GetId(out string id) == 0 && !string.IsNullOrEmpty(id))
                        return id;
                }
            }
            catch
            {
                // игнорируем
            }
            return null;
        }

        // ---------- Поиск устройств ----------

        /// <summary>
        /// Активные устройства вывода из реестра Windows (MMDevices\Audio\Render).
        /// </summary>
        public static List<AudioDevice> GetActiveRenderDevices()
        {
            var list = new List<AudioDevice>();
            try
            {
                using (RegistryKey root = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render"))
                {
                    if (root == null) return list;
                    foreach (string sub in root.GetSubKeyNames())
                    {
                        using (RegistryKey k = root.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            object stateObj = k.GetValue("DeviceState");
                            int state = stateObj is int ? (int)stateObj : 0;
                            if ((state & 0x1) == 0) continue; // только активные

                            using (RegistryKey pk = k.OpenSubKey("Properties"))
                            {
                                if (pk == null) continue;
                                string name = pk.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},14") as string;
                                if (string.IsNullOrEmpty(name))
                                    name = pk.GetValue("{a45c254e-df1c-4efd-8020-67d146a850e0},2") as string;
                                string adapter = pk.GetValue("{b3f8fa53-0004-438e-9003-51a46e139bfc},6") as string;
                                if (string.IsNullOrEmpty(name)) name = adapter ?? sub;
                                if (string.IsNullOrEmpty(adapter)) adapter = "";

                                list.Add(new AudioDevice
                                {
                                    Id = "{0.0.0.00000000}." + sub,
                                    Name = name,
                                    Adapter = adapter
                                });
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            return list;
        }

        /// <summary>
        /// Определяет устройство телевизора (HDMI) и устройство динамиков.
        /// gameMonitorName — дружественное имя игрового монитора (например, "SAMSUNG").
        /// </summary>
        public static bool ResolveDevices(string gameMonitorName)
        {
            var devices = GetActiveRenderDevices();
            TvDevice = null;
            SpeakersDevice = null;

            string mon = (gameMonitorName ?? "").ToLowerInvariant();

            // 1) Телевизор: имя совпадает с монитором или адаптер HDMI/NVIDIA
            foreach (var d in devices)
            {
                string n = (d.Name + " " + d.Adapter).ToLowerInvariant();
                if (!string.IsNullOrEmpty(mon) && (d.Name.ToLowerInvariant().Contains(mon) || n.Contains("samsung")))
                {
                    TvDevice = d;
                    break;
                }
            }
            if (TvDevice == null)
            {
                foreach (var d in devices)
                {
                    string n = (d.Name + " " + d.Adapter).ToLowerInvariant();
                    if (n.Contains("nvidia") || n.Contains("hdmi") || n.Contains("amdgpu") || n.Contains("amd high definition"))
                    {
                        TvDevice = d;
                        break;
                    }
                }
            }

            // 2) Динамики: название "Динамики"/"Speakers"/"Колонки", не TV и не S/PDIF
            foreach (var d in devices)
            {
                if (TvDevice != null && d.Id == TvDevice.Id) continue;
                string n = d.Name.ToLowerInvariant();
                if (n.Contains("динамик") || n.Contains("speaker") || n.Contains("колонк") || n.Contains("realtek"))
                {
                    SpeakersDevice = d;
                    break;
                }
            }
            if (SpeakersDevice == null)
            {
                foreach (var d in devices)
                {
                    if (TvDevice != null && d.Id == TvDevice.Id) continue;
                    string n = (d.Name + " " + d.Adapter).ToLowerInvariant();
                    if (n.Contains("spdif") || n.Contains("цифров")) continue;
                    SpeakersDevice = d;
                    break;
                }
            }

            return TvDevice != null && SpeakersDevice != null;
        }

        // ---------- Системное устройство по умолчанию ----------

        public static bool SetSystemDefault(AudioDevice device)
        {
            if (device == null) return false;
            try
            {
                var client = (IPolicyConfig)new PolicyConfigClient();
                int hr1 = client.SetDefaultEndpoint(device.Id, ERoleConsole);
                int hr2 = client.SetDefaultEndpoint(device.Id, ERoleMultimedia);
                int hr3 = client.SetDefaultEndpoint(device.Id, ERoleCommunications);
                return hr1 == 0 && hr2 == 0 && hr3 == 0;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
        }

        // ---------- Устройство вывода для конкретного приложения ----------

        private static bool EnsureFactory()
        {
            if (_policyFactory != null) return true;

            string className = "Windows.Media.Internal.AudioPolicyConfig";
            IntPtr hs;
            if (WindowsCreateString(className, (uint)className.Length, out hs) != 0)
                return false;

            try
            {
                Guid iid11 = new Guid("ab3d4648-e242-459f-b02f-541c70306324");
                if (RoGetActivationFactory(hs, ref iid11, out IntPtr factory) == 0 && factory != IntPtr.Zero)
                {
                    _policyFactory = Marshal.GetObjectForIUnknown(factory);
                    return true;
                }

                Guid iidDown = new Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258");
                if (RoGetActivationFactory(hs, ref iidDown, out factory) == 0 && factory != IntPtr.Zero)
                {
                    _policyFactory = Marshal.GetObjectForIUnknown(factory);
                    return true;
                }
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
            }
            finally
            {
                WindowsDeleteString(hs);
            }
            return false;
        }

        private static IntPtr MakeHString(string s)
        {
            if (s == null) s = "";
            WindowsCreateString(s, (uint)s.Length, out IntPtr hs);
            return hs;
        }

        private static string FromHString(IntPtr hs)
        {
            if (hs == IntPtr.Zero) return "";
            IntPtr p = WindowsGetStringRawBuffer(hs, out uint len);
            return p == IntPtr.Zero ? "" : Marshal.PtrToStringUni(p, (int)len);
        }

        /// <summary>
        /// Назначает приложению (pid) устройство вывода по умолчанию.
        /// deviceId == "" сбрасывает индивидуальное назначение (приложение снова следует системному).
        /// </summary>
        public static bool SetAppEndpoint(uint pid, string deviceId)
        {
            if (!EnsureFactory())
            {
                LastError = "AudioPolicyConfig factory unavailable";
                return false;
            }

            IntPtr hsDevice = string.IsNullOrWhiteSpace(deviceId) ? IntPtr.Zero : MakeHString(WrapDeviceId(deviceId));
            try
            {
                int hr = -1;
                if (_policyFactory is IAudioPolicyConfigFactoryWin11 f11)
                {
                    hr = f11.SetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleConsole, hsDevice);
                    if (hr == 0)
                        hr = f11.SetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleMultimedia, hsDevice);
                }
                else if (_policyFactory is IAudioPolicyConfigFactoryDownlevel fd)
                {
                    hr = fd.SetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleConsole, hsDevice);
                    if (hr == 0)
                        hr = fd.SetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleMultimedia, hsDevice);
                }
                if (hr != 0)
                {
                    LastError = "SetPersistedDefaultAudioEndpoint hr=0x" + hr.ToString("X8");
                    return false;
                }
                return true;
            }
            catch (Exception ex)
            {
                LastError = ex.Message;
                return false;
            }
            finally
            {
                if (hsDevice != IntPtr.Zero) WindowsDeleteString(hsDevice);
            }
        }

        public static string GetAppEndpoint(uint pid)
        {
            if (!EnsureFactory()) return null;
            try
            {
                int hr = -1;
                IntPtr hs = IntPtr.Zero;
                if (_policyFactory is IAudioPolicyConfigFactoryWin11 f11)
                    hr = f11.GetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleConsole, out hs);
                else if (_policyFactory is IAudioPolicyConfigFactoryDownlevel fd)
                    hr = fd.GetPersistedDefaultAudioEndpoint(pid, EDataFlowRender, ERoleConsole, out hs);

                if (hr != 0 || hs == IntPtr.Zero) return null;
                try { return UnwrapDeviceId(FromHString(hs)); }
                finally { WindowsDeleteString(hs); }
            }
            catch
            {
                return null;
            }
        }

        // ---------- Сценарий использования ----------

        /// <summary>
        /// Игровой режим: системное устройство — динамики, приложение игры — телевизор (HDMI).
        /// </summary>
        public static bool RouteGame(uint gamePid, string gameMonitorName)
        {
            LastError = null;

            if (!ResolveDevices(gameMonitorName))
            {
                LastError = "Audio devices not found (TV/speakers)";
                return false;
            }

            // Запоминаем текущее системное устройство, чтобы вернуть его при выходе из игрового режима
            if (_savedDefaultDeviceId == null)
            {
                _savedDefaultDeviceId = GetDefaultRenderDeviceId();
            }

            // Остальные приложения -> динамики
            bool okDefault = SetSystemDefault(SpeakersDevice);

            // Игра -> телевизор
            bool okGame = false;
            if (gamePid != 0)
            {
                okGame = SetAppEndpoint(gamePid, TvDevice.Id);
                if (okGame)
                {
                    _routedPid = gamePid;
                    IsGameRouted = true;
                }
            }

            return okDefault && (gamePid == 0 || okGame);
        }

        /// <summary>
        /// Возврат в офисный режим: снимаем индивидуальное назначение с игры,
        /// восстанавливаем прежнее системное устройство.
        /// </summary>
        public static void Restore()
        {
            if (_routedPid != 0)
            {
                SetAppEndpoint(_routedPid, "");
                _routedPid = 0;
            }
            IsGameRouted = false;

            if (!string.IsNullOrEmpty(_savedDefaultDeviceId))
            {
                var dev = new AudioDevice { Id = _savedDefaultDeviceId };
                SetSystemDefault(dev);
            }
            _savedDefaultDeviceId = null;
        }
    }
}
