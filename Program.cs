using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace ZgmicroVolumeBridge
{
    internal static class Program
    {
        internal const string AppName = "Zgmicro Volume Bridge";
        internal const string Version = "1.3.2";
        private const string MutexName = "Local\\ZgmicroVolumeBridge.SingleInstance";
        internal const string ShowSignalName = "Local\\ZgmicroVolumeBridge.ShowSignal";

        [STAThread]
        private static void Main(string[] args)
        {
            Loc.Init();
            Settings.Init();

            if (args != null && args.Length > 0)
            {
                if (args[0] == "--install")
                {
                    Installer.Run();
                    return;
                }
                if (args[0] == "--uninstall")
                {
                    Installer.Uninstall();
                    return;
                }

                if (args[0] == "--dump")
                {
                    Logger.Init();
                    Diagnostic.Dump();
                    return;
                }
                if (args[0] == "--set-master" && args.Length > 1)
                {
                    float value;
                    if (float.TryParse(args[1], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    {
                        Logger.Init();
                        Diagnostic.SetMaster(value);
                    }
                    return;
                }
                if (args[0] == "--set-app" && args.Length > 2)
                {
                    float value;
                    if (float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    {
                        Logger.Init();
                        Diagnostic.SetAppVolume(args[1], value);
                    }
                    return;
                }
                if (args[0] == "--set-channel" && args.Length > 2)
                {
                    float value;
                    if (float.TryParse(args[2], NumberStyles.Float, CultureInfo.InvariantCulture, out value))
                    {
                        Logger.Init();
                        Diagnostic.SetAppChannelVolume(args[1], value);
                    }
                    return;
                }
                if (args[0] == "--peak")
                {
                    Logger.Init();
                    Diagnostic.Peak(20);
                    return;
                }
            }
            else if (Installer.IsSetupName())
            {
                Installer.Run();
                return;
            }

            bool createdNew;
            using (Mutex mutex = new Mutex(true, MutexName, out createdNew))
            {
                if (!createdNew)
                {
                    // Another instance is already running. Ask it to surface its tray
                    // icon and menu instead of only reporting that it is running.
                    if (SignalExistingInstance())
                    {
                        return;
                    }

                    MessageBox.Show(Loc.T("Zgmicro Volume Bridge уже запущен.",
                            "Zgmicro Volume Bridge is already running."), AppName,
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);

                Logger.Init();
                Logger.Info("Starting " + AppName + " " + Version);
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                Application.ThreadException += OnThreadException;
                Application.Run(new TrayContext());
            }
        }

        private static bool SignalExistingInstance()
        {
            try
            {
                using (EventWaitHandle signal = EventWaitHandle.OpenExisting(ShowSignalName))
                {
                    signal.Set();
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            Logger.Error("Unhandled exception: " + e.ExceptionObject);
        }

        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            Logger.Error("UI thread exception: " + e.Exception);
        }
    }

    internal static class Installer
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "ZgmicroVolumeBridge";
        private const string ProductFolder = "ZgmicroVolumeBridge";

        public static string InstallDirectory
        {
            get
            {
                return Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    ProductFolder);
            }
        }

        public static string InstalledExe
        {
            get { return Path.Combine(InstallDirectory, "ZgmicroVolumeBridge.exe"); }
        }

        public static bool IsSetupName()
        {
            string name = Path.GetFileNameWithoutExtension(Application.ExecutablePath);
            return name.IndexOf("Setup", StringComparison.OrdinalIgnoreCase) >= 0 ||
                   name.IndexOf("Install", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        public static void Run()
        {
            try
            {
                string current = Application.ExecutablePath;
                string target = InstalledExe;
                bool same = string.Equals(
                    Path.GetFullPath(current).TrimEnd('\\'),
                    Path.GetFullPath(target).TrimEnd('\\'),
                    StringComparison.OrdinalIgnoreCase);

                Logger.Init();
                Logger.Info("Installer started. Source=" + current + ", target=" + target);

                if (!same)
                {
                    StopRunning();
                    Directory.CreateDirectory(InstallDirectory);
                    File.Copy(current, target, true);
                    CopySibling(current, target, ".config");
                    Logger.Info("Installed to " + target);
                }

                EnableAutostart(target);

                if (!same)
                {
                    Process.Start(target);
                }

                MessageBox.Show(
                    Loc.T("Готово!\r\n\r\nПрограмма установлена и добавлена в автозапуск.\r\nЗначок появится в трее возле часов.",
                          "Done!\r\n\r\nThe app is installed and added to startup.\r\nIts icon will appear in the tray near the clock."),
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Error("Install failed: " + ex);
                MessageBox.Show(Loc.T("Не удалось установить:\r\n", "Install failed:\r\n") + ex.Message,
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public static void Uninstall()
        {
            try
            {
                DisableAutostart();
                MessageBox.Show(
                    Loc.T("Программа удалена из автозапуска.\r\nФайлы можно удалить вручную:\r\n",
                          "The app was removed from startup.\r\nYou can delete the files manually:\r\n") + InstallDirectory,
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show(Loc.T("Не удалось удалить:\r\n", "Uninstall failed:\r\n") + ex.Message,
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void CopySibling(string sourceExe, string targetExe, string extension)
        {
            string source = sourceExe + extension;
            if (File.Exists(source))
            {
                File.Copy(source, targetExe + extension, true);
            }
        }

        private static void StopRunning()
        {
            try
            {
                foreach (Process process in Process.GetProcessesByName("ZgmicroVolumeBridge"))
                {
                    if (process.Id != Process.GetCurrentProcess().Id)
                    {
                        try
                        {
                            process.Kill();
                            process.WaitForExit(3000);
                        }
                        catch
                        {
                        }
                    }
                }
            }
            catch
            {
            }
        }

        private static void EnableAutostart(string exePath)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException("Autostart key is not accessible.");
                }
                key.SetValue(RunValueName, "\"" + exePath + "\"");
            }
        }

        private static void DisableAutostart()
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key != null)
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }
    }

    internal static class Logger
    {
        private static readonly object Sync = new object();
        private static bool _ready;

        public static string LogDirectory { get; private set; }
        public static string LogPath { get; private set; }

        public static void Init()
        {
            try
            {
                LogDirectory = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "ZgmicroVolumeBridge", "logs");
                Directory.CreateDirectory(LogDirectory);
                LogPath = Path.Combine(LogDirectory, "bridge.log");
                Rotate();
                _ready = true;
            }
            catch
            {
                _ready = false;
            }
        }

        private static void Rotate()
        {
            try
            {
                FileInfo info = new FileInfo(LogPath);
                if (info.Exists && info.Length > 1024 * 1024)
                {
                    string backup = LogPath + ".1";
                    if (File.Exists(backup))
                    {
                        File.Delete(backup);
                    }
                    File.Move(LogPath, backup);
                }
            }
            catch
            {
            }
        }

        public static void Info(string message)
        {
            Write("INFO", message);
        }

        public static void Error(string message)
        {
            Write("ERROR", message);
        }

        private static void Write(string level, string message)
        {
            if (!_ready)
            {
                return;
            }
            try
            {
                lock (Sync)
                {
                    File.AppendAllText(LogPath,
                        string.Format("{0:yyyy-MM-dd HH:mm:ss.fff} [{1}] {2}\r\n", DateTime.Now, level, message),
                        Encoding.UTF8);
                }
            }
            catch
            {
            }
        }
    }

    internal static class Loc
    {        private const string SettingsKeyPath = @"Software\ZgmicroVolumeBridge";
        private const string LanguageValueName = "Language";

        private static string _language = "ru";

        public static string Language
        {
            get { return _language; }
        }

        public static void Init()
        {
            string saved = null;
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(SettingsKeyPath, false))
                {
                    if (key != null)
                    {
                        saved = key.GetValue(LanguageValueName) as string;
                    }
                }
            }
            catch
            {
            }

            if (IsValid(saved))
            {
                _language = saved.ToLowerInvariant();
                return;
            }

            _language = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ru" ? "ru" : "en";
        }

        public static void SetLanguage(string language)
        {
            if (!IsValid(language))
            {
                return;
            }

            _language = language.ToLowerInvariant();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(SettingsKeyPath))
                {
                    if (key != null)
                    {
                        key.SetValue(LanguageValueName, _language, RegistryValueKind.String);
                    }
                }
            }
            catch
            {
            }
        }

        public static string T(string russian, string english)
        {
            return _language == "en" ? english : russian;
        }

        private static bool IsValid(string value)
        {
            return string.Equals(value, "ru", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(value, "en", StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static class Settings
    {
        private const string KeyPath = @"Software\ZgmicroVolumeBridge";
        private const string TargetValue = "TargetId";
        private const string ModeValue = "EmulationMode";
        private const string HideTrayValue = "HideTrayIcon";

        private static string _targetId = "";
        private static string _mode = "auto";
        private static bool _hideTray;

        public static string TargetId
        {
            get { return _targetId; }
        }

        public static string EmulationMode
        {
            get { return _mode; }
        }

        public static bool HideTrayIcon
        {
            get { return _hideTray; }
        }

        public static void Init()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(KeyPath, false))
                {
                    if (key != null)
                    {
                        _targetId = (key.GetValue(TargetValue) as string) ?? "";
                        string mode = key.GetValue(ModeValue) as string;
                        if (IsValidMode(mode))
                        {
                            _mode = mode.ToLowerInvariant();
                        }
                        string hideTray = key.GetValue(HideTrayValue) as string;
                        _hideTray = hideTray == "1" ||
                                    string.Equals(hideTray, "true", StringComparison.OrdinalIgnoreCase);
                    }
                }
            }
            catch
            {
            }
        }

        public static void SetTarget(string id)
        {
            _targetId = id ?? "";
            Write(TargetValue, _targetId);
        }

        public static void SetMode(string mode)
        {
            if (!IsValidMode(mode))
            {
                return;
            }
            _mode = mode.ToLowerInvariant();
            Write(ModeValue, _mode);
        }

        public static void SetHideTrayIcon(bool hidden)
        {
            _hideTray = hidden;
            Write(HideTrayValue, hidden ? "1" : "0");
        }

        public static bool ResolveEmulation(AudioEndpoint endpoint)
        {
            if (_mode == "on")
            {
                return true;
            }
            if (_mode == "off")
            {
                return false;
            }
            return CoreAudio.NameContains(endpoint, "Zgmicro");
        }

        private static void Write(string name, string value)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.CreateSubKey(KeyPath))
                {
                    if (key != null)
                    {
                        key.SetValue(name, value, RegistryValueKind.String);
                    }
                }
            }
            catch
            {
            }
        }

        private static bool IsValidMode(string mode)
        {
            return string.Equals(mode, "auto", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(mode, "on", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(mode, "off", StringComparison.OrdinalIgnoreCase);
        }
    }

    internal static class Diagnostic
    {
        public static void Dump()
        {
            StringBuilder builder = new StringBuilder();
            try
            {
                builder.AppendLine("=== " + Program.AppName + " " + Program.Version + " ===");
                builder.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));

                List<AudioEndpoint> endpoints = CoreAudio.GetActiveRenderEndpoints();
                builder.AppendLine("Active render endpoints: " + endpoints.Count);
                foreach (AudioEndpoint endpoint in endpoints)
                {
                    builder.AppendLine("  - " + endpoint.Name + "  [" + endpoint.MatchText + "]");
                    builder.AppendLine("      id: " + endpoint.Id);
                }

                AudioEndpoint target = CoreAudio.ResolveTarget(Settings.TargetId);
                if (target == null)
                {
                    builder.AppendLine("Target: NOT FOUND");
                }
                else
                {
                    builder.AppendLine();
                    builder.AppendLine("Target: " + target.Name);
                    builder.AppendLine("Id: " + target.Id);
                    builder.AppendLine("Master volume: " + target.GetMasterVolume().ToString("0.000"));
                    builder.AppendLine("Mute: " + target.GetMute());
                    List<SessionInfo> sessions = target.GetSessions();
                    builder.AppendLine("Sessions: " + sessions.Count);
                    foreach (SessionInfo session in sessions)
                    {
                        builder.AppendLine(string.Format("  pid={0} vol={1:0.000} mute={2} state={3} ch={4} chvol={5} id={6}",
                            session.ProcessId, session.Volume, session.Mute, session.State,
                            session.ChannelCount, FormatChannels(session.ChannelVolumes), session.InstanceId));
                    }
                }
            }
            catch (Exception ex)
            {
                builder.AppendLine("ERROR: " + ex);
            }

            string path = Path.Combine(Logger.LogDirectory, "dump.txt");
            try
            {
                File.WriteAllText(path, builder.ToString(), Encoding.UTF8);
            }
            catch
            {
            }
            try
            {
                Console.WriteLine(builder.ToString());
            }
            catch
            {
            }
        }

        public static void SetMaster(float value)
        {
            try
            {
                AudioEndpoint target = CoreAudio.ResolveTarget(Settings.TargetId);
                if (target == null)
                {
                    Logger.Error("--set-master: Zgmicro not found");
                    return;
                }
                target.SetMasterVolume(value);
                Logger.Info("--set-master: " + value.ToString("0.000", CultureInfo.InvariantCulture) +
                            " (read back " + target.GetMasterVolume().ToString("0.000", CultureInfo.InvariantCulture) + ")");
            }
            catch (Exception ex)
            {
                Logger.Error("--set-master failed: " + ex);
            }
        }

        public static void SetAppVolume(string identifier, float value)
        {
            try
            {
                AudioEndpoint target = CoreAudio.ResolveTarget(Settings.TargetId);
                if (target == null)
                {
                    Logger.Error("--set-app: Zgmicro not found");
                    return;
                }

                int matched = 0;
                foreach (SessionInfo session in target.GetSessions())
                {
                    string name = CoreAudio.GetProcessName(session.ProcessId);
                    if (string.Equals(name, identifier, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(session.ProcessId.ToString(), identifier, StringComparison.OrdinalIgnoreCase))
                    {
                        Guid context = Guid.Empty;
                        int hr = session.Control.SetMasterVolume(value, ref context);
                        if (hr == 0)
                        {
                            matched++;
                        }
                    }
                }
                Logger.Info("--set-app: " + identifier + " -> " +
                            value.ToString("0.000", CultureInfo.InvariantCulture) + ", matched=" + matched);
            }
            catch (Exception ex)
            {
                Logger.Error("--set-app failed: " + ex);
            }
        }

        public static void SetAppChannelVolume(string identifier, float value)
        {
            try
            {
                AudioEndpoint target = CoreAudio.ResolveTarget(Settings.TargetId);
                if (target == null)
                {
                    Logger.Error("--set-channel: Zgmicro not found");
                    return;
                }

                int matched = 0;
                foreach (SessionInfo session in target.GetSessions())
                {
                    string name = CoreAudio.GetProcessName(session.ProcessId);
                    if (!string.Equals(name, identifier, StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(session.ProcessId.ToString(), identifier, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    if (session.ChannelControl == null || session.ChannelCount <= 0)
                    {
                        Logger.Error("--set-channel: no channel control for " + name);
                        continue;
                    }

                    float[] volumes = new float[session.ChannelCount];
                    for (int i = 0; i < volumes.Length; i++)
                    {
                        volumes[i] = value;
                    }

                    Guid context = Guid.Empty;
                    int hr = session.ChannelControl.SetAllVolumes((uint)volumes.Length, volumes, ref context);
                    if (hr == 0)
                    {
                        matched++;
                    }
                    else
                    {
                        Marshal.ThrowExceptionForHR(hr);
                    }
                }

                Logger.Info("--set-channel: " + identifier + " -> " +
                            value.ToString("0.000", CultureInfo.InvariantCulture) + ", matched=" + matched);
            }
            catch (Exception ex)
            {
                Logger.Error("--set-channel failed: " + ex);
            }
        }

        private static string FormatChannels(float[] volumes)
        {
            if (volumes == null || volumes.Length == 0)
            {
                return "-";
            }

            StringBuilder builder = new StringBuilder();
            for (int i = 0; i < volumes.Length; i++)
            {
                if (i > 0)
                {
                    builder.Append(',');
                }
                builder.Append(volumes[i].ToString("0.000", CultureInfo.InvariantCulture));
            }
            return builder.ToString();
        }

        public static void Peak(int samples)
        {
            try
            {
                AudioEndpoint target = CoreAudio.ResolveTarget(Settings.TargetId);
                if (target == null)
                {
                    Logger.Error("--peak: Zgmicro not found");
                    return;
                }

                object obj;
                Guid iid = typeof(IAudioMeterInformation).GUID;
                int hr = target.Device.Activate(ref iid, 23, IntPtr.Zero, out obj);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }

                IAudioMeterInformation meter = (IAudioMeterInformation)obj;
                float max = 0f;
                for (int i = 0; i < samples; i++)
                {
                    float peak;
                    if (meter.GetPeakValue(out peak) == 0 && peak > max)
                    {
                        max = peak;
                    }
                    Thread.Sleep(50);
                }

                string text = max.ToString("0.0000", CultureInfo.InvariantCulture);
                Logger.Info("--peak: " + text);
                Console.WriteLine(text);
            }
            catch (Exception ex)
            {
                Logger.Error("--peak failed: " + ex);
            }
        }
    }

    internal sealed class SessionState
    {
        public string InstanceId;
        public uint ProcessId;
        public string ProcessName;
        public float BaseVolume;
        public float AppliedVolume;
        public float AppliedChannelVolume = -1f;
        public bool UserMute;
        public bool AppliedMute;
        public bool UsesChannel;
        public ISimpleAudioVolume Control;
        public IAudioSessionControl SessionControl;
        public IChannelAudioVolume ChannelControl;
        public int ChannelCount;
        public IAudioSessionEvents Sink;
        // Core Audio reports 0 (Inactive) for sessions that are not playing. Writing
        // to those blocks the calling thread for 300-500 ms each on some drivers,
        // which used to pile up into a multi-second lag when the knob was dragged.
        public int SessionStateValue;
    }

    internal sealed class BridgeSnapshot
    {
        public bool DeviceFound;
        public string EndpointName;
        public float Master;
        public bool Mute;
        public int SessionCount;
        public bool Emulated;
    }

    [ComVisible(true)]
    internal sealed class AudioEndpointVolumeSink : IAudioEndpointVolumeCallback
    {
        private readonly BridgeEngine _engine;

        internal AudioEndpointVolumeSink(BridgeEngine engine)
        {
            _engine = engine;
        }

        public int OnNotify(IntPtr notificationData)
        {
            try
            {
                _engine.NoteEndpointEvent();
            }
            catch
            {
            }
            return 0;
        }
    }

    [ComVisible(true)]
    internal sealed class AudioSessionEventsSink : IAudioSessionEvents
    {
        private readonly BridgeEngine _engine;

        internal AudioSessionEventsSink(BridgeEngine engine)
        {
            _engine = engine;
        }

        public int OnDisplayNameChanged(IntPtr displayName, IntPtr eventContext)
        {
            return 0;
        }

        public int OnIconPathChanged(IntPtr iconPath, IntPtr eventContext)
        {
            return 0;
        }

        public int OnSimpleVolumeChanged(float newVolume, bool newMute, IntPtr eventContext)
        {
            try
            {
                if (CoreAudio.ReadEventContext(eventContext) != BridgeEngine.EventContext)
                {
                    _engine.NoteSessionEvent();
                }
            }
            catch
            {
            }
            return 0;
        }

        public int OnChannelVolumeChanged(uint channelCount, IntPtr newChannelVolumes,
            uint changedChannel, IntPtr eventContext)
        {
            return 0;
        }

        public int OnGroupingParamChanged(IntPtr newGroupingParam, IntPtr eventContext)
        {
            return 0;
        }

        public int OnStateChanged(int newState)
        {
            try
            {
                _engine.SignalScan();
            }
            catch
            {
            }
            return 0;
        }

        public int OnSessionDisconnected(int disconnectReason)
        {
            try
            {
                _engine.SignalScan();
            }
            catch
            {
            }
            return 0;
        }
    }

    [ComVisible(true)]
    internal sealed class AudioSessionNotificationSink : IAudioSessionNotification
    {
        private readonly BridgeEngine _engine;

        internal AudioSessionNotificationSink(BridgeEngine engine)
        {
            _engine = engine;
        }

        public int OnSessionCreated(IAudioSessionControl newSession)
        {
            try
            {
                _engine.NoteSessionCreated();
            }
            catch
            {
            }
            return 0;
        }
    }

    internal static class TimePeriod
    {
        [DllImport("winmm.dll", SetLastError = true)]
        private static extern uint timeBeginPeriod(uint period);

        [DllImport("winmm.dll", SetLastError = true)]
        private static extern uint timeEndPeriod(uint period);

        public static void Begin()
        {
            try
            {
                timeBeginPeriod(1);
            }
            catch
            {
            }
        }

        public static void End()
        {
            try
            {
                timeEndPeriod(1);
            }
            catch
            {
            }
        }
    }

    internal sealed class BridgeEngine
    {
        internal static readonly Guid EventContext =
            new Guid("1b3f6d0a-6e1d-4a0b-9f2e-73c5d8a4e6b1");

        private const float Epsilon = 0.0005f;
        private const int EventPollMs = 40;
        private const int FallbackPollMs = 6;
        private const int ScanIntervalMs = 300;
        private const int RetryIntervalMs = 1000;
        private const int DisabledPollMs = 200;

        private readonly object _snapshotSync = new object();
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private readonly Dictionary<string, SessionState> _sessions = new Dictionary<string, SessionState>();
        private readonly AudioEndpointVolumeSink _endpointSink;
        private readonly AudioSessionNotificationSink _sessionNotificationSink;

        private Thread _thread;
        private volatile bool _running;
        private volatile bool _enabled = true;
        private volatile bool _resetRequested = true;
        private volatile bool _scanRequested = true;
        private volatile bool _restoreRequested;
        private volatile bool _releaseRequested;
        private volatile bool _targetChanged;
        private volatile int _pollMs = FallbackPollMs;

        private AudioEndpoint _endpoint;
        private IAudioSessionManager2 _sessionManager;
        private bool _endpointCallbackRegistered;
        private bool _sessionNotificationRegistered;
        private bool _bootstrapped;
        private float _lastMaster;
        private bool _lastMute;
        private bool _masterMuted;
        private DateTime _nextScanUtc = DateTime.MinValue;
        private DateTime _nextEndpointTryUtc = DateTime.MinValue;
        private DateTime _lastMissingLogUtc = DateTime.MinValue;
        private DateTime _lastSessionErrorUtc = DateTime.MinValue;
        private DateTime _lastCapLogUtc = DateTime.MinValue;
        private bool _emulation = true;
        private int _sessionEventCount;
        private int _endpointEventCount;
        private int _sessionCreatedCount;
        private int _failures;
        private BridgeSnapshot _snapshot = new BridgeSnapshot();

        public BridgeEngine()
        {
            _endpointSink = new AudioEndpointVolumeSink(this);
            _sessionNotificationSink = new AudioSessionNotificationSink(this);
        }

        public bool Enabled
        {
            get { return _enabled; }
            set
            {
                if (_enabled == value)
                {
                    return;
                }
                _enabled = value;
                if (value)
                {
                    _resetRequested = true;
                    _scanRequested = true;
                }
                else
                {
                    _releaseRequested = true;
                }
                _wake.Set();
            }
        }

        public BridgeSnapshot Snapshot
        {
            get
            {
                lock (_snapshotSync)
                {
                    return _snapshot;
                }
            }
        }

        public void SetTarget(string id)
        {
            Settings.SetTarget(id);
            _targetChanged = true;
            _wake.Set();
        }

        public void SetEmulationMode(string mode)
        {
            Settings.SetMode(mode);
            _resetRequested = true;
            _wake.Set();
        }

        public void Start()
        {
            if (_thread != null)
            {
                return;
            }
            _running = true;
            _thread = new Thread(ThreadMain);
            _thread.IsBackground = true;
            _thread.Name = "Zgmicro bridge";
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Priority = ThreadPriority.AboveNormal;
            _thread.Start();
        }

        public void Stop()
        {
            _running = false;
            _wake.Set();
            Thread thread = _thread;
            if (thread != null)
            {
                thread.Join(2000);
            }
            _thread = null;
        }

        public void RequestRestore()
        {
            _restoreRequested = true;
            _wake.Set();
        }

        internal void SignalScan()
        {
            _scanRequested = true;
            _wake.Set();
        }

        internal void NoteSessionEvent()
        {
            if (Interlocked.Increment(ref _sessionEventCount) == 1)
            {
                Logger.Info("Session volume event received (fast path active)");
            }
            _wake.Set();
        }

        internal void NoteEndpointEvent()
        {
            if (Interlocked.Increment(ref _endpointEventCount) == 1)
            {
                Logger.Info("Endpoint volume event received (fast path active)");
            }
            _wake.Set();
        }

        internal void NoteSessionCreated()
        {
            if (Interlocked.Increment(ref _sessionCreatedCount) == 1)
            {
                Logger.Info("Session created event received (fast path active)");
            }
            _scanRequested = true;
            _wake.Set();
        }

        private void ThreadMain()
        {
            TimePeriod.Begin();
            try
            {
                while (_running)
                {
                    if (!_enabled)
                    {
                        if (_restoreRequested)
                        {
                            _restoreRequested = false;
                            try
                            {
                                Restore();
                            }
                            catch (Exception ex)
                            {
                                LogError("Restore failed: " + ex);
                            }
                        }
                        if (_releaseRequested)
                        {
                            _releaseRequested = false;
                            try
                            {
                                foreach (SessionState state in new List<SessionState>(_sessions.Values))
                                {
                                    ReleaseChannel(state);
                                }
                            }
                            catch (Exception ex)
                            {
                                LogError("Release failed: " + ex);
                            }
                        }
                        _wake.WaitOne(DisabledPollMs);
                        continue;
                    }

                    if (_resetRequested)
                    {
                        _resetRequested = false;
                        _bootstrapped = false;
                        ResetSessions();
                        _scanRequested = true;
                    }

                    try
                    {
                        Tick();
                        _failures = 0;
                    }
                    catch (Exception ex)
                    {
                        _failures++;
                        if (_failures <= 3 || (_failures % 200) == 0)
                        {
                            LogError("Tick failed: " + ex);
                        }
                    }

                    _wake.WaitOne(_pollMs);
                }
            }
            finally
            {
                Cleanup();
                TimePeriod.End();
            }
        }

        private void Tick()
        {
            if (_restoreRequested)
            {
                _restoreRequested = false;
                Restore();
            }

            if (_targetChanged)
            {
                _targetChanged = false;
                _nextEndpointTryUtc = DateTime.MinValue;
                if (_endpoint != null)
                {
                    string wanted = Settings.TargetId;
                    if (!string.IsNullOrEmpty(wanted) && _endpoint.Id == wanted)
                    {
                        // already on the requested device
                    }
                    else
                    {
                        DropEndpoint("target changed");
                    }
                }
            }

            if (_endpoint == null)
            {
                if (DateTime.UtcNow < _nextEndpointTryUtc)
                {
                    return;
                }
                _nextEndpointTryUtc = DateTime.UtcNow.AddMilliseconds(RetryIntervalMs);
                EnsureEndpoint();
                if (_endpoint == null)
                {
                    return;
                }
            }

            float master;
            bool mute;
            if (!TryReadMaster(out master, out mute))
            {
                DropEndpoint("cannot read endpoint volume");
                return;
            }

            bool first = !_bootstrapped;
            if (first)
            {
                _bootstrapped = true;
                _lastMaster = master;
                _lastMute = mute;
                _masterMuted = false;
                Logger.Info(string.Format(CultureInfo.InvariantCulture,
                    "Attached. Master={0:0.00}, mute={1} (initial mute ignored)", master, mute));
            }

            bool masterChanged = !first && Math.Abs(master - _lastMaster) >= Epsilon;
            bool muteChanged = !first && mute != _lastMute;

            if (masterChanged)
            {
                _lastMaster = master;
            }
            if (muteChanged)
            {
                _lastMute = mute;
                _masterMuted = mute;
            }

            bool scan = _scanRequested || DateTime.UtcNow >= _nextScanUtc;
            if (scan)
            {
                _scanRequested = false;
                _nextScanUtc = DateTime.UtcNow.AddMilliseconds(ScanIntervalMs);
                if (!ScanSessions(master, _masterMuted))
                {
                    return;
                }
            }

            FastSync(master);

            if (masterChanged)
            {
                Logger.Info(string.Format(CultureInfo.InvariantCulture,
                    "Master volume changed to {0:0.00}; applying gain to {1} session(s)", master, _sessions.Count));
                foreach (SessionState state in new List<SessionState>(_sessions.Values))
                {
                    ApplyMaster(state, master);
                }
            }

            if (muteChanged)
            {
                Logger.Info("Master mute changed to " + mute);
                foreach (SessionState state in new List<SessionState>(_sessions.Values))
                {
                    if (mute)
                    {
                        SetMute(state, true);
                    }
                    else
                    {
                        SetMute(state, state.UserMute);
                        ApplyMaster(state, master);
                    }
                }
            }

            UpdateSnapshot(true, master, mute);
        }

        private void EnsureEndpoint()
        {
            string targetId = Settings.TargetId;
            AudioEndpoint endpoint = CoreAudio.ResolveTarget(targetId);
            if (endpoint == null || (!string.IsNullOrEmpty(targetId) && endpoint.Id != targetId))
            {
                if (DateTime.UtcNow - _lastMissingLogUtc > TimeSpan.FromMinutes(1))
                {
                    _lastMissingLogUtc = DateTime.UtcNow;
                    Logger.Info("Target audio endpoint not found");
                }
                UpdateSnapshot(false, 0f, false);
                return;
            }

            bool emulate;
            try
            {
                emulate = Settings.ResolveEmulation(endpoint);
            }
            catch
            {
                emulate = false;
            }

            _endpoint = endpoint;
            _emulation = emulate;
            _bootstrapped = false;
            _masterMuted = false;
            _sessions.Clear();
            _scanRequested = true;
            _nextScanUtc = DateTime.MinValue;
            RegisterEndpointCallbacks();            Logger.Info("Device found: " + endpoint.Name + " | " + endpoint.Id +
                        " | emulation=" + emulate);
            UpdateSnapshot(true, 0f, false);
        }

        private void RegisterEndpointCallbacks()
        {
            bool endpointOk = false;
            try
            {
                int hr = _endpoint.Volume.RegisterControlChangeNotify(_endpointSink);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                _endpointCallbackRegistered = true;
                endpointOk = true;
            }
            catch (Exception ex)
            {
                LogError("Endpoint volume callback registration failed: " + ex);
            }

            bool sessionsOk = false;
            try
            {
                _sessionManager = _endpoint.GetSessionManager();
                int hr = _sessionManager.RegisterSessionNotification(_sessionNotificationSink);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                _sessionNotificationRegistered = true;
                sessionsOk = true;
            }
            catch (Exception ex)
            {
                LogError("Session notification registration failed: " + ex);
            }

            _pollMs = endpointOk && sessionsOk ? EventPollMs : FallbackPollMs;
            Logger.Info("Core Audio events: endpoint=" + endpointOk + ", sessions=" + sessionsOk +
                        "; fallback poll " + _pollMs + " ms");
        }

        private void DropEndpoint(string reason)
        {
            if (_endpoint != null)
            {
                Logger.Info("Device lost: " + reason);
            }

            UnregisterEndpointCallbacks();
            ResetSessions();
            _endpoint = null;
            _sessionManager = null;
            _bootstrapped = false;
            _scanRequested = true;
            _nextEndpointTryUtc = DateTime.UtcNow.AddMilliseconds(RetryIntervalMs);
            _pollMs = FallbackPollMs;
            UpdateSnapshot(false, 0f, false);
        }
        private void UnregisterEndpointCallbacks()
        {
            if (_sessionManager != null && _sessionNotificationRegistered)
            {
                try
                {
                    _sessionManager.UnregisterSessionNotification(_sessionNotificationSink);
                }
                catch
                {
                }
            }
            _sessionNotificationRegistered = false;

            if (_endpoint != null && _endpointCallbackRegistered)
            {
                try
                {
                    _endpoint.Volume.UnregisterControlChangeNotify(_endpointSink);
                }
                catch
                {
                }
            }
            _endpointCallbackRegistered = false;
        }

        private bool TryReadMaster(out float master, out bool mute)
        {
            master = 0f;
            mute = false;
            try
            {
                master = _endpoint.GetMasterVolume();
                mute = _endpoint.GetMute();
                if (master < 0f)
                {
                    master = 0f;
                }
                else if (master > 1f)
                {
                    master = 1f;
                }
                return true;
            }
            catch (Exception ex)
            {
                LogError("Read master failed: " + ex.Message);
                return false;
            }
        }

        private bool ScanSessions(float master, bool mute)
        {
            List<SessionInfo> infos;
            try
            {
                infos = _endpoint.GetSessions();
            }
            catch (Exception ex)
            {
                DropEndpoint("session enumeration failed: " + ex.Message);
                return false;
            }

            HashSet<string> present = new HashSet<string>();
            foreach (SessionInfo info in infos)
            {
                if (string.IsNullOrEmpty(info.InstanceId))
                {
                    continue;
                }
                present.Add(info.InstanceId);

                SessionState state;
                if (!_sessions.TryGetValue(info.InstanceId, out state))
                {
                    state = new SessionState();
                    state.InstanceId = info.InstanceId;
                    state.ProcessId = info.ProcessId;
                    state.ProcessName = CoreAudio.GetProcessName(info.ProcessId);
                    state.BaseVolume = Clamp01(info.Volume);
                    state.AppliedVolume = info.Volume;
                    state.UserMute = info.Mute;
                    state.AppliedMute = info.Mute;
                    state.Control = info.Control;
                    state.SessionControl = info.SessionControl;
                    state.ChannelControl = info.ChannelControl;
                    state.ChannelCount = info.ChannelCount;
                    state.UsesChannel = info.ChannelControl != null && info.ChannelCount > 0;
                    state.SessionStateValue = info.State;
                    _sessions[info.InstanceId] = state;

                    RegisterSessionEvents(state);

                    if (!_emulation)
                    {
                        ResetLeftoverChannel(state, info.ChannelVolumes);
                    }

                    Logger.Info(string.Format(CultureInfo.InvariantCulture,
                        "Session added: {0} (pid {1}) share={2:0.00} mute={3} channels={4}",
                        state.ProcessName, state.ProcessId, info.Volume, info.Mute, info.ChannelCount));

                    ApplyMaster(state, master);
                    if (mute)
                    {
                        SetMute(state, true);
                    }
                    continue;
                }

                state.Control = info.Control;
                state.SessionControl = info.SessionControl;
                state.ChannelControl = info.ChannelControl;
                state.ChannelCount = info.ChannelCount;
                state.UsesChannel = info.ChannelControl != null && info.ChannelCount > 0;
                state.SessionStateValue = info.State;
                state.ProcessId = info.ProcessId;
                if (state.Sink == null)
                {
                    RegisterSessionEvents(state);
                }
                ApplyMaster(state, master);
            }

            List<SessionState> gone = new List<SessionState>();
            foreach (KeyValuePair<string, SessionState> pair in _sessions)
            {
                if (!present.Contains(pair.Key))
                {
                    gone.Add(pair.Value);
                }
            }
            foreach (SessionState state in gone)
            {
                UnregisterSessionEvents(state);
                _sessions.Remove(state.InstanceId);
                Logger.Info("Session removed: " + state.ProcessName + " (pid " + state.ProcessId + ")");
            }

            return true;
        }

        private void FastSync(float master)
        {
            foreach (SessionState state in new List<SessionState>(_sessions.Values))
            {
                if (state.Control == null)
                {
                    continue;
                }

                float volume;
                bool mute;
                try
                {
                    int hr = state.Control.GetMasterVolume(out volume);
                    if (hr != 0)
                    {
                        continue;
                    }
                    hr = state.Control.GetMute(out mute);
                    if (hr != 0)
                    {
                        continue;
                    }
                }
                catch (Exception ex)
                {
                    LogSessionError("Read session " + state.ProcessName + " failed: " + ex.Message);
                    continue;
                }

                if (Math.Abs(volume - state.AppliedVolume) >= Epsilon)
                {
                    float relative = state.UsesChannel ? Clamp01(volume) : RelativeVolume(volume, master);
                    state.BaseVolume = relative;
                    state.AppliedVolume = volume;

                    if (!state.UsesChannel && !_masterMuted && _emulation)
                    {
                        float target = Clamp01(relative * master);
                        if (Math.Abs(target - volume) >= Epsilon)
                        {
                            SetVolume(state, target);
                            LogFallback(state, volume, target, master);
                        }
                    }
                }

                if (!_masterMuted && mute != state.AppliedMute)
                {
                    state.UserMute = mute;
                    state.AppliedMute = mute;
                }
            }
        }

        private void Restore()
        {
            if (_endpoint == null || !_emulation)
            {
                return;
            }

            float master;
            bool mute;
            if (!TryReadMaster(out master, out mute))
            {
                return;
            }

            foreach (SessionState state in new List<SessionState>(_sessions.Values))
            {
                SetMute(state, state.UserMute);
                ApplyMaster(state, master);
            }

            Logger.Info("Restored " + _sessions.Count + " session(s) under master " +
                        master.ToString("0.00", CultureInfo.InvariantCulture));
        }

        private void RegisterSessionEvents(SessionState state)
        {
            if (state.SessionControl == null || state.Sink != null)
            {
                return;
            }

            try
            {
                AudioSessionEventsSink sink = new AudioSessionEventsSink(this);
                int hr = state.SessionControl.RegisterAudioSessionNotification(sink);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                state.Sink = sink;
            }
            catch (Exception ex)
            {
                _pollMs = FallbackPollMs;
                LogSessionError("Subscribe " + state.ProcessName + " failed: " + ex.Message);
            }
        }

        private void UnregisterSessionEvents(SessionState state)
        {
            if (state.Sink == null)
            {
                return;
            }
            try
            {
                if (state.SessionControl != null)
                {
                    state.SessionControl.UnregisterAudioSessionNotification(state.Sink);
                }
            }
            catch
            {
            }
            state.Sink = null;
        }

        private void ResetSessions()
        {
            foreach (SessionState state in _sessions.Values)
            {
                UnregisterSessionEvents(state);
                ReleaseChannel(state);
            }
            _sessions.Clear();
        }

        private void ReleaseChannel(SessionState state)
        {
            if (state.UsesChannel && state.AppliedChannelVolume >= 0f &&
                Math.Abs(state.AppliedChannelVolume - 1f) >= Epsilon)
            {
                SetChannelVolume(state, 1f);
            }
        }

        private void ResetLeftoverChannel(SessionState state, float[] volumes)
        {
            if (state.ChannelControl == null || state.ChannelCount <= 0 || volumes == null)
            {
                return;
            }

            bool attenuated = false;
            for (int i = 0; i < volumes.Length && i < state.ChannelCount; i++)
            {
                if (volumes[i] < 1f - Epsilon)
                {
                    attenuated = true;
                    break;
                }
            }
            if (attenuated)
            {
                SetChannelVolume(state, 1f);
            }
        }

        private void ApplyMaster(SessionState state, float master)
        {
            if (!_emulation)
            {
                return;
            }

            // Writing to an idle session costs hundreds of milliseconds on some
            // drivers, and a dragged knob produces dozens of changes per second.
            // Skip idle sessions; ScanSessions re-applies the gain as soon as the
            // session becomes active again.
            if (state.SessionStateValue == 0)
            {
                // Mark as "not yet applied" (-1) instead of pretending it is done,
                // so the gain is written as soon as the session starts playing.
                state.AppliedChannelVolume = -1f;
                state.AppliedVolume = -1f;
                return;
            }

            if (state.UsesChannel)
            {
                if (SetChannelVolume(state, master))
                {
                    return;
                }
                state.UsesChannel = false;
            }

            float target = Clamp01(state.BaseVolume * master);
            if (state.AppliedVolume < 0f || Math.Abs(target - state.AppliedVolume) >= Epsilon)
            {
                SetVolume(state, target);
            }
        }

        private bool SetChannelVolume(SessionState state, float value)
        {
            if (state.ChannelControl == null || state.ChannelCount <= 0)
            {
                return false;
            }

            value = Clamp01(value);
            if (state.AppliedChannelVolume >= 0f &&
                Math.Abs(value - state.AppliedChannelVolume) < Epsilon)
            {
                return true;
            }

            try
            {
                float[] volumes = new float[state.ChannelCount];
                for (int i = 0; i < volumes.Length; i++)
                {
                    volumes[i] = value;
                }

                Guid context = EventContext;
                int hr = state.ChannelControl.SetAllVolumes((uint)volumes.Length, volumes, ref context);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                state.AppliedChannelVolume = value;
                return true;
            }
            catch (Exception ex)
            {
                state.AppliedChannelVolume = -1f;
                state.UsesChannel = false;
                LogSessionError("Set channel volume for " + state.ProcessName + " failed: " + ex.Message);
                return false;
            }
        }

        private void SetVolume(SessionState state, float value)
        {
            if (state.Control == null)
            {
                return;
            }

            value = Clamp01(value);
            try
            {
                Guid context = EventContext;
                int hr = state.Control.SetMasterVolume(value, ref context);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                state.AppliedVolume = value;
            }
            catch (Exception ex)
            {
                LogSessionError("Set volume for " + state.ProcessName + " failed: " + ex.Message);
            }
        }

        private void SetMute(SessionState state, bool mute)
        {
            if (state.Control == null)
            {
                return;
            }

            try
            {
                Guid context = EventContext;
                int hr = state.Control.SetMute(mute, ref context);
                if (hr != 0)
                {
                    Marshal.ThrowExceptionForHR(hr);
                }
                state.AppliedMute = mute;
            }
            catch (Exception ex)
            {
                LogSessionError("Set mute for " + state.ProcessName + " failed: " + ex.Message);
            }
        }

        private static float RelativeVolume(float volume, float master)
        {
            volume = Clamp01(volume);
            if (master <= 0.005f)
            {
                return volume;
            }

            return Clamp01(volume / master);
        }

        private static float Clamp01(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }
            if (value > 1f)
            {
                return 1f;
            }
            return value;
        }

        private void UpdateSnapshot(bool found, float master, bool mute)
        {
            BridgeSnapshot snapshot = new BridgeSnapshot();
            snapshot.DeviceFound = found;
            snapshot.EndpointName = found && _endpoint != null ? _endpoint.Name : null;
            snapshot.Master = master;
            snapshot.Mute = mute;
            snapshot.SessionCount = _sessions.Count;
            snapshot.Emulated = _emulation;

            lock (_snapshotSync)
            {
                _snapshot = snapshot;
            }
        }

        private void LogFallback(SessionState state, float from, float to, float master)
        {
            DateTime now = DateTime.UtcNow;
            if (now - _lastCapLogUtc < TimeSpan.FromSeconds(1))
            {
                return;
            }
            _lastCapLogUtc = now;
            Logger.Info(string.Format(CultureInfo.InvariantCulture,
                "Fallback limited {0}: {1:0.000} -> {2:0.000} (master {3:0.000})",
                state.ProcessName, from, to, master));
        }

        private void LogSessionError(string message)
        {
            if (DateTime.UtcNow - _lastSessionErrorUtc < TimeSpan.FromSeconds(30))
            {
                return;
            }
            _lastSessionErrorUtc = DateTime.UtcNow;
            Logger.Error(message);
        }

        private static void LogError(string message)
        {
            Logger.Error(message);
        }

        private void Cleanup()
        {
            UnregisterEndpointCallbacks();
            ResetSessions();
            _endpoint = null;
            UpdateSnapshot(false, 0f, false);
            Logger.Info("Bridge engine stopped");
        }
    }

    internal sealed class TrayContext : ApplicationContext
    {
        private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string RunValueName = "ZgmicroVolumeBridge";
        private const string IconFileName = "icon.ico";

        private readonly Bitmap _defaultIconBitmap;
        private readonly Icon _defaultIcon;
        private Icon _customIcon;
        private Bitmap _customIconBitmap;
        private readonly NotifyIcon _notifyIcon;
        private readonly ContextMenuStrip _menu;
        private readonly ToolStripMenuItem _statusItem;
        private readonly ToolStripMenuItem _enableItem;
        private readonly ToolStripMenuItem _autostartItem;
        private readonly ToolStripMenuItem _restoreItem;
        private readonly ToolStripMenuItem _logItem;
        private readonly ToolStripMenuItem _folderItem;
        private readonly ToolStripMenuItem _changeIconItem;
        private readonly ToolStripMenuItem _resetIconItem;
        private readonly ToolStripMenuItem _exitItem;
        private readonly ToolStripMenuItem _languageItem;
        private readonly ToolStripMenuItem _russianItem;
        private readonly ToolStripMenuItem _englishItem;
        private readonly ToolStripMenuItem _targetItem;
        private readonly ToolStripMenuItem _emulationItem;
        private readonly ToolStripMenuItem _emulationAutoItem;
        private readonly ToolStripMenuItem _emulationOnItem;
        private readonly ToolStripMenuItem _emulationOffItem;
        private readonly System.Windows.Forms.Timer _uiTimer;
        private readonly BridgeEngine _engine;
        private readonly EventWaitHandle _showSignal;
        private readonly ToolStripMenuItem _hideTrayItem;
        private volatile bool _showRequested;
        private bool _trayHiddenByUser;

        public TrayContext()
        {
            _defaultIconBitmap = CreateIconBitmap();
            _defaultIcon = Icon.FromHandle(_defaultIconBitmap.GetHicon());
            _customIcon = LoadSavedIcon(out _customIconBitmap);
            _menu = new ContextMenuStrip();

            _statusItem = new ToolStripMenuItem();
            _statusItem.Enabled = false;
            _enableItem = new ToolStripMenuItem();
            _enableItem.CheckOnClick = true;
            _enableItem.Checked = true;
            _enableItem.CheckedChanged += OnEnabledChanged;

            _autostartItem = new ToolStripMenuItem();
            _autostartItem.CheckOnClick = true;
            _autostartItem.Checked = IsAutostartEnabled();
            _autostartItem.CheckedChanged += OnAutostartChanged;

            _restoreItem = new ToolStripMenuItem();
            _restoreItem.Click += OnRestore;

            _logItem = new ToolStripMenuItem();
            _logItem.Click += OnOpenLog;

            _folderItem = new ToolStripMenuItem();
            _folderItem.Click += OnOpenLogFolder;

            _changeIconItem = new ToolStripMenuItem();
            _changeIconItem.Click += OnChangeIcon;

            _resetIconItem = new ToolStripMenuItem();
            _resetIconItem.Click += OnResetIcon;

            _exitItem = new ToolStripMenuItem();
            _exitItem.Click += OnExit;

            _hideTrayItem = new ToolStripMenuItem();
            _hideTrayItem.Click += OnHideTray;

            _languageItem = new ToolStripMenuItem();
            _russianItem = new ToolStripMenuItem("Русский");
            _englishItem = new ToolStripMenuItem("English");
            _russianItem.Click += delegate { ChangeLanguage("ru"); };
            _englishItem.Click += delegate { ChangeLanguage("en"); };
            _languageItem.DropDownItems.Add(_russianItem);
            _languageItem.DropDownItems.Add(_englishItem);

            _targetItem = new ToolStripMenuItem();
            _targetItem.DropDownOpening += delegate { PopulateTargets(); };

            _emulationItem = new ToolStripMenuItem();
            _emulationAutoItem = new ToolStripMenuItem();
            _emulationOnItem = new ToolStripMenuItem();
            _emulationOffItem = new ToolStripMenuItem();
            _emulationAutoItem.Click += delegate { ChangeEmulationMode("auto"); };
            _emulationOnItem.Click += delegate { ChangeEmulationMode("on"); };
            _emulationOffItem.Click += delegate { ChangeEmulationMode("off"); };
            _emulationItem.DropDownItems.Add(_emulationAutoItem);
            _emulationItem.DropDownItems.Add(_emulationOnItem);
            _emulationItem.DropDownItems.Add(_emulationOffItem);

            _menu.Items.Add(_statusItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_enableItem);
            _menu.Items.Add(_autostartItem);
            _menu.Items.Add(_targetItem);
            _menu.Items.Add(_emulationItem);
            _menu.Items.Add(_languageItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_restoreItem);
            _menu.Items.Add(_logItem);
            _menu.Items.Add(_folderItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_changeIconItem);
            _menu.Items.Add(_resetIconItem);
            _menu.Items.Add(new ToolStripSeparator());
            _menu.Items.Add(_hideTrayItem);
            _menu.Items.Add(_exitItem);

            _menu.Opening += delegate
            {
                _enableItem.Checked = _engine != null && _engine.Enabled;
            };

            _notifyIcon = new NotifyIcon();
            _notifyIcon.Icon = _customIcon != null ? _customIcon : _defaultIcon;
            _notifyIcon.Text = Program.AppName;
            _notifyIcon.ContextMenuStrip = _menu;
            _trayHiddenByUser = Settings.HideTrayIcon;
            _notifyIcon.Visible = !_trayHiddenByUser;
            _notifyIcon.DoubleClick += delegate { ShowStatus(); };

            // A second launch signals this instance to reveal the tray icon
            // (or the hidden menu) so the app is never stranded in the background.
            bool createdSignal;
            _showSignal = new EventWaitHandle(false, EventResetMode.AutoReset,
                Program.ShowSignalName, out createdSignal);
            StartShowSignalListener();

            _engine = new BridgeEngine();
            _engine.Start();

            _uiTimer = new System.Windows.Forms.Timer();
            _uiTimer.Interval = 500;
            _uiTimer.Tick += OnUiTick;
            _uiTimer.Start();

            ApplyLanguage();

            Logger.Info("Tray icon visible=" + _notifyIcon.Visible + ". Language=" + Loc.Language + ", autostart=" + _autostartItem.Checked +
                        (_customIcon != null ? ", custom icon=" + IconPath : ", default icon"));
        }

        private void StartShowSignalListener()
        {
            Thread thread = new Thread(delegate()
            {
                while (true)
                {
                    try
                    {
                        _showSignal.WaitOne();
                        _showRequested = true;
                    }
                    catch (ObjectDisposedException)
                    {
                        return;
                    }
                    catch (Exception ex)
                    {
                        Logger.Error("Show signal listener error: " + ex.Message);
                    }
                }
            });
            thread.IsBackground = true;
            thread.Name = "ShowSignalListener";
            thread.Start();
        }

        private void OnHideTray(object sender, EventArgs e)
        {
            ShowTrayIcon(false);
        }

        private void ShowTrayIcon(bool visible)
        {
            _trayHiddenByUser = !visible;
            Settings.SetHideTrayIcon(!visible);
            _notifyIcon.Visible = visible;
            Logger.Info("Tray icon visible=" + visible);

            if (visible)
            {
                // Brief balloon so a second launch visibly confirms the icon is back.
                try
                {
                    _notifyIcon.BalloonTipTitle = Program.AppName;
                    _notifyIcon.BalloonTipText = Loc.T("Значок показан в трее.",
                        "Tray icon shown.");
                    _notifyIcon.ShowBalloonTip(2000);
                }
                catch
                {
                }
            }
        }

        private void ChangeLanguage(string language)
        {
            if (Loc.Language == language)
            {
                ApplyLanguage();
                return;
            }

            Loc.SetLanguage(language);
            Logger.Info("Language changed to " + Loc.Language);
            ApplyLanguage();
        }

        private void ApplyLanguage()
        {
            _enableItem.Text = Loc.T("Включено", "Enabled");
            _autostartItem.Text = Loc.T("Запускать с Windows", "Start with Windows");
            _targetItem.Text = Loc.T("Устройство", "Output device");
            _emulationItem.Text = Loc.T("Режим громкости", "Volume mode");
            _emulationAutoItem.Text = Loc.T("Авто (эмулировать для Zgmicro)", "Auto (emulate for Zgmicro)");
            _emulationOnItem.Text = Loc.T("Всегда эмулировать", "Always emulate");
            _emulationOffItem.Text = Loc.T("Не вмешиваться (нативный режим)", "Native (do not interfere)");
            _restoreItem.Text = Loc.T("Восстановить громкость приложений", "Restore app volumes");
            _logItem.Text = Loc.T("Открыть лог", "Open log");
            _folderItem.Text = Loc.T("Открыть папку с логом", "Open log folder");
            _changeIconItem.Text = Loc.T("Сменить иконку...", "Change icon...");
            _resetIconItem.Text = Loc.T("Сбросить иконку", "Reset icon");
            _hideTrayItem.Text = Loc.T("Скрыть значок из трея", "Hide tray icon");
            _exitItem.Text = Loc.T("Выход", "Exit");
            _languageItem.Text = "Язык / Language";
            _russianItem.Checked = Loc.Language == "ru";
            _englishItem.Checked = Loc.Language == "en";
            _emulationAutoItem.Checked = Settings.EmulationMode == "auto";
            _emulationOnItem.Checked = Settings.EmulationMode == "on";
            _emulationOffItem.Checked = Settings.EmulationMode == "off";

            BridgeSnapshot snapshot = _engine == null ? null : _engine.Snapshot;
            UpdateStatusItem(snapshot);
            UpdateTooltip(snapshot);
        }

        private void OnUiTick(object sender, EventArgs e)
        {
            if (_showRequested)
            {
                _showRequested = false;
                ShowTrayIcon(true);
            }

            BridgeSnapshot snapshot = _engine.Snapshot;
            UpdateStatusItem(snapshot);
            UpdateTooltip(snapshot);
        }

        private void UpdateStatusItem(BridgeSnapshot snapshot)
        {
            string text = snapshot == null || !snapshot.DeviceFound
                ? Loc.T("Устройство: не найдено", "Device: not found")
                : Loc.T("Устройство: ", "Device: ") +
                  (string.IsNullOrEmpty(snapshot.EndpointName) ? Loc.T("найдено", "found") : snapshot.EndpointName);
            if (_statusItem.Text != text)
            {
                _statusItem.Text = text;
            }
        }

        private void UpdateTooltip(BridgeSnapshot snapshot)
        {
            string text;
            if (snapshot == null || !snapshot.DeviceFound)
            {
                text = Loc.T("Мост: устройство не найдено", "Bridge: no device");
            }
            else
            {
                text = string.Format(CultureInfo.InvariantCulture,
                    Loc.T("Мост: {0}% | сессий: {1}", "Bridge: {0}% | sessions: {1}"),
                    (int)Math.Round(snapshot.Master * 100), snapshot.SessionCount);
            }

            if (text.Length > 63)
            {
                text = text.Substring(0, 63);
            }
            if (_notifyIcon.Text != text)
            {
                _notifyIcon.Text = text;
            }
        }

        private void OnEnabledChanged(object sender, EventArgs e)
        {
            _engine.Enabled = _enableItem.Checked;
            Logger.Info("Bridge enabled: " + _enableItem.Checked);
        }

        private void OnAutostartChanged(object sender, EventArgs e)
        {
            try
            {
                SetAutostart(_autostartItem.Checked);
                Logger.Info("Autostart set to " + _autostartItem.Checked);
            }
            catch (Exception ex)
            {
                Logger.Error("Autostart change failed: " + ex);
                MessageBox.Show(Loc.T("Не удалось изменить автозапуск:\r\n",
                        "Could not change autostart:\r\n") + ex.Message, Program.AppName,
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                _autostartItem.Checked = IsAutostartEnabled();
            }
        }

        private void OnRestore(object sender, EventArgs e)
        {
            _engine.RequestRestore();
        }

        private void OnOpenLog(object sender, EventArgs e)
        {
            OpenPath(Logger.LogPath);
        }

        private void OnOpenLogFolder(object sender, EventArgs e)
        {
            OpenPath(Logger.LogDirectory);
        }

        private void OpenPath(string path)
        {
            try
            {
                if (!string.IsNullOrEmpty(path))
                {
                    Process.Start(path);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Open path failed: " + ex.Message);
            }
        }

        private static string IconPath
        {
            get { return Path.Combine(Path.GetDirectoryName(Application.ExecutablePath), IconFileName); }
        }

        private static string ShortName(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "";
            }
            return name.Length > 48 ? name.Substring(0, 48) + "..." : name;
        }

        private void ChangeTarget(string id)
        {
            _engine.SetTarget(id);
            Logger.Info("Target endpoint set to '" + id + "'");
        }

        private void ChangeEmulationMode(string mode)
        {
            _engine.SetEmulationMode(mode);
            Logger.Info("Emulation mode set to " + mode);
            ApplyLanguage();
        }

        private void PopulateTargets()
        {
            _targetItem.DropDownItems.Clear();

            ToolStripMenuItem auto = new ToolStripMenuItem(Loc.T("Автоопределение", "Auto-detect"));
            auto.CheckOnClick = false;
            auto.Checked = string.IsNullOrEmpty(Settings.TargetId);
            auto.Click += delegate { ChangeTarget(""); };
            _targetItem.DropDownItems.Add(auto);

            _targetItem.DropDownItems.Add(new ToolStripSeparator());

            List<AudioEndpoint> endpoints = null;
            try
            {
                endpoints = CoreAudio.GetActiveRenderEndpoints();
            }
            catch (Exception ex)
            {
                Logger.Error("Enumerate endpoints failed: " + ex.Message);
            }

            string currentId = Settings.TargetId;
            if (endpoints != null)
            {
                foreach (AudioEndpoint endpoint in endpoints)
                {
                    string id = endpoint.Id;
                    ToolStripMenuItem item = new ToolStripMenuItem(ShortName(endpoint.Name));
                    item.CheckOnClick = false;
                    item.Checked = string.Equals(id, currentId, StringComparison.OrdinalIgnoreCase);
                    item.Click += delegate { ChangeTarget(id); };
                    _targetItem.DropDownItems.Add(item);
                }
            }
        }

        private void OnChangeIcon(object sender, EventArgs e)
        {
            using (OpenFileDialog dialog = new OpenFileDialog())
            {
                dialog.Title = Loc.T("Выберите иконку для трея", "Choose a tray icon");
                dialog.Filter = Loc.T(
                    "Иконки и изображения|*.ico;*.png;*.jpg;*.jpeg;*.bmp|Иконки (*.ico)|*.ico|Изображения (*.png;*.jpg;*.bmp)|*.png;*.jpg;*.bmp",
                    "Icons and images|*.ico;*.png;*.jpg;*.jpeg;*.bmp|Icons (*.ico)|*.ico|Images (*.png;*.jpg;*.bmp)|*.png;*.jpg;*.bmp");
                dialog.CheckFileExists = true;
                if (dialog.ShowDialog() != DialogResult.OK)
                {
                    return;
                }

                Icon icon = null;
                Bitmap bitmap = null;
                try
                {
                    icon = LoadIconFromFile(dialog.FileName, out bitmap);
                    SaveIcon(icon, IconPath);
                    ApplyCustomIcon(icon, bitmap);
                    Logger.Info("Tray icon changed from " + dialog.FileName);
                }
                catch (Exception ex)
                {
                    if (icon != null)
                    {
                        icon.Dispose();
                    }
                    if (bitmap != null)
                    {
                        bitmap.Dispose();
                    }
                    Logger.Error("Change tray icon failed: " + ex);
                    MessageBox.Show(Loc.T("Не удалось загрузить иконку:\r\n", "Could not load the icon:\r\n") + ex.Message,
                        Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }

        private void OnResetIcon(object sender, EventArgs e)
        {
            try
            {
                if (File.Exists(IconPath))
                {
                    File.Delete(IconPath);
                }
                ApplyCustomIcon(null, null);
                Logger.Info("Custom tray icon reset");
            }
            catch (Exception ex)
            {
                Logger.Error("Reset tray icon failed: " + ex);
                MessageBox.Show(Loc.T("Не удалось сбросить иконку:\r\n", "Could not reset the icon:\r\n") + ex.Message,
                    Program.AppName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ApplyCustomIcon(Icon icon, Bitmap bitmap)
        {
            Icon previousIcon = _customIcon;
            Bitmap previousBitmap = _customIconBitmap;

            _customIcon = icon;
            _customIconBitmap = bitmap;
            _notifyIcon.Icon = _customIcon != null ? _customIcon : _defaultIcon;

            if (previousIcon != null)
            {
                previousIcon.Dispose();
            }
            if (previousBitmap != null)
            {
                previousBitmap.Dispose();
            }
        }

        private static Icon LoadSavedIcon(out Bitmap bitmap)
        {
            bitmap = null;
            try
            {
                if (!File.Exists(IconPath))
                {
                    return null;
                }
                byte[] data = File.ReadAllBytes(IconPath);
                using (MemoryStream stream = new MemoryStream(data))
                {
                    return new Icon(stream);
                }
            }
            catch (Exception ex)
            {
                Logger.Error("Load saved tray icon failed: " + ex.Message);
                return null;
            }
        }

        private static Icon LoadIconFromFile(string path, out Bitmap bitmap)
        {
            bitmap = null;

            if (string.Equals(Path.GetExtension(path), ".ico", StringComparison.OrdinalIgnoreCase))
            {
                byte[] data = File.ReadAllBytes(path);
                using (MemoryStream stream = new MemoryStream(data))
                {
                    return new Icon(stream);
                }
            }

            using (Image image = Image.FromFile(path))
            {
                Bitmap canvas = new Bitmap(32, 32);
                using (Graphics graphics = Graphics.FromImage(canvas))
                {
                    graphics.Clear(Color.Transparent);
                    graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    float scale = Math.Min(32f / image.Width, 32f / image.Height);
                    int width = Math.Max(1, (int)Math.Round(image.Width * scale));
                    int height = Math.Max(1, (int)Math.Round(image.Height * scale));
                    graphics.DrawImage(image, (32 - width) / 2, (32 - height) / 2, width, height);
                }
                bitmap = canvas;
                return Icon.FromHandle(canvas.GetHicon());
            }
        }

        private static void SaveIcon(Icon icon, string path)
        {
            string temp = path + ".tmp";
            using (FileStream stream = File.Create(temp))
            {
                icon.Save(stream);
            }
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(temp, path);
        }

        private void OnExit(object sender, EventArgs e)
        {
            Logger.Info("Exit requested");
            _uiTimer.Stop();
            _engine.Stop();
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _menu.Dispose();
            if (_customIcon != null)
            {
                _customIcon.Dispose();
            }
            if (_customIconBitmap != null)
            {
                _customIconBitmap.Dispose();
            }
            _defaultIcon.Dispose();
            _defaultIconBitmap.Dispose();
            ExitThread();
        }

        private void ShowStatus()
        {
            BridgeSnapshot snapshot = _engine.Snapshot;
            StringBuilder builder = new StringBuilder();
            builder.AppendLine(Program.AppName + " " + Program.Version);
            builder.AppendLine();
            builder.AppendLine(Loc.T("Устройство: ", "Device: ") +
                (snapshot == null || !snapshot.DeviceFound
                    ? Loc.T("не найдено", "not found")
                    : snapshot.EndpointName));
            builder.AppendLine(Loc.T("Режим: ", "Mode: ") +
                (snapshot != null && snapshot.Emulated
                    ? Loc.T("эмуляция громкости", "volume emulation")
                    : Loc.T("нативный", "native")));

            if (snapshot != null && snapshot.DeviceFound)
            {
                builder.AppendLine(Loc.T("Общая громкость: ", "Master volume: ") +
                    (int)Math.Round(snapshot.Master * 100) + "%");
                builder.AppendLine(Loc.T("Без звука: ", "Mute: ") +
                    (snapshot.Mute ? Loc.T("вкл", "on") : Loc.T("выкл", "off")));
                builder.AppendLine(Loc.T("Режим: ", "Mode: ") +
                    (snapshot.Emulated ? Loc.T("эмуляция", "emulated") : Loc.T("нативный", "native")));
            }

            builder.AppendLine(Loc.T("Аудиосессий: ", "Audio sessions: ") +
                (snapshot == null ? 0 : snapshot.SessionCount));
            builder.AppendLine(Loc.T("Мост: ", "Bridge: ") +
                (_enableItem.Checked ? Loc.T("включён", "enabled") : Loc.T("выключен", "disabled")));
            builder.AppendLine(Loc.T("Автозапуск: ", "Autostart: ") +
                (_autostartItem.Checked ? Loc.T("включён", "enabled") : Loc.T("выключен", "disabled")));
            builder.AppendLine();
            builder.AppendLine(Loc.T("Лог: ", "Log: ") + Logger.LogPath);

            MessageBox.Show(builder.ToString(), Program.AppName,
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private static Bitmap CreateIconBitmap()
        {
            Bitmap bitmap = new Bitmap(16, 16);
            using (Graphics graphics = Graphics.FromImage(bitmap))
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.Clear(Color.Transparent);

                using (Brush background = new SolidBrush(Color.FromArgb(37, 99, 235)))
                {
                    graphics.FillEllipse(background, 0, 0, 15, 15);
                }

                using (Brush foreground = new SolidBrush(Color.White))
                {
                    graphics.FillRectangle(foreground, 3.5f, 6f, 2.5f, 4f);
                    PointF[] cone = new PointF[]
                    {
                        new PointF(6f, 6.5f),
                        new PointF(9f, 4f),
                        new PointF(9f, 12f),
                        new PointF(6f, 9.5f)
                    };
                    graphics.FillPolygon(foreground, cone);
                }

                using (Pen pen = new Pen(Color.White, 1f))
                {
                    graphics.DrawArc(pen, 9f, 5f, 4.5f, 6f, -60f, 120f);
                }
            }
            return bitmap;
        }

        private static bool IsAutostartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, false))
                {
                    return key != null && key.GetValue(RunValueName) != null;
                }
            }
            catch
            {
                return false;
            }
        }

        private static void SetAutostart(bool enabled)
        {
            using (RegistryKey key = Registry.CurrentUser.OpenSubKey(RunKeyPath, true))
            {
                if (key == null)
                {
                    throw new InvalidOperationException(Loc.T("Не удалось открыть ключ автозапуска.",
                        "Could not open the autostart registry key."));
                }

                if (enabled)
                {
                    key.SetValue(RunValueName, "\"" + Application.ExecutablePath + "\"");
                }
                else
                {
                    key.DeleteValue(RunValueName, false);
                }
            }
        }
    }
}
