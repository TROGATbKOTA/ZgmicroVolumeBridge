using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace ZgmicroVolumeBridge
{
    [ComImport]
    [Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    internal class MMDeviceEnumeratorComObject
    {
    }

    internal enum EDataFlow
    {
        eRender = 0,
        eCapture = 1,
        eAll = 2
    }

    internal enum ERole
    {
        eConsole = 0,
        eMultimedia = 1,
        eCommunications = 2
    }

    [Flags]
    internal enum DeviceState
    {
        Active = 0x1,
        Disabled = 0x2,
        NotPresent = 0x4,
        Unplugged = 0x8,
        All = 0xF
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    internal struct PROPERTYKEY
    {
        public Guid fmtid;
        public int pid;

        public PROPERTYKEY(Guid fmtid, int pid)
        {
            this.fmtid = fmtid;
            this.pid = pid;
        }
    }

    [StructLayout(LayoutKind.Explicit, Size = 24)]
    internal struct PROPVARIANT
    {
        [FieldOffset(0)]
        public ushort vt;

        [FieldOffset(8)]
        public IntPtr pointerValue;
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99")]
    internal interface IPropertyStore
    {
        [PreserveSig]
        int GetCount(out int count);

        [PreserveSig]
        int GetAt(int index, out PROPERTYKEY key);

        [PreserveSig]
        int GetValue(ref PROPERTYKEY key, out PROPVARIANT value);

        [PreserveSig]
        int SetValue(ref PROPERTYKEY key, ref PROPVARIANT value);

        [PreserveSig]
        int Commit();
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    internal interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(EDataFlow dataFlow, int stateMask, out IMMDeviceCollection devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice endpoint);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice device);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr client);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E")]
    internal interface IMMDeviceCollection
    {
        [PreserveSig]
        int GetCount(out int count);

        [PreserveSig]
        int Item(int index, out IMMDevice device);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    internal interface IMMDevice
    {
        [PreserveSig]
        int Activate(ref Guid iid, int clsCtx, IntPtr activationParams,
            [MarshalAs(UnmanagedType.IUnknown)] out object iface);

        [PreserveSig]
        int OpenPropertyStore(int access, out IPropertyStore properties);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string id);

        [PreserveSig]
        int GetState(out int state);
    }

    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("657804FA-D6AD-4496-8A60-352752AF4F89")]
    internal interface IAudioEndpointVolumeCallback
    {
        [PreserveSig]
        int OnNotify(IntPtr notificationData);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("5CDF2C82-841E-4546-9722-0CF74078229A")]
    internal interface IAudioEndpointVolume
    {
        [PreserveSig]
        int RegisterControlChangeNotify(IAudioEndpointVolumeCallback notify);

        [PreserveSig]
        int UnregisterControlChangeNotify(IAudioEndpointVolumeCallback notify);

        [PreserveSig]
        int GetChannelCount(out int count);

        [PreserveSig]
        int SetMasterVolumeLevel(float levelDb, ref Guid eventContext);

        [PreserveSig]
        int SetMasterVolumeLevelScalar(float level, ref Guid eventContext);

        [PreserveSig]
        int GetMasterVolumeLevel(out float levelDb);

        [PreserveSig]
        int GetMasterVolumeLevelScalar(out float level);

        [PreserveSig]
        int SetChannelVolumeLevel(int channel, float levelDb, ref Guid eventContext);

        [PreserveSig]
        int SetChannelVolumeLevelScalar(int channel, float level, ref Guid eventContext);

        [PreserveSig]
        int GetChannelVolumeLevel(int channel, out float levelDb);

        [PreserveSig]
        int GetChannelVolumeLevelScalar(int channel, out float level);

        [PreserveSig]
        int SetMute(bool mute, ref Guid eventContext);

        [PreserveSig]
        int GetMute(out bool mute);

        [PreserveSig]
        int GetVolumeStepInfo(out int step, out int stepCount);

        [PreserveSig]
        int VolumeStepUp(ref Guid eventContext);

        [PreserveSig]
        int VolumeStepDown(ref Guid eventContext);

        [PreserveSig]
        int QueryHardwareSupport(out int mask);

        [PreserveSig]
        int GetVolumeRange(out float minDb, out float maxDb, out float incrementDb);
    }

    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("24918AF9-ECB7-4A0B-8B66-F8BFA1F2A7D9")]
    internal interface IAudioSessionEvents
    {
        [PreserveSig]
        int OnDisplayNameChanged(IntPtr displayName, IntPtr eventContext);

        [PreserveSig]
        int OnIconPathChanged(IntPtr iconPath, IntPtr eventContext);

        [PreserveSig]
        int OnSimpleVolumeChanged(float newVolume, [MarshalAs(UnmanagedType.Bool)] bool newMute,
            IntPtr eventContext);

        [PreserveSig]
        int OnChannelVolumeChanged(uint channelCount, IntPtr newChannelVolumes,
            uint changedChannel, IntPtr eventContext);

        [PreserveSig]
        int OnGroupingParamChanged(IntPtr newGroupingParam, IntPtr eventContext);

        [PreserveSig]
        int OnStateChanged(int newState);

        [PreserveSig]
        int OnSessionDisconnected(int disconnectReason);
    }

    [ComVisible(true)]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("641DD20B-4D41-49CC-ABA3-174B9477BB08")]
    internal interface IAudioSessionNotification
    {
        [PreserveSig]
        int OnSessionCreated(IAudioSessionControl newSession);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD")]
    internal interface IAudioSessionControl
    {
        [PreserveSig]
        int GetState(out int state);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string displayName);

        [PreserveSig]
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string displayName, ref Guid eventContext);

        [PreserveSig]
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string iconPath);

        [PreserveSig]
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string iconPath, ref Guid eventContext);

        [PreserveSig]
        int GetGroupingParam(out Guid groupingParam);

        [PreserveSig]
        int SetGroupingParam(ref Guid groupingParam, ref Guid eventContext);

        [PreserveSig]
        int RegisterAudioSessionNotification(IAudioSessionEvents newNotifications);

        [PreserveSig]
        int UnregisterAudioSessionNotification(IAudioSessionEvents newNotifications);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("bfb7ff88-7239-4fc9-8fa2-07c950be9c6d")]
    internal interface IAudioSessionControl2
    {
        [PreserveSig]
        int GetState(out int state);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string displayName);

        [PreserveSig]
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string displayName, ref Guid eventContext);

        [PreserveSig]
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string iconPath);

        [PreserveSig]
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string iconPath, ref Guid eventContext);

        [PreserveSig]
        int GetGroupingParam(out Guid groupingParam);

        [PreserveSig]
        int SetGroupingParam(ref Guid groupingParam, ref Guid eventContext);

        [PreserveSig]
        int RegisterAudioSessionNotification(IAudioSessionEvents newNotifications);

        [PreserveSig]
        int UnregisterAudioSessionNotification(IAudioSessionEvents newNotifications);

        [PreserveSig]
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string sessionIdentifier);

        [PreserveSig]
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string sessionInstanceIdentifier);

        [PreserveSig]
        int GetProcessId(out uint processId);

        [PreserveSig]
        int IsSystemSoundsSession();

        [PreserveSig]
        int SetDuckingPreference(bool optOut);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    internal interface IAudioSessionEnumerator
    {
        [PreserveSig]
        int GetCount(out int sessionCount);

        [PreserveSig]
        int GetSession(int sessionIndex, out IAudioSessionControl session);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F")]
    internal interface IAudioSessionManager2
    {
        [PreserveSig]
        int GetAudioSessionControl(ref Guid audioSessionGuid, int streamFlags,
            out IAudioSessionControl sessionControl);

        [PreserveSig]
        int GetSimpleAudioVolume(ref Guid audioSessionGuid, int streamFlags,
            out ISimpleAudioVolume audioVolume);

        [PreserveSig]
        int GetSessionEnumerator(out IAudioSessionEnumerator sessionEnum);

        [PreserveSig]
        int RegisterSessionNotification(IAudioSessionNotification sessionNotification);

        [PreserveSig]
        int UnregisterSessionNotification(IAudioSessionNotification sessionNotification);

        [PreserveSig]
        int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string sessionId, IntPtr duckNotification);

        [PreserveSig]
        int UnregisterDuckNotification(IntPtr duckNotification);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("87CE5498-68D6-44E5-9215-6DA47EF883D8")]
    internal interface ISimpleAudioVolume
    {
        [PreserveSig]
        int SetMasterVolume(float level, ref Guid eventContext);

        [PreserveSig]
        int GetMasterVolume(out float level);

        [PreserveSig]
        int SetMute(bool mute, ref Guid eventContext);

        [PreserveSig]
        int GetMute(out bool mute);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("1C158861-B533-4B30-B1CF-E853E51C59B8")]
    internal interface IChannelAudioVolume
    {
        [PreserveSig]
        int GetChannelCount(out uint channelCount);

        [PreserveSig]
        int SetChannelVolume(uint index, float level, ref Guid eventContext);

        [PreserveSig]
        int GetChannelVolume(uint index, out float level);

        [PreserveSig]
        int SetAllVolumes(uint count,
            [MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] volumes,
            ref Guid eventContext);

        [PreserveSig]
        int GetAllVolumes(uint count,
            [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] volumes);
    }

    [ComImport]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
    internal interface IAudioMeterInformation
    {
        [PreserveSig]
        int GetPeakValue(out float peak);

        [PreserveSig]
        int GetMeteringChannelCount(out uint channelCount);

        [PreserveSig]
        int GetChannelsPeakValues(uint channelCount,
            [Out, MarshalAs(UnmanagedType.LPArray, SizeParamIndex = 0)] float[] peakValues);

        [PreserveSig]
        int QueryHardwareSupport(out uint mask);
    }

    internal sealed class SessionInfo
    {
        public string InstanceId;
        public uint ProcessId;
        public float Volume;
        public bool Mute;
        public int State;
        public ISimpleAudioVolume Control;
        public IAudioSessionControl SessionControl;
        public IChannelAudioVolume ChannelControl;
        public int ChannelCount;
        public float[] ChannelVolumes;
    }

    internal sealed class AudioEndpoint
    {
        public string Id;
        public string Name;
        public string MatchText;
        public IMMDevice Device;
        public IAudioEndpointVolume Volume;

        private IAudioSessionManager2 _sessionManager;

        public float GetMasterVolume()
        {
            float value;
            int hr = Volume.GetMasterVolumeLevelScalar(out value);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
            return value;
        }

        public bool GetMute()
        {
            bool value;
            int hr = Volume.GetMute(out value);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
            return value;
        }

        public void SetMasterVolume(float value)
        {
            Guid context = Guid.Empty;
            int hr = Volume.SetMasterVolumeLevelScalar(value, ref context);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
        }

        public List<SessionInfo> GetSessions()
        {
            List<SessionInfo> result = new List<SessionInfo>();
            IAudioSessionManager2 manager = GetSessionManager();
            IAudioSessionEnumerator enumerator;
            int hr = manager.GetSessionEnumerator(out enumerator);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }

            try
            {
                int count;
                hr = enumerator.GetCount(out count);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }

                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl control;
                    if (enumerator.GetSession(i, out control) != 0)
                    {
                        continue;
                    }

                    try
                    {
                        IAudioSessionControl2 control2 = (IAudioSessionControl2)control;
                        string instanceId;
                        if (control2.GetSessionInstanceIdentifier(out instanceId) != 0 ||
                            string.IsNullOrEmpty(instanceId))
                        {
                            continue;
                        }

                        uint processId;
                        control2.GetProcessId(out processId);

                        int sessionState;
                        control.GetState(out sessionState);

                        ISimpleAudioVolume simple = (ISimpleAudioVolume)control;
                        float volume;
                        if (simple.GetMasterVolume(out volume) != 0)
                        {
                            continue;
                        }

                        bool mute;
                        if (simple.GetMute(out mute) != 0)
                        {
                            continue;
                        }

                        IChannelAudioVolume channel = null;
                        int channelCount = 0;
                        float[] channelVolumes = null;
                        try
                        {
                            channel = (IChannelAudioVolume)control;
                            uint channelTotal;
                            if (channel.GetChannelCount(out channelTotal) == 0 && channelTotal > 0 && channelTotal <= 64)
                            {
                                channelVolumes = new float[channelTotal];
                                if (channel.GetAllVolumes(channelTotal, channelVolumes) == 0)
                                {
                                    channelCount = (int)channelTotal;
                                }
                                else
                                {
                                    channelVolumes = null;
                                }
                            }
                            else
                            {
                                channel = null;
                            }
                        }
                        catch
                        {
                            channel = null;
                            channelCount = 0;
                            channelVolumes = null;
                        }

                        SessionInfo info = new SessionInfo();
                        info.InstanceId = instanceId;
                        info.ProcessId = processId;
                        info.Volume = volume;
                        info.Mute = mute;
                        info.State = sessionState;
                        info.Control = simple;
                        info.SessionControl = control;
                        info.ChannelControl = channel;
                        info.ChannelCount = channelCount;
                        info.ChannelVolumes = channelVolumes;
                        result.Add(info);
                    }
                    catch (COMException)
                    {
                        // Session ended while we were looking at it.
                    }
                    catch (InvalidCastException)
                    {
                        // Interface not available for this session.
                    }
                }
            }
            finally
            {
                // A fresh enumerator is returned on every call. Without this release
                // its RCW leaks ~3 KB per poll (2 GB after two days of uptime).
                Marshal.ReleaseComObject(enumerator);
            }

            return result;
        }

        public IAudioSessionManager2 GetSessionManager()
        {
            if (_sessionManager != null)
            {
                return _sessionManager;
            }

            object obj;
            Guid iid = typeof(IAudioSessionManager2).GUID;
            int hr = Device.Activate(ref iid, 23, IntPtr.Zero, out obj);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }
            _sessionManager = (IAudioSessionManager2)obj;
            return _sessionManager;
        }
    }

    internal static class CoreAudio
    {
        public static Guid ReadEventContext(IntPtr pointer)
        {
            if (pointer == IntPtr.Zero)
            {
                return Guid.Empty;
            }
            return (Guid)Marshal.PtrToStructure(pointer, typeof(Guid));
        }

        public static string GetProcessName(uint processId)
        {
            if (processId == 0)
            {
                return "System Sounds";
            }
            try
            {
                using (Process process = Process.GetProcessById((int)processId))
                {
                    return process.ProcessName;
                }
            }
            catch
            {
                return "pid " + processId;
            }
        }

        public static List<AudioEndpoint> GetActiveRenderEndpoints()
        {
            List<AudioEndpoint> result = new List<AudioEndpoint>();
            IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
            IMMDeviceCollection collection;
            int hr = enumerator.EnumAudioEndpoints(EDataFlow.eRender, (int)DeviceState.Active, out collection);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }

            int count;
            hr = collection.GetCount(out count);
            if (hr != 0)
            {
                Marshal.ThrowExceptionForHR(hr);
            }

            for (int i = 0; i < count; i++)
            {
                IMMDevice device;
                if (collection.Item(i, out device) != 0)
                {
                    continue;
                }

                AudioEndpoint endpoint = CreateEndpoint(device);
                if (endpoint != null)
                {
                    result.Add(endpoint);
                }
            }
            return result;
        }

        public static AudioEndpoint GetDefaultRender()
        {
            try
            {
                IMMDeviceEnumerator enumerator = (IMMDeviceEnumerator)(new MMDeviceEnumeratorComObject());
                IMMDevice device;
                int hr = enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out device);
                if (hr != 0 || device == null)
                {
                    return null;
                }
                return CreateEndpoint(device);
            }
            catch
            {
                return null;
            }
        }

        public static AudioEndpoint ResolveTarget(string preferredId)
        {
            List<AudioEndpoint> endpoints = GetActiveRenderEndpoints();

            if (!string.IsNullOrEmpty(preferredId))
            {
                foreach (AudioEndpoint endpoint in endpoints)
                {
                    if (string.Equals(endpoint.Id, preferredId, StringComparison.OrdinalIgnoreCase))
                    {
                        return endpoint;
                    }
                }
            }

            foreach (AudioEndpoint endpoint in endpoints)
            {
                if (NameContains(endpoint, "Zgmicro"))
                {
                    return endpoint;
                }
            }

            return GetDefaultRender();
        }

        public static bool NameContains(AudioEndpoint endpoint, string text)
        {
            return endpoint != null &&
                   !string.IsNullOrEmpty(endpoint.MatchText) &&
                   endpoint.MatchText.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static bool ContainsText(AudioEndpoint endpoint, params string[] texts)
        {
            if (endpoint == null || string.IsNullOrEmpty(endpoint.MatchText))
            {
                return false;
            }

            foreach (string text in texts)
            {
                if (!string.IsNullOrEmpty(text) &&
                    endpoint.MatchText.IndexOf(text, StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }
            return false;
        }

        private static AudioEndpoint CreateEndpoint(IMMDevice device)
        {
            string id;
            device.GetId(out id);

            string name;
            string matchText;
            ReadNames(device, out name, out matchText);

            object obj;
            try
            {
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                int hr = device.Activate(ref iid, 23, IntPtr.Zero, out obj);
                if (hr != 0)
                {
                    return null;
                }
            }
            catch (COMException)
            {
                return null;
            }

            AudioEndpoint endpoint = new AudioEndpoint();
            endpoint.Id = id == null ? "" : id;
            endpoint.Name = name;
            endpoint.MatchText = matchText;
            endpoint.Device = device;
            endpoint.Volume = (IAudioEndpointVolume)obj;
            return endpoint;
        }

        private static void ReadNames(IMMDevice device, out string name, out string matchText)
        {
            name = "";
            matchText = "";

            IPropertyStore store;
            if (device.OpenPropertyStore(0, out store) != 0)
            {
                return;
            }

            try
            {
                Guid devicePropertyGuid = new Guid("a45c254e-df1c-4efd-8020-67d146a850e0");
                Guid interfacePropertyGuid = new Guid("b3f8fa53-0004-438e-9003-51a46e139bfc");

                string friendly = ReadString(store, new PROPERTYKEY(devicePropertyGuid, 14));
                string description = ReadString(store, new PROPERTYKEY(devicePropertyGuid, 2));
                string interfaceName = ReadString(store, new PROPERTYKEY(interfacePropertyGuid, 6));

                if (!string.IsNullOrEmpty(friendly))
                {
                    name = friendly;
                }
                else if (!string.IsNullOrEmpty(interfaceName))
                {
                    name = interfaceName;
                }
                else if (!string.IsNullOrEmpty(description))
                {
                    name = description;
                }

                StringBuilder builder = new StringBuilder();
                AppendPart(builder, friendly);
                AppendPart(builder, description);
                AppendPart(builder, interfaceName);
                matchText = builder.ToString();
            }
            finally
            {
                Marshal.ReleaseComObject(store);
            }
        }

        private static void AppendPart(StringBuilder builder, string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return;
            }
            if (builder.Length > 0)
            {
                builder.Append(" | ");
            }
            builder.Append(value);
        }

        private static string ReadString(IPropertyStore store, PROPERTYKEY key)
        {
            PROPVARIANT value;
            if (store.GetValue(ref key, out value) != 0)
            {
                return null;
            }

            try
            {
                if (value.vt != 31 || value.pointerValue == IntPtr.Zero)
                {
                    return null;
                }
                return Marshal.PtrToStringUni(value.pointerValue);
            }
            finally
            {
                if (value.vt == 31 && value.pointerValue != IntPtr.Zero)
                {
                    Marshal.FreeCoTaskMem(value.pointerValue);
                }
            }
        }
    }
}
