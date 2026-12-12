using System;
using System.Globalization;
using System.Threading;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using EdgeStripControl.Diagnostics;
using EdgeStripControl.Platform.Ddc;
using EdgeStripControl.Platform.Discovery;
using EdgeStripControl.Platform.Hid;
using EdgeStripControl.Platform.System;
using EdgeStripControl.Platform.Touch;
using EdgeStripControl.Services;
using EdgeStripControl.Storage;
using EdgeStripControl.UI;
using EdgeStripControl.UI.Localization;
using EdgeStripControl.UI.Resources;
using EdgeStripControl.UI.Theme;

namespace EdgeStripControl
{
    /// <summary>
    /// Application entry point and composition root: creates the services and wires them together.
    /// </summary>
    internal static class Program
    {
        /// <summary>Name of the mutex that keeps a single instance running.</summary>
        private const string SingleInstanceMutexName = @"Local\EdgeStripControl.SingleInstance.c77515d4-a4a5-4977-bbba-afe51f4f3bdf";

        /// <summary>Number of version parts written to the error log, for example "0.1.0".</summary>
        private const int VersionFieldCount = 3;

        /// <summary>The error log; <see langword="null"/> until the settings folder is known.</summary>
        private static ErrorLog? _errorLog;

        /// <summary>Starts the application.</summary>
        /// <returns>The process exit code.</returns>
        [STAThread]
        private static int Main()
        {
            using (var mutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out bool createdNew))
            {
                if (!createdNew)
                {
                    BroadcastWindow.RequestShowMainWindow();
                    return 0;
                }

                try
                {
                    Run();
                }
                finally
                {
                    mutex.ReleaseMutex();
                }
            }

            return 0;
        }

        private static void Run()
        {
            // Restore EdgeStripControl.exe.config if it is missing, before Windows Forms reads it. It takes effect
            // from the next start; the tray tells the user.
            var appConfig = new AppConfigFile(typeof(Program).Assembly.Location, AppDomain.CurrentDomain.SetupInformation.ConfigurationFile);
            AppConfigStatus appConfigStatus = appConfig.EnsureExists();

            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += OnThreadException;
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Dark or light title bars and rounded corners for every window and menu.
            UiTheme.Frame = new WindowFrame();

            string settingsDirectory = JsonSettingsStore.GetDefaultDirectory();
            Version? version = typeof(Program).Assembly.GetName().Version;
            _errorLog = new ErrorLog(settingsDirectory, version is null ? string.Empty : version.ToString(VersionFieldCount));
            ISettingsStore settingsStore = new JsonSettingsStore(settingsDirectory);
            SettingsLoadResult loaded = settingsStore.LoadOrCreate();
            var settings = new SettingsService(settingsStore, loaded.Settings);

            // The first start follows the Windows display language; the choice is then remembered.
            string? language = settings.Current.Language;
            if (language is null)
            {
                language = LanguageNames.FromWindows(CultureInfo.CurrentUICulture);
                settings.Update(settings.Current.WithLanguage(language));
            }

            UiLanguage.Apply(language);
            UiFonts.SetTextSize(settings.Current.TextSize);

            // Window fonts follow the DPI of the monitor each window is on (read when each font is created).
            var appearance = new SystemAppearance();
            UiFonts.SetSystemDpiSource(appearance.SystemDpi);
            var sync = new SettingsSync(settings);

            // Diagnostics record nothing until diagnostics mode is turned on.
            var diagnosticsLog = new DiagnosticsLog();

            using (var broadcasts = new BroadcastWindow())
            using (var systemEvents = new DeviceNotificationWindow())
            using (var devices = new DeviceManager(new EdgeDeviceLocator(), new HidChannelOpener(diagnosticsLog), systemEvents, settings, sync, diagnosticsLog, new IcueDetector()))
            using (var power = new PowerService(devices, new DdcPowerController(), diagnosticsLog))
            using (var gestures = new GestureService(new RawTouchSource(), new TouchGestureSettings(), new TouchMappingQuery(), new TouchMappingLauncher(), devices, power, settings, diagnosticsLog))
            using (var scheduler = new ApplyScheduler(devices, settings))
            using (var systemPower = new SystemPowerMonitor(broadcasts, devices, power, gestures, diagnosticsLog))
            {
                var presets = new PresetService(devices, scheduler, settings, sync);
                using (var context = new TrayApplicationContext(loaded.Status, appConfigStatus, devices, power, scheduler, settings, presets, gestures, appearance, diagnosticsLog, broadcasts, new ShellLauncher(settingsDirectory), new DpiProbe(), new StartupRegistration(Application.ExecutablePath), systemPower))
                {
                    Application.Run(context);
                }
            }

            UiTheme.ReleaseCache();
        }

        /// <summary>Handles exceptions on the UI thread.</summary>
        private static void OnThreadException(object sender, ThreadExceptionEventArgs e)
        {
            _errorLog?.Write(e.Exception, "UI thread");
            ShowUnexpectedError();
        }

        /// <summary>Handles exceptions on other threads.</summary>
        private static void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            _errorLog?.Write(e.ExceptionObject as Exception, "Background thread");
            ShowUnexpectedError();
        }

        private static void ShowUnexpectedError()
        {
            MessageBox.Show(Strings.UnexpectedErrorText, Strings.AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
