using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// A hidden top-level window that receives messages Windows broadcasts to all top-level windows: WM_SETTINGCHANGE
    /// (light/dark mode), WM_POWERBROADCAST (sleep, resume, and the registered display on/off notification),
    /// WM_DISPLAYCHANGE (monitors connected or disconnected), and the "show main window" request of a second
    /// instance.
    /// </summary>
    internal sealed class BroadcastWindow : NativeWindow, ISystemBroadcasts
    {
        /// <summary>Name of the registered "show main window" message (unique to this program).</summary>
        private const string ShowMessageName = "EdgeStripControl.ShowMainWindow.c77515d4-a4a5-4977-bbba-afe51f4f3bdf";

        /// <summary>GUID_CONSOLE_DISPLAY_STATE values (Microsoft documentation "Power Setting GUIDs").</summary>
        private const int DisplayStateOff = 0;
        private const int DisplayStateOn = 1;
        private const int DisplayStateDimmed = 2;

        private readonly int _showMessage;
        private IntPtr _displayNotification;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="BroadcastWindow"/> class and registers for display on/off
        /// notifications.
        /// </summary>
        public BroadcastWindow()
        {
            _showMessage = NativeMethods.RegisterWindowMessage(ShowMessageName);

            // No WS_VISIBLE: the window is never shown. Size 0 × 0 at 0, 0.
            CreateHandle(new CreateParams
            {
                Caption = string.Empty,
                Style = NativeMethods.WsPopup,
                ExStyle = NativeMethods.WsExToolWindow,
            });

            // Modern Standby computers may report only the display turning off and on.
            Guid displayState = NativeMethods.GuidConsoleDisplayState;
            _displayNotification = NativeMethods.RegisterPowerSettingNotification(Handle, ref displayState, NativeMethods.DeviceNotifyWindowHandle);
        }

        /// <inheritdoc />
        public event EventHandler? SettingsChanged;

        /// <inheritdoc />
        public event EventHandler? ShowMainWindowRequested;

        /// <inheritdoc />
        public event EventHandler<SystemPowerEventArgs>? PowerEvent;

        /// <inheritdoc />
        public event EventHandler? DisplayChanged;

        /// <inheritdoc />
        public bool DisplayNotificationsRegistered => _displayNotification != IntPtr.Zero;

        /// <summary>Asks the running instance to show its main window.</summary>
        public static void RequestShowMainWindow()
        {
            int message = NativeMethods.RegisterWindowMessage(ShowMessageName);
            if (message == 0)
            {
                return;
            }

            // The user just started this process, so it may hand the foreground right to the running instance.
            _ = NativeMethods.AllowSetForegroundWindow(NativeMethods.AsfwAny);
            _ = NativeMethods.PostMessage(NativeMethods.HwndBroadcast, message, IntPtr.Zero, IntPtr.Zero);
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_displayNotification != IntPtr.Zero)
            {
                _ = NativeMethods.UnregisterPowerSettingNotification(_displayNotification);
                _displayNotification = IntPtr.Zero;
            }

            DestroyHandle();
        }

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WmSettingChange)
            {
                SettingsChanged?.Invoke(this, EventArgs.Empty);
            }
            else if (m.Msg == NativeMethods.WmPowerBroadcast)
            {
                SystemPowerEvent? powerEvent = ToPowerEvent(m.WParam.ToInt32(), m.LParam);
                if (powerEvent is SystemPowerEvent value && !_disposed)
                {
                    PowerEvent?.Invoke(this, new SystemPowerEventArgs(value));
                }
            }
            else if (m.Msg == NativeMethods.WmDisplayChange)
            {
                if (!_disposed)
                {
                    DisplayChanged?.Invoke(this, EventArgs.Empty);
                }
            }
            else if (_showMessage != 0 && m.Msg == _showMessage)
            {
                ShowMainWindowRequested?.Invoke(this, EventArgs.Empty);
            }

            base.WndProc(ref m);
        }

        private static SystemPowerEvent? ToPowerEvent(int type, IntPtr data)
        {
            switch (type)
            {
                case NativeMethods.PbtApmSuspend:
                    return SystemPowerEvent.Suspending;
                case NativeMethods.PbtApmResumeAutomatic:
                    return SystemPowerEvent.ResumedAutomatic;
                case NativeMethods.PbtApmResumeSuspend:
                    return SystemPowerEvent.ResumedByUser;
                case NativeMethods.PbtPowerSettingChange:
                    return DisplayState(data);
                default:
                    return null;
            }
        }

        private static SystemPowerEvent? DisplayState(IntPtr data)
        {
            // POWERBROADCAST_SETTING: GUID PowerSetting; DWORD DataLength; UCHAR Data[] (a DWORD for this setting).
            if (data == IntPtr.Zero)
            {
                return null;
            }

            byte[] guid = new byte[16];
            Marshal.Copy(data, guid, 0, guid.Length);
            if (new Guid(guid) != NativeMethods.GuidConsoleDisplayState
                || Marshal.ReadInt32(data, NativeMethods.PowerSettingDataLengthOffset) < sizeof(int))
            {
                return null;
            }

            return Marshal.ReadInt32(data, NativeMethods.PowerSettingDataOffset) switch
            {
                DisplayStateOff => SystemPowerEvent.DisplayOff,
                DisplayStateOn => SystemPowerEvent.DisplayOn,
                DisplayStateDimmed => SystemPowerEvent.DisplayDimmed,
                _ => null,
            };
        }
    }
}
