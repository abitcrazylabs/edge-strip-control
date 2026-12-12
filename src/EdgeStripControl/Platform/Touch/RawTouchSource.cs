using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Gestures;
using EdgeStripControl.Platform.Native;

namespace EdgeStripControl.Platform.Touch
{
    /// <summary>
    /// Receives touch screen reports through Raw Input on a hidden message-only window and passes on only the reports
    /// of the selected touch screen (the XENEON EDGE).
    /// </summary>
    internal sealed class RawTouchSource : NativeWindow, ITouchSource
    {
        /// <summary>HID usage page: Digitizers.</summary>
        private const ushort DigitizerPage = 0x0D;

        /// <summary>HID usage (Digitizers page): Touch Screen top-level collection.</summary>
        private const ushort TouchScreenUsage = 0x04;

        /// <summary>HID usage (Digitizers page): Tip Switch, on while the finger touches.</summary>
        private const ushort TipSwitchUsage = 0x42;

        /// <summary>HID usage (Digitizers page): Contact Identifier.</summary>
        private const ushort ContactIdUsage = 0x51;

        /// <summary>HID usage (Digitizers page): Contact Count, the number of valid contacts in a frame.</summary>
        private const ushort ContactCountUsage = 0x54;

        /// <summary>HID usage page: Generic Desktop.</summary>
        private const ushort GenericDesktopPage = 0x01;

        /// <summary>HID usage (Generic Desktop page): X.</summary>
        private const ushort XUsage = 0x30;

        /// <summary>HID usage (Generic Desktop page): Y.</summary>
        private const ushort YUsage = 0x31;

        /// <summary>Buttons read per finger at most (Tip Switch, In Range, Confidence, …).</summary>
        private const int MaxButtonUsages = 32;

        /// <summary>Most Raw Input device handles remembered; more means devices were re-attached many times.</summary>
        private const int MaxKnownDevices = 32;

        /// <summary>Largest value-capability list accepted from a touch screen.</summary>
        private const int MaxValueCaps = 512;

        private readonly Dictionary<IntPtr, TouchDevice?> _devices = new Dictionary<IntPtr, TouchDevice?>();
        private readonly List<TouchContact> _contacts = new List<TouchContact>(16);
        private readonly ushort[] _buttons = new ushort[MaxButtonUsages];
        private byte[] _buffer = new byte[512];
        private byte[] _report = Array.Empty<byte>();
        private string? _targetPath;
        private bool _disposed;

        /// <inheritdoc />
        public event EventHandler<TouchReportEventArgs>? ReportReceived;

        /// <inheritdoc />
        public bool IsListening { get; private set; }

        /// <inheritdoc />
        public int LastError { get; private set; }

        /// <inheritdoc />
        public int DeviceReports { get; private set; }

        /// <inheritdoc />
        public int IgnoredReports { get; private set; }

        /// <inheritdoc />
        public int UnreadableReports { get; private set; }

        /// <inheritdoc />
        public DateTime? LastDeviceReport { get; private set; }

        /// <inheritdoc />
        public int ContactSlots { get; private set; }

        /// <inheritdoc />
        public bool HasContactCount { get; private set; }

        /// <inheritdoc />
        public bool Start(string touchDevicePath)
        {
            if (string.IsNullOrEmpty(touchDevicePath))
            {
                throw new ArgumentException("The touch screen path is required.", nameof(touchDevicePath));
            }

            if (_disposed)
            {
                return false;
            }

            Stop();
            DeviceReports = 0;
            IgnoredReports = 0;
            UnreadableReports = 0;
            LastDeviceReport = null;
            ContactSlots = 0;
            HasContactCount = false;
            LastError = 0;

            CreateHandle(new CreateParams { Parent = NativeMethods.HwndMessage });
            var registration = new[]
            {
                new NativeMethods.RawInputDevice
                {
                    UsagePage = DigitizerPage,
                    Usage = TouchScreenUsage,
                    Flags = NativeMethods.RidevInputSink,
                    Target = Handle,
                },
            };
            if (!NativeMethods.RegisterRawInputDevices(registration, 1, (uint)Marshal.SizeOf<NativeMethods.RawInputDevice>()))
            {
                LastError = Marshal.GetLastWin32Error();
                DestroyHandle();
                return false;
            }

            _targetPath = NormalizePath(touchDevicePath);
            IsListening = true;
            return true;
        }

