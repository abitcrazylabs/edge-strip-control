namespace EdgeStripControl.Core.Model
{
    /// <summary>
    /// Connection state of the XENEON EDGE control channel.
    /// </summary>
    internal enum DeviceState
    {
        /// <summary>No supported device is connected.</summary>
        NotFound = 0,

        /// <summary>The device was found and is being opened and read.</summary>
        Connecting = 1,

        /// <summary>The device is open and its values were read.</summary>
        Ready = 2,

        /// <summary>The device was found but cannot be used; see <see cref="DeviceError"/>.</summary>
        Error = 3,

        /// <summary>The device was removed or stopped responding; handles were released.</summary>
        Disconnected = 4,
    }

    /// <summary>Reason for the <see cref="DeviceState.Error"/> state.</summary>
    internal enum DeviceError
    {
        /// <summary>No error.</summary>
        None = 0,

        /// <summary>More than one supported device was found; only one is supported at a time.</summary>
        MultipleDevices = 1,

        /// <summary>The control channel could not be opened.</summary>
        OpenFailed = 2,

        /// <summary>The device did not answer within the timeout after all attempts.</summary>
        NoResponse = 3,

        /// <summary>The device answered with values that failed validation.</summary>
        InvalidResponse = 4,

        /// <summary>A request was rejected by the allow-list or deny-list (never sent).</summary>
        RequestRejected = 5,
    }
}
