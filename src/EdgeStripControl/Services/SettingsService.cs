using System;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>Holds the current settings and saves every change.</summary>
    internal sealed class SettingsService
    {
        private readonly ISettingsStore _store;

        /// <summary>Initializes a new instance of the <see cref="SettingsService"/> class.</summary>
        /// <param name="store">The settings store.</param>
        /// <param name="initial">The loaded settings.</param>
        public SettingsService(ISettingsStore store, AppSettings initial)
        {
            _store = store ?? throw new ArgumentNullException(nameof(store));
            Current = initial ?? throw new ArgumentNullException(nameof(initial));
            if (!Current.HasDeviceKey)
            {
                Update(Current.WithNewDeviceKey(DeviceIdentity.CreateKey()));
            }
        }

        /// <summary>
        /// Raised after the settings changed.
        /// </summary>
        public event EventHandler? Changed;

        /// <summary>
        /// Gets the current settings.
        /// </summary>
        public AppSettings Current { get; private set; }

        /// <summary>Replaces the current settings and saves them.</summary>
        /// <param name="settings">The new settings.</param>
        public void Update(AppSettings settings)
        {
            if (settings is null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            if (ReferenceEquals(settings, Current))
            {
                return;
            }

            Current = settings;
            _store.TrySave(settings);
            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Computes the device ID for a unit.
        /// </summary>
        /// <param name="identitySource">The serial-number-based identity text (memory only).</param>
        /// <returns>The device ID.</returns>
        public string ComputeDeviceId(string identitySource)
        {
            return DeviceIdentity.ComputeId(Current.GetDeviceKey(), identitySource);
        }

        /// <summary>
        /// Returns the record of a device; remembers a new device under the lowest free number.
        /// </summary>
        /// <param name="id">The device ID.</param>
        /// <returns>The device record.</returns>
        public DeviceRecord GetOrAddDevice(string id)
        {
            DeviceRecord? existing = Current.FindDevice(id);
            if (existing is not null)
            {
                return existing;
            }

            int number = 1;
            while (number < DeviceRecord.MaxNumber && IsNumberUsed(number))
            {
                number++;
            }

            var record = new DeviceRecord(id, number, null);
            if (!IsNumberUsed(number))
            {
                Update(Current.WithDevice(record));
            }

            return record;
        }

        /// <summary>
        /// Stores a changed device record.
        /// </summary>
        /// <param name="record">The record.</param>
        public void UpdateDevice(DeviceRecord record)
        {
            Update(Current.WithDevice(record));
        }

        private bool IsNumberUsed(int number)
        {
            foreach (DeviceRecord device in Current.Devices)
            {
                if (device.Number == number)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
