using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Services
{
    /// <summary>The presets of the current device: built-in presets, user presets, and "My initial values".</summary>
    internal sealed class PresetService
    {
        private readonly DeviceManager _devices;
        private readonly ApplyScheduler _scheduler;
        private readonly SettingsService _settings;
        private readonly SettingsSync _sync;

        /// <summary>Initializes a new instance of the <see cref="PresetService"/> class.</summary>
        /// <param name="devices">The device manager.</param>
        /// <param name="scheduler">Receives the values of a chosen preset.</param>
        /// <param name="settings">Stores the user presets and each device's selected preset.</param>
        /// <param name="sync">Holds the values read when each device connected ("My initial values").</param>
        public PresetService(DeviceManager devices, ApplyScheduler scheduler, SettingsService settings, SettingsSync sync)
        {
            _devices = devices ?? throw new ArgumentNullException(nameof(devices));
            _scheduler = scheduler ?? throw new ArgumentNullException(nameof(scheduler));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _sync = sync ?? throw new ArgumentNullException(nameof(sync));
        }

        /// <summary>
        /// Raised on the UI thread when "My initial values" of a device changed (it connected again).
        /// </summary>
        public event EventHandler? Changed
        {
            add => _sync.Changed += value;
            remove => _sync.Changed -= value;
        }

        /// <summary>Gets the built-in presets.</summary>
        public IReadOnlyList<Preset> BuiltIns => BuiltInPresets.All;

        /// <summary>Gets the user presets.</summary>
        public IReadOnlyList<Preset> UserPresets => _settings.Current.Presets;

        /// <summary>Gets a value indicating whether no more user presets can be saved.</summary>
        public bool IsFull => _settings.Current.Presets.Count >= AppSettings.MaxUserPresets;

        /// <summary>
        /// Gets "My initial values" of the current device: the values read when it last connected (memory only), or
        /// <see langword="null"/> if they are not known yet.
        /// </summary>
        public Preset? Initial
        {
            get
            {
                EdgeController? device = _devices.Current;
                DisplaySettings? values = device is null ? null : _sync.ConnectValues(device.DeviceId);
                return values is null ? null : Preset.Initial(values);
            }
        }

        /// <summary>Returns the preset whose values are shown now, or <see langword="null"/> for "Custom".</summary>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public Preset? Shown()
        {
            DisplaySettings? shown = _scheduler.ShownValues;
            DeviceRecord? record = CurrentRecord();
            if (shown is null || record is null)
            {
                return null;
            }

            Preset? selected = Find(record.SelectedPresetId ?? Preset.InitialId);
            return selected is not null && selected.Values.Equals(shown) ? selected : null;
        }

        /// <summary>
        /// Returns a preset by ID, or <see langword="null"/> if it does not exist (for the current device).
        /// </summary>
        /// <param name="id">The preset ID.</param>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public Preset? Find(string? id)
        {
            if (string.Equals(id, Preset.InitialId, StringComparison.Ordinal))
            {
                return Initial;
            }

            return BuiltInPresets.Find(id) ?? _settings.Current.FindPreset(id);
        }

        /// <summary>Returns the user preset with a name (case-insensitive), or <see langword="null"/>.</summary>
        /// <param name="name">The name.</param>
        /// <returns>The preset, or <see langword="null"/>.</returns>
        public Preset? FindByName(string name)
        {
            foreach (Preset preset in _settings.Current.Presets)
            {
                if (Preset.SameName(preset.Name, name))
                {
                    return preset;
                }
            }

            return null;
        }

        /// <summary>Chooses a preset for the current device: its values become the shown (pending) values.</summary>
        /// <param name="preset">The preset.</param>
        public void Choose(Preset preset)
        {
            if (preset is null)
            {
                throw new ArgumentNullException(nameof(preset));
            }

            if (ReadyDevice() is null)
            {
                return;
            }

            SetSelected(preset.Id);
            _scheduler.SetAll(preset.Values);
        }

        /// <summary>Saves the shown values as a user preset.</summary>
        /// <param name="name">The name as entered.</param>
        /// <returns>The saved preset, or <see langword="null"/> if the name is not valid, nothing is shown, or the list is full.</returns>
        public Preset? SaveShown(string name)
        {
            string? cleaned = Preset.NormalizeName(name);
            DisplaySettings? values = _scheduler.ShownValues;
            if (cleaned is null || values is null)
            {
                return null;
            }

            var presets = new List<Preset>(_settings.Current.Presets);
            Preset? existing = FindByName(cleaned);
            Preset saved;
            if (existing is not null)
            {
                saved = existing.WithName(cleaned).WithValues(values);
                presets[presets.IndexOf(existing)] = saved;
            }
            else
            {
                if (IsFull)
                {
                    return null;
                }

                saved = Preset.TryCreateUser(NewUserId(), cleaned, values)!;
                presets.Add(saved);
            }

            _settings.Update(_settings.Current.WithPresets(presets));
            SetSelected(saved.Id);
            return saved;
        }

        /// <summary>Renames a user preset.</summary>
        /// <param name="id">The ID of the user preset.</param>
        /// <param name="name">The new name as entered.</param>
        /// <returns><see langword="true"/> if the preset was renamed.</returns>
        public bool Rename(string id, string name)
        {
            string? cleaned = Preset.NormalizeName(name);
            Preset? preset = _settings.Current.FindPreset(id);
            if (cleaned is null || preset is null)
            {
                return false;
            }

            Preset? other = FindByName(cleaned);
            var presets = new List<Preset>();
            foreach (Preset item in _settings.Current.Presets)
            {
                if (ReferenceEquals(item, preset))
                {
                    presets.Add(item.WithName(cleaned));
                }
                else if (!ReferenceEquals(item, other))
                {
                    presets.Add(item);
                }
            }

            if (other is not null && !ReferenceEquals(other, preset))
            {
                ClearSelection(other.Id);
            }

            _settings.Update(_settings.Current.WithPresets(presets));
            return true;
        }

        /// <summary>Deletes a user preset.</summary>
        /// <param name="id">The ID of the user preset.</param>
        /// <returns><see langword="true"/> if the preset was deleted.</returns>
        public bool Delete(string id)
        {
            Preset? preset = _settings.Current.FindPreset(id);
            if (preset is null)
            {
                return false;
            }

            var presets = new List<Preset>(_settings.Current.Presets);
            presets.Remove(preset);
            _settings.Update(_settings.Current.WithPresets(presets));
            ClearSelection(id);
            return true;
        }

        private static string NewUserId(Func<string, bool> isUsed)
        {
            var bytes = new byte[4];
            using (var random = RandomNumberGenerator.Create())
            {
                string id;
                do
                {
                    random.GetBytes(bytes);
                    id = Preset.UserIdFrom(bytes);
                }
                while (isUsed(id));

                return id;
            }
        }

        private string NewUserId()
        {
            return NewUserId(id => _settings.Current.FindPreset(id) is not null);
        }

        private EdgeController? ReadyDevice()
        {
            EdgeController? device = _devices.Current;
            return device is not null && device.State == DeviceState.Ready ? device : null;
        }

        private DeviceRecord? CurrentRecord()
        {
            EdgeController? device = _devices.Current;
            return device is null ? null : _settings.Current.FindDevice(device.DeviceId);
        }

        private void SetSelected(string id)
        {
            DeviceRecord? record = CurrentRecord();
            if (record is not null && !string.Equals(record.SelectedPresetId, id, StringComparison.Ordinal))
            {
                _settings.UpdateDevice(record.WithSelectedPreset(id));
            }
        }

        private void ClearSelection(string id)
        {
            // Any device (not only the current one) may have selected the removed preset.
            foreach (DeviceRecord record in _settings.Current.Devices)
            {
                if (string.Equals(record.SelectedPresetId, id, StringComparison.Ordinal))
                {
                    _settings.UpdateDevice(record.WithSelectedPreset(null));
                }
            }
        }
    }
}
