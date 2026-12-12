using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>Records the values of a newly connected device.</summary>
    internal sealed class SettingsSync
    {
        private readonly SettingsService _settings;
        private readonly Dictionary<string, DisplaySettings> _connectValues = new Dictionary<string, DisplaySettings>(StringComparer.Ordinal);

        /// <summary>Initializes a new instance of the <see cref="SettingsSync"/> class.</summary>
        /// <param name="settings">The settings.</param>
        public SettingsSync(SettingsService settings)
        {
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        /// <summary>
        /// Raised on the UI thread after a device's connection values were recorded.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Returns the values read when a device last connected ("My initial values"), or <see langword="null"/> if
        /// it has not connected in this session.
        /// </summary>
        /// <param name="deviceId">The device ID.</param>
        /// <returns>The values, or <see langword="null"/>.</returns>
        public DisplaySettings? ConnectValues(string deviceId)
        {
            return deviceId is not null && _connectValues.TryGetValue(deviceId, out DisplaySettings? values) ? values : null;
        }

        /// <summary>Handles a device that has just been read.</summary>
        /// <param name="device">The ready device.</param>
        public void OnConnected(EdgeController device)
        {
            if (device is null)
            {
                throw new ArgumentNullException(nameof(device));
            }

            DisplaySettings? actual = device.Settings;

            // An unconfirmed reading (device possibly not ready) is never used.
            if (actual is null || !device.SettingsConfirmed)
            {
                return;
            }

            // Replaced on every connection (program start, device plugged in again, resume).
            _connectValues[device.DeviceId] = actual;
            Changed?.Invoke(this, EventArgs.Empty);

            DeviceRecord? record = _settings.Current.FindDevice(device.DeviceId);
            if (record is not null && !actual.Equals(record.LastApplied))
            {
                _settings.UpdateDevice(record.WithLastApplied(actual));
            }
        }
    }
}