        /// <inheritdoc />
        public void Stop()
        {
            if (IsListening)
            {
                var removal = new[]
                {
                    new NativeMethods.RawInputDevice
                    {
                        UsagePage = DigitizerPage,
                        Usage = TouchScreenUsage,
                        Flags = NativeMethods.RidevRemove,
                        Target = IntPtr.Zero,
                    },
                };
                NativeMethods.RegisterRawInputDevices(removal, 1, (uint)Marshal.SizeOf<NativeMethods.RawInputDevice>());
                IsListening = false;
            }

            if (Handle != IntPtr.Zero)
            {
                DestroyHandle();
            }

            ForgetDevices();
            _targetPath = null;
            _contacts.Clear();
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            Stop();
            _disposed = true;
        }

        /// <inheritdoc />
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == NativeMethods.WmInput && IsListening)
            {
                OnInput(m.LParam);
            }

            // DefWindowProc must also see WM_INPUT so that Windows releases the report.
            base.WndProc(ref m);
        }

        private static string NormalizePath(string path)
        {
            // Raw Input may report the NT form "\??\" of the same Win32 path "\\?\".
            return path.StartsWith(@"\??\", StringComparison.Ordinal) ? @"\\?\" + path.Substring(4) : path;
        }

        private static long NowMs()
        {
            return (long)(Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency);
        }

        private static double Normalize(uint raw, int min, int max)
        {
            double value = ((double)raw - min) / (max - min);
            return value < 0 ? 0 : value > 1 ? 1 : value;
        }

        private void OnInput(IntPtr rawInput)
        {
            uint headerSize = (uint)(8 + (2 * IntPtr.Size));
            uint size = 0;
            if (NativeMethods.GetRawInputData(rawInput, NativeMethods.RidInput, null, ref size, headerSize) != 0 || size == 0)
            {
                return;
            }

            if (_buffer.Length < size)
            {
                _buffer = new byte[size];
            }

            uint read = NativeMethods.GetRawInputData(rawInput, NativeMethods.RidInput, _buffer, ref size, headerSize);
            if (read == uint.MaxValue || read < headerSize + 8 || BitConverter.ToUInt32(_buffer, 0) != NativeMethods.RimTypeHid)
            {
                return;
            }

            IntPtr handle = IntPtr.Size == 8
                ? new IntPtr(BitConverter.ToInt64(_buffer, NativeMethods.RawInputHeaderDeviceOffset))
                : new IntPtr(BitConverter.ToInt32(_buffer, NativeMethods.RawInputHeaderDeviceOffset));
            TouchDevice? device = Lookup(handle);
            if (device is null)
            {
                IgnoredReports++;
                return;
            }

            // RAWHID: dwSizeHid, dwCount, then dwCount reports of dwSizeHid bytes each.
            int offset = (int)headerSize;
            long reportSize = BitConverter.ToUInt32(_buffer, offset);
            long reportCount = BitConverter.ToUInt32(_buffer, offset + 4);
            offset += 8;
            if (reportSize == 0 || reportCount == 0 || reportSize != device.ReportLength || offset + (reportSize * reportCount) > read)
            {
                UnreadableReports++;
                return;
            }

            if (_report.Length != reportSize)
            {
                _report = new byte[reportSize];
            }

            long now = NowMs();
            for (long i = 0; i < reportCount && IsListening; i++)
            {
                Buffer.BlockCopy(_buffer, offset + (int)(i * reportSize), _report, 0, (int)reportSize);
                if (!ParseReport(device))
                {
                    UnreadableReports++;
                    continue;
                }

                DeviceReports++;
                LastDeviceReport = DateTime.Now;
                ReportReceived?.Invoke(this, new TouchReportEventArgs(now, _contacts));
            }
        }

        /// <summary>
        /// Returns the parser for a Raw Input device, or <see langword="null"/> if it is not the selected touch
        /// screen.
        /// </summary>
        private TouchDevice? Lookup(IntPtr handle)
        {
            if (_devices.TryGetValue(handle, out TouchDevice? known))
            {
                return known;
            }

            if (_devices.Count >= MaxKnownDevices)
            {
                ForgetDevices();
            }

            TouchDevice? device = null;
            string? name = ReadDeviceName(handle);
            if (name is not null && _targetPath is not null && string.Equals(NormalizePath(name), _targetPath, StringComparison.OrdinalIgnoreCase))
            {
                device = TouchDevice.Create(handle);
                if (device is not null)
                {
                    ContactSlots = device.Slots.Length;
                    HasContactCount = device.HasContactCount;
                }
            }

            _devices[handle] = device;
            return device;
        }

        private static string? ReadDeviceName(IntPtr handle)
        {
            uint chars = 0;
            if (NativeMethods.GetRawInputDeviceInfo(handle, NativeMethods.RidiDeviceName, IntPtr.Zero, ref chars) != 0 || chars == 0 || chars > short.MaxValue)
            {
                return null;
            }

            IntPtr buffer = Marshal.AllocHGlobal((int)(chars + 1) * 2);
            try
            {
                uint copied = NativeMethods.GetRawInputDeviceInfo(handle, NativeMethods.RidiDeviceName, buffer, ref chars);
                return copied == uint.MaxValue || copied == 0 ? null : Marshal.PtrToStringUni(buffer, (int)Math.Min(copied, chars)).TrimEnd('\0');
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        private void ForgetDevices()
        {
            foreach (TouchDevice? device in _devices.Values)
            {
                device?.Dispose();
            }

            _devices.Clear();
        }

        /// <summary>Reads the fingers of the current report (<c>_report</c>) into the reused contact list.</summary>
        /// <returns><see langword="false"/> if the report is not a touch report of the expected layout.</returns>
        private bool ParseReport(TouchDevice device)
        {
            _contacts.Clear();
            int slotsToRead = device.Slots.Length;
            if (device.HasContactCount)
            {
                // Hybrid mode: the first report of a frame carries the number of contacts; later reports carry 0
                // and continue the same frame. Slots beyond that number are padding.
                if (!GetValue(device, DigitizerPage, device.ContactCountCollection, ContactCountUsage, out uint count))
                {
                    return false;
                }

                if (count > 0)
                {
                    device.RemainingInFrame = (int)Math.Min(count, int.MaxValue);
                }

                slotsToRead = Math.Min(device.RemainingInFrame, device.Slots.Length);
                device.RemainingInFrame -= slotsToRead;
            }

            for (int i = 0; i < slotsToRead; i++)
            {
                FingerSlot slot = device.Slots[i];
                if (!GetValue(device, GenericDesktopPage, slot.Collection, XUsage, out uint x)
                    || !GetValue(device, GenericDesktopPage, slot.Collection, YUsage, out uint y))
                {
                    return false;
                }

                bool touching = IsTipDown(device, slot.Collection);
                if (!device.HasContactCount && !touching && x == 0 && y == 0)
                {
                    // Without a contact count, an empty slot is padding.
                    continue;
                }

                int id = slot.HasContactId && GetValue(device, DigitizerPage, slot.Collection, ContactIdUsage, out uint contactId)
                    ? (int)Math.Min(contactId, int.MaxValue)
                    : i;
                _contacts.Add(new TouchContact(id, touching, Normalize(x, slot.XMin, slot.XMax), Normalize(y, slot.YMin, slot.YMax)));
            }

            return true;
        }

        private bool GetValue(TouchDevice device, ushort page, ushort collection, ushort usage, out uint value)
        {
            return NativeMethods.HidP_GetUsageValue(NativeMethods.HidpInput, page, collection, usage, out value, device.PreparsedData, _report, (uint)_report.Length)
                == NativeMethods.HidpStatusSuccess;
        }

        private bool IsTipDown(TouchDevice device, ushort collection)
        {
            uint length = (uint)_buttons.Length;
            if (NativeMethods.HidP_GetUsages(NativeMethods.HidpInput, DigitizerPage, collection, _buttons, ref length, device.PreparsedData, _report, (uint)_report.Length)
                != NativeMethods.HidpStatusSuccess)
            {
                return false;
            }

            for (int i = 0; i < length && i < _buttons.Length; i++)
            {
                if (_buttons[i] == TipSwitchUsage)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// One finger collection of the report: where its X and Y are and their ranges.
        /// </summary>
        private sealed class FingerSlot
        {
            public FingerSlot(ushort collection)
            {
                Collection = collection;
            }

            public ushort Collection { get; }

            public bool HasX { get; set; }

            public bool HasY { get; set; }

            public bool HasContactId { get; set; }

            public int XMin { get; set; }

            public int XMax { get; set; }

            public int YMin { get; set; }

            public int YMax { get; set; }
        }

        /// <summary>
        /// The report layout of the selected touch screen, built from its preparsed data.
        /// </summary>
        private sealed class TouchDevice : IDisposable
        {
            private TouchDevice(IntPtr preparsedData, int reportLength, FingerSlot[] slots, bool hasContactCount, ushort contactCountCollection)
            {
                PreparsedData = preparsedData;
                ReportLength = reportLength;
                Slots = slots;
                HasContactCount = hasContactCount;
                ContactCountCollection = contactCountCollection;
            }

            public IntPtr PreparsedData { get; private set; }

            public int ReportLength { get; }

            public FingerSlot[] Slots { get; }

            public bool HasContactCount { get; }

            public ushort ContactCountCollection { get; }

            public int RemainingInFrame { get; set; }

            /// <summary>Reads the report layout.</summary>
            public static TouchDevice? Create(IntPtr handle)
            {
                uint size = 0;
                if (NativeMethods.GetRawInputDeviceInfo(handle, NativeMethods.RidiPreparsedData, IntPtr.Zero, ref size) != 0 || size == 0 || size > int.MaxValue)
                {
                    return null;
                }

                IntPtr preparsed = Marshal.AllocHGlobal((int)size);
                TouchDevice? device = null;
                try
                {
                    if (NativeMethods.GetRawInputDeviceInfo(handle, NativeMethods.RidiPreparsedData, preparsed, ref size) == uint.MaxValue
                        || NativeMethods.HidP_GetCaps(preparsed, out NativeMethods.HidpCaps caps) != NativeMethods.HidpStatusSuccess)
                    {
                        return null;
                    }

                    ushort count = caps.Counts[NativeMethods.CapsInputValueCapsIndex];
                    if (count == 0 || count > MaxValueCaps)
                    {
                        return null;
                    }

                    var raw = new byte[count * NativeMethods.HidpValueCapsSize];
                    if (NativeMethods.HidP_GetValueCaps(NativeMethods.HidpInput, raw, ref count, preparsed) != NativeMethods.HidpStatusSuccess)
                    {
                        return null;
                    }

                    var slots = new SortedDictionary<ushort, FingerSlot>();
                    bool hasContactCount = false;
                    ushort contactCountCollection = 0;
                    for (int i = 0; i < count; i++)
                    {
                        int at = i * NativeMethods.HidpValueCapsSize;
                        ushort page = BitConverter.ToUInt16(raw, at + NativeMethods.ValueCapsUsagePageOffset);
                        ushort collection = BitConverter.ToUInt16(raw, at + NativeMethods.ValueCapsLinkCollectionOffset);
                        bool isRange = raw[at + NativeMethods.ValueCapsIsRangeOffset] != 0;
                        ushort usageMin = BitConverter.ToUInt16(raw, at + NativeMethods.ValueCapsUsageOffset);
                        ushort usageMax = isRange ? BitConverter.ToUInt16(raw, at + NativeMethods.ValueCapsUsageMaxOffset) : usageMin;
                        int min = BitConverter.ToInt32(raw, at + NativeMethods.ValueCapsLogicalMinOffset);
                        int max = BitConverter.ToInt32(raw, at + NativeMethods.ValueCapsLogicalMaxOffset);
                        if (max <= min)
                        {
                            // A maximum with the sign bit set is read as negative: use the largest value of the field.
                            int bits = BitConverter.ToUInt16(raw, at + NativeMethods.ValueCapsBitSizeOffset);
                            min = 0;
                            max = bits > 0 && bits < 31 ? (1 << bits) - 1 : int.MaxValue;
                        }

                        if (page == DigitizerPage && InRange(ContactCountUsage, usageMin, usageMax))
                        {
                            hasContactCount = true;
                            contactCountCollection = collection;
                        }

                        if (!slots.TryGetValue(collection, out FingerSlot? slot))
                        {
                            slot = new FingerSlot(collection);
                            slots[collection] = slot;
                        }

                        if (page == GenericDesktopPage && InRange(XUsage, usageMin, usageMax))
                        {
                            slot.HasX = true;
                            slot.XMin = min;
                            slot.XMax = max;
                        }
                        else if (page == GenericDesktopPage && InRange(YUsage, usageMin, usageMax))
                        {
                            slot.HasY = true;
                            slot.YMin = min;
                            slot.YMax = max;
                        }
                        else if (page == DigitizerPage && InRange(ContactIdUsage, usageMin, usageMax))
                        {
                            slot.HasContactId = true;
                        }
                    }

                    var fingers = new List<FingerSlot>();
                    foreach (FingerSlot slot in slots.Values)
                    {
                        if (slot.HasX && slot.HasY)
                        {
                            fingers.Add(slot);
                        }
                    }

                    if (fingers.Count == 0)
                    {
                        return null;
                    }

                    device = new TouchDevice(preparsed, caps.InputReportByteLength, fingers.ToArray(), hasContactCount, contactCountCollection);
                    return device;
                }
                finally
                {
                    if (device is null)
                    {
                        Marshal.FreeHGlobal(preparsed);
                    }
                }
            }

            public void Dispose()
            {
                if (PreparsedData != IntPtr.Zero)
                {
                    Marshal.FreeHGlobal(PreparsedData);
                    PreparsedData = IntPtr.Zero;
                }
            }

            private static bool InRange(ushort usage, ushort min, ushort max)
            {
                return usage >= min && usage <= max;
            }
        }
    }
}
