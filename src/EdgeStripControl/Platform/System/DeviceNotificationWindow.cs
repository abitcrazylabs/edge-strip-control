using System;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// A hidden message-only window that receives HID device arrival and removal notifications from Windows.
    /// </summary>
    internal sealed class DeviceNotificationWindow : NativeWindow, ISystemEvents
    {
        private IntPtr _notificationHandle;
        private bool _disposed;

        /// <summary>
        /// Initializes a new instance of the <see cref="DeviceNotificationWindow"/> class and registers for HID
        /// device interface notifications.
        /// </summary>
        public DeviceNotificationWindow()
        {
            CreateHandle(new CreateParams { Parent = NativeMethods.HwndMessage });

            NativeMethods.HidD_GetHidGuid(out Guid hidGuid);
            var filter = new NativeMethods.DevBroadcastDeviceInterfaceFilter
            {
                Size = Marshal.SizeOf<NativeMethods.DevBroadcastDeviceInterfaceFilter>(),
                DeviceType = NativeMethods.DbtDevtypDeviceInterface,
                ClassGuid = hidGuid,
            };
            _notificationHandle = NativeMethods.RegisterDeviceNotification(Handle, ref filter, NativeMethods.DeviceNotifyWindowHandle);
        }

        /// <inheritdoc />
        public event EventHandler<DeviceInterfaceEventArgs>? HidInterfaceChanged;

        /// <summary>
        /// Gets a value indicating whether Windows accepted the notification registration.
        /// </summary>
        public bool IsRegistered => _notificationHandle != IntPtr.Zero;

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            if (_notificationHandle != IntPtr.Zero)
            {
                NativeMethods.UnregisterDeviceNotification(_notificationHandle);
                _notificationHandle = IntPtr.Zero;
            }

            DestroyHandle();
        }

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WmDeviceChange && m.LParam != IntPtr.Zero)
            {
                int eventType = m.WParam.ToInt32();
                bool arrived = eventType == NativeMethods.DbtDeviceArrival;
                bool removed = eventType == NativeMethods.DbtDeviceRemoveComplete;
                if ((arrived || removed) && Marshal.ReadInt32(m.LParam, 4) == NativeMethods.DbtDevtypDeviceInterface)
                {
                    string path = Marshal.PtrToStringUni(IntPtr.Add(m.LParam, NativeMethods.DeviceInterfaceNameOffset)) ?? string.Empty;
                    HidInterfaceChanged?.Invoke(this, new DeviceInterfaceEventArgs(arrived, path));
                }
            }

            base.WndProc(ref m);
        }
    }
}
