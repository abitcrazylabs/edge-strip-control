using System;
using System.Threading.Tasks;
using EdgeStripControl.Core.Model;

namespace EdgeStripControl.Core.Abstractions
{
    /// <summary>Finds the XENEON EDGE control channel, its touch screen, and its monitor.</summary>
    internal interface IEdgeDeviceLocator
    {
        /// <summary>Looks for supported devices.</summary>
        /// <returns>A snapshot of what was found.</returns>
        DiscoveryResult Locate();
    }

    /// <summary>
    /// Outcome of one request/response exchange on the control channel.
    /// </summary>
    internal enum ExchangeStatus
    {
        /// <summary>A matching response was received.</summary>
        Ok = 0,

        /// <summary>No matching response arrived within the timeout.</summary>
        Timeout = 1,

        /// <summary>The request failed the allow-list or deny-list check and was not sent.</summary>
        Rejected = 2,

        /// <summary>An I/O error occurred; the device was probably removed.</summary>
        IoError = 3,

        /// <summary>The channel was closed.</summary>
        Closed = 4,
    }

    /// <summary>
    /// Result of one request/response exchange.
    /// </summary>
    internal sealed class ExchangeResult
    {
        private ExchangeResult(ExchangeStatus status, byte[]? response)
        {
            Status = status;
            Response = response;
        }

        /// <summary>Gets the exchange outcome.</summary>
        public ExchangeStatus Status { get; }

        /// <summary>
        /// Gets the matching response when <see cref="Status"/> is <see cref="ExchangeStatus.Ok"/>.
        /// </summary>
        public byte[]? Response { get; }

        /// <summary>
        /// Creates a successful result.
        /// </summary>
        /// <param name="response">The matching response report.</param>
        /// <returns>The result.</returns>
        public static ExchangeResult Success(byte[] response)
        {
            return new ExchangeResult(ExchangeStatus.Ok, response ?? throw new ArgumentNullException(nameof(response)));
        }

        /// <summary>Creates a failed result.</summary>
        /// <param name="status">The failure status (not <see cref="ExchangeStatus.Ok"/>).</param>
        /// <returns>The result.</returns>
        public static ExchangeResult Failure(ExchangeStatus status)
        {
            if (status == ExchangeStatus.Ok)
            {
                throw new ArgumentOutOfRangeException(nameof(status), status, "Use Success for a successful exchange.");
            }

            return new ExchangeResult(status, null);
        }
    }

    /// <summary>An open HID control channel.</summary>
    internal interface IEdgeControlChannel : IDisposable
    {
        /// <summary>
        /// Sends one request and waits for the response that echoes <paramref name="expectedCommand"/>.
        /// </summary>
        /// <param name="request">The full 64-byte report.</param>
        /// <param name="expectedCommand">The command byte the response must echo.</param>
        /// <param name="timeout">How long to wait for the response.</param>
        /// <returns>The exchange result.</returns>
        Task<ExchangeResult> ExchangeAsync(byte[] request, byte expectedCommand, TimeSpan timeout);
    }

    /// <summary>
    /// Opens control channels.
    /// </summary>
    internal interface IEdgeControlChannelOpener
    {
        /// <summary>Opens the control channel at <paramref name="devicePath"/>.</summary>
        /// <param name="devicePath">The device interface path from discovery.</param>
        /// <returns>The open channel, or <see langword="null"/> if it could not be opened.</returns>
        IEdgeControlChannel? TryOpen(string devicePath);
    }

    /// <summary>
    /// Event data for a HID device interface arrival or removal.
    /// </summary>
    internal sealed class DeviceInterfaceEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="DeviceInterfaceEventArgs"/> class.</summary>
        /// <param name="arrived"><see langword="true"/> for arrival; <see langword="false"/> for removal.</param>
        /// <param name="devicePath">The device interface path (memory only).</param>
        public DeviceInterfaceEventArgs(bool arrived, string devicePath)
        {
            Arrived = arrived;
            DevicePath = devicePath ?? string.Empty;
        }

        /// <summary>Gets a value indicating whether the device arrived (otherwise it was removed).</summary>
        public bool Arrived { get; }

        /// <summary>Gets the device interface path (memory only).</summary>
        public string DevicePath { get; }
    }

    /// <summary>System notifications.</summary>
    internal interface ISystemEvents : IDisposable
    {
        /// <summary>
        /// Raised when a HID device interface arrives or is removed.
        /// </summary>
        event EventHandler<DeviceInterfaceEventArgs>? HidInterfaceChanged;
    }
}
