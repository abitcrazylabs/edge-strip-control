using System;
using System.Collections.Generic;

namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// How a related device (touch screen or monitor) was paired with the control channel.
    /// </summary>
    internal enum PairingMethod
    {
        /// <summary>No matching device was found.</summary>
        None = 0,

        /// <summary>Same Windows container ID (same physical device).</summary>
        ContainerId = 1,

        /// <summary>Connected below the same USB hub as the control channel.</summary>
        UsbHub = 2,

        /// <summary>
        /// Fallback when no active monitor reports the XENEON EDGE EDID model: the only monitor without
        /// valid EDID IDs that has the panel's native resolution (2560×720 in either orientation).
        /// </summary>
        NativeResolution = 3,

        /// <summary>The only active monitor with the XENEON EDGE EDID model IDs.</summary>
        EdidModel = 4,

        /// <summary>
        /// More than one monitor has the EDID model IDs; the one whose VCP 0x10/0x12 readings equal the unit's
        /// backlight and contrast was chosen.
        /// </summary>
        ValueMatch = 5,
    }

    /// <summary>The control channel interface that was found.</summary>
    internal sealed class ControlChannelInfo
    {
        /// <summary>Initializes a new instance of the <see cref="ControlChannelInfo"/> class.</summary>
        /// <param name="devicePath">The device interface path used to open the channel.</param>
        /// <param name="productId">The USB product ID.</param>
        /// <param name="usagePage">The HID usage page.</param>
        /// <param name="usage">The HID usage.</param>
        /// <param name="inputReportLength">The input report length in bytes.</param>
        /// <param name="outputReportLength">The output report length in bytes.</param>
        /// <param name="identitySource">Text that identifies this unit: its HID serial number, or its device path if it reports none.</param>
        /// <param name="hasSerialNumber">Whether <paramref name="identitySource"/> is based on a serial number.</param>
        /// <param name="touch">The touch screen of this unit.</param>
        public ControlChannelInfo(string devicePath, ushort productId, ushort usagePage, ushort usage, int inputReportLength, int outputReportLength, string identitySource, bool hasSerialNumber, TouchPairing touch)
        {
            Touch = touch ?? throw new ArgumentNullException(nameof(touch));
            DevicePath = devicePath ?? throw new ArgumentNullException(nameof(devicePath));
            IdentitySource = identitySource ?? throw new ArgumentNullException(nameof(identitySource));
            HasSerialNumber = hasSerialNumber;
            ProductId = productId;
            UsagePage = usagePage;
            Usage = usage;
            InputReportLength = inputReportLength;
            OutputReportLength = outputReportLength;
        }

        /// <summary>Gets the device interface path (memory only; may contain a unit-specific part).</summary>
        public string DevicePath { get; }

        /// <summary>Gets the text that identifies this unit (serial number or device path).</summary>
        public string IdentitySource { get; }

        /// <summary>Gets a value indicating whether the unit reported a HID serial number.</summary>
        public bool HasSerialNumber { get; }

        /// <summary>Gets the USB product ID.</summary>
        public ushort ProductId { get; }

        /// <summary>Gets the HID usage page.</summary>
        public ushort UsagePage { get; }

        /// <summary>Gets the HID usage.</summary>
        public ushort Usage { get; }

        /// <summary>Gets the input report length in bytes, including the report ID.</summary>
        public int InputReportLength { get; }

        /// <summary>Gets the output report length in bytes, including the report ID.</summary>
        public int OutputReportLength { get; }

        /// <summary>Gets the touch screen that belongs to this unit.</summary>
        public TouchPairing Touch { get; private set; }

        /// <summary>
        /// Replaces the touch screen pairing after the touch screens were looked up again without reconnecting the
        /// unit.
        /// </summary>
        /// <param name="touch">The new pairing result.</param>
        public void UpdateTouch(TouchPairing touch)
        {
            Touch = touch ?? throw new ArgumentNullException(nameof(touch));
        }
    }

    /// <summary>
    /// Result of looking for the touch screen that belongs to the control channel.
    /// </summary>
    internal sealed class TouchPairing
    {
        /// <summary>Initializes a new instance of the <see cref="TouchPairing"/> class.</summary>
        /// <param name="touchScreensFound">Number of touch screens in the system.</param>
        /// <param name="method">How the matching touch screen was found.</param>
        /// <param name="devicePath">The matching touch screen path (memory only), or <see langword="null"/>.</param>
        /// <param name="vendorId">The matching touch screen vendor ID (information only).</param>
        /// <param name="productId">The matching touch screen product ID (information only).</param>
        /// <param name="anySameContainer">Whether any touch screen shares the control channel's container ID.</param>
        /// <param name="anySameHub">Whether any touch screen is below the same USB hub.</param>
        public TouchPairing(int touchScreensFound, PairingMethod method, string? devicePath, ushort vendorId, ushort productId, bool anySameContainer, bool anySameHub)
        {
            TouchScreensFound = touchScreensFound;
            Method = method;
            DevicePath = devicePath;
            VendorId = vendorId;
            ProductId = productId;
            AnySameContainer = anySameContainer;
            AnySameHub = anySameHub;
        }

        /// <summary>Gets a result for when no lookup was done.</summary>
        public static TouchPairing NotSearched { get; } = new TouchPairing(0, PairingMethod.None, null, 0, 0, false, false);

        /// <summary>Gets the number of touch screens in the system.</summary>
        public int TouchScreensFound { get; }

        /// <summary>Gets how the matching touch screen was found.</summary>
        public PairingMethod Method { get; }

        /// <summary>Gets the matching touch screen path (memory only), or <see langword="null"/>.</summary>
        public string? DevicePath { get; }

        /// <summary>Gets the matching touch screen vendor ID (information only, never used for matching).</summary>
        public ushort VendorId { get; }

        /// <summary>Gets the matching touch screen product ID (information only, never used for matching).</summary>
        public ushort ProductId { get; }

        /// <summary>Gets a value indicating whether any touch screen shares the control channel's container ID.</summary>
        public bool AnySameContainer { get; }

        /// <summary>Gets a value indicating whether any touch screen is below the same USB hub.</summary>
        public bool AnySameHub { get; }
    }

    /// <summary>An active monitor as reported by Windows display configuration.</summary>
    internal sealed class MonitorInfo
    {
        /// <summary>Initializes a new instance of the <see cref="MonitorInfo"/> class.</summary>
        /// <param name="gdiName">The GDI device name, for example \\.\DISPLAY2.</param>
        /// <param name="friendlyName">The monitor name from EDID.</param>
        /// <param name="edidIdsValid">Whether the EDID manufacturer and product IDs are valid.</param>
        /// <param name="edidManufacturer">The three-letter EDID manufacturer code.</param>
        /// <param name="edidProductCode">The EDID product code.</param>
        /// <param name="width">The current width in pixels.</param>
        /// <param name="height">The current height in pixels.</param>
        /// <param name="sameContainer">Whether the monitor shares the control channel's container ID.</param>
        /// <param name="devicePath">The monitor's device interface path (memory only), or <see langword="null"/>.</param>
        /// <param name="rotation">How Windows rotates the picture on the monitor.</param>
        public MonitorInfo(string gdiName, string friendlyName, bool edidIdsValid, string edidManufacturer, ushort edidProductCode, int width, int height, bool sameContainer, string? devicePath, DisplayRotation rotation)
        {
            GdiName = gdiName ?? string.Empty;
            FriendlyName = friendlyName ?? string.Empty;
            EdidIdsValid = edidIdsValid;
            EdidManufacturer = edidManufacturer ?? string.Empty;
            EdidProductCode = edidProductCode;
            Width = width;
            Height = height;
            SameContainer = sameContainer;
            DevicePath = string.IsNullOrEmpty(devicePath) ? null : devicePath;
            Rotation = rotation;
        }

        /// <summary>Gets the GDI device name.</summary>
        public string GdiName { get; }

        /// <summary>Gets the monitor name from EDID.</summary>
        public string FriendlyName { get; }

        /// <summary>Gets a value indicating whether the EDID IDs are valid.</summary>
        public bool EdidIdsValid { get; }

        /// <summary>Gets the three-letter EDID manufacturer code.</summary>
        public string EdidManufacturer { get; }

        /// <summary>Gets the EDID product code.</summary>
        public ushort EdidProductCode { get; }

        /// <summary>Gets the current width in pixels.</summary>
        public int Width { get; }

        /// <summary>Gets the current height in pixels.</summary>
        public int Height { get; }

        /// <summary>Gets a value indicating whether the monitor shares the control channel's container ID.</summary>
        public bool SameContainer { get; }

        /// <summary>Gets the monitor's device interface path, or <see langword="null"/>.</summary>
        public string? DevicePath { get; }

        /// <summary>Gets how Windows rotates the picture on the monitor.</summary>
        public DisplayRotation Rotation { get; }
    }

    /// <summary>Result of looking for the XENEON EDGE and its related devices.</summary>
    internal sealed class DiscoveryResult
    {
        /// <summary>Initializes a new instance of the <see cref="DiscoveryResult"/> class.</summary>
        /// <param name="controlChannels">Control channels that passed every identification check.</param>
        /// <param name="rejectedCandidates">Interfaces with a supported VID/PID that failed the usage or length checks.</param>
        /// <param name="touchScreensFound">Number of touch screens in the system.</param>
        /// <param name="monitors">All active monitors.</param>
        /// <param name="monitorMethod">How the EDGE monitor was identified.</param>
        /// <param name="monitorIndex">Index of the EDGE monitor in <paramref name="monitors"/>, or -1.</param>
        public DiscoveryResult(
            IReadOnlyList<ControlChannelInfo> controlChannels,
            int rejectedCandidates,
            int touchScreensFound,
            IReadOnlyList<MonitorInfo> monitors,
            PairingMethod monitorMethod,
            int monitorIndex)
        {
            ControlChannels = controlChannels ?? throw new ArgumentNullException(nameof(controlChannels));
            RejectedCandidates = rejectedCandidates;
            TouchScreensFound = touchScreensFound;
            Monitors = monitors ?? throw new ArgumentNullException(nameof(monitors));
            MonitorMethod = monitorMethod;
            MonitorIndex = monitorIndex;
        }

        /// <summary>Gets the control channels that passed every identification check.</summary>
        public IReadOnlyList<ControlChannelInfo> ControlChannels { get; }

        /// <summary>Gets the number of interfaces with a supported VID/PID that failed the usage or length checks.</summary>
        public int RejectedCandidates { get; }

        /// <summary>
        /// Gets the number of touch screens in the system (each unit's pairing:
        /// <see cref="ControlChannelInfo.Touch"/>).
        /// </summary>
        public int TouchScreensFound { get; }

        /// <summary>Gets all active monitors.</summary>
        public IReadOnlyList<MonitorInfo> Monitors { get; }

        /// <summary>Gets how the EDGE monitor was identified.</summary>
        public PairingMethod MonitorMethod { get; }

        /// <summary>
        /// Gets the index of the EDGE monitor in <see cref="Monitors"/>, or -1 when not identified.
        /// </summary>
        public int MonitorIndex { get; }
    }
}
