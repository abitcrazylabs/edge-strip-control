using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Protocol;
using EdgeStripControl.Platform.Native;
using Microsoft.Win32.SafeHandles;

namespace EdgeStripControl.Platform.Hid
{
    /// <summary>The XENEON EDGE HID control channel, opened with Windows' built-in HID driver (no libusb).</summary>
    internal sealed class HidControlChannel : IEdgeControlChannel
    {
        /// <summary>How long to wait for a cancelled read to finish before treating the channel as broken.</summary>
        private static readonly TimeSpan CancelGracePeriod = TimeSpan.FromSeconds(1);

        private readonly SafeFileHandle _handle;
        private readonly FileStream _stream;
        private readonly IDiagnosticsSink _diagnostics;
        private bool _busy;
        private bool _disposed;

        private HidControlChannel(SafeFileHandle handle, IDiagnosticsSink diagnostics)
        {
            _handle = handle;
            _diagnostics = diagnostics;

            // Buffer size 1 disables FileStream buffering: every read and write is exactly one report.
            _stream = new FileStream(handle, FileAccess.ReadWrite, bufferSize: 1, isAsync: true);
        }

        /// <summary>Opens the control channel for reading and writing reports.</summary>
        /// <param name="devicePath">The HID interface path from discovery.</param>
        /// <param name="diagnostics">Receives packet events.</param>
        /// <returns>The open channel, or <see langword="null"/> if the device cannot be opened.</returns>
        public static HidControlChannel? TryOpen(string devicePath, IDiagnosticsSink diagnostics)
        {
            if (string.IsNullOrEmpty(devicePath))
            {
                return null;
            }

            SafeFileHandle handle = NativeMethods.CreateFile(
                devicePath,
                NativeMethods.GenericRead | NativeMethods.GenericWrite,
                NativeMethods.FileShareRead | NativeMethods.FileShareWrite,
                IntPtr.Zero,
                NativeMethods.OpenExisting,
                NativeMethods.FileFlagOverlapped,
                IntPtr.Zero);
            if (handle.IsInvalid)
            {
                handle.Dispose();
                return null;
            }

            try
            {
                return new HidControlChannel(handle, diagnostics ?? throw new ArgumentNullException(nameof(diagnostics)));
            }
            catch (Exception ex) when (ex is IOException || ex is ArgumentException || ex is UnauthorizedAccessException)
            {
                handle.Dispose();
                return null;
            }
        }

        /// <inheritdoc />
        public async Task<ExchangeResult> ExchangeAsync(byte[] request, byte expectedCommand, TimeSpan timeout)
        {
            if (_disposed)
            {
                return ExchangeResult.Failure(ExchangeStatus.Closed);
            }

            if (_busy)
            {
                throw new InvalidOperationException("Only one exchange may run at a time.");
            }

            // Second, independent allow-list check right before the write (the caller checks first).
            RequestCheckResult check = HidRequests.Check(request);
            if (check != RequestCheckResult.Allowed)
            {
                _diagnostics.Record(DiagnosticKind.RequestRejected, check.ToString());
                return ExchangeResult.Failure(ExchangeStatus.Rejected);
            }

            _busy = true;
            try
            {
                // Drop reports that arrived earlier so they cannot be taken as this request's answer.
                NativeMethods.HidD_FlushQueue(_handle);

                Record(DiagnosticKind.PacketSent, request);
                await _stream.WriteAsync(request, 0, request.Length).ConfigureAwait(true);

                Stopwatch elapsed = Stopwatch.StartNew();
                while (true)
                {
                    TimeSpan remaining = timeout - elapsed.Elapsed;
                    if (remaining <= TimeSpan.Zero)
                    {
                        return ExchangeResult.Failure(ExchangeStatus.Timeout);
                    }

                    var buffer = new byte[EdgeProtocol.ReportLength];
                    Task<int> read = _stream.ReadAsync(buffer, 0, buffer.Length);
                    Task finished;
                    using (var timer = new CancellationTokenSource())
                    {
                        finished = await Task.WhenAny(read, Task.Delay(remaining, timer.Token)).ConfigureAwait(true);

                        // Stop the timeout timer as soon as the answer is there (it would otherwise run on
                        // until the timeout). A cancelled delay task raises no unobserved exception.
                        timer.Cancel();
                    }

                    if (finished != read)
                    {
                        return await CancelPendingReadAsync(read).ConfigureAwait(true);
                    }

                    int count = await read.ConfigureAwait(true);
                    if (count != buffer.Length)
                    {
                        _diagnostics.Record(DiagnosticKind.IoError, "ShortRead");
                        return ExchangeResult.Failure(ExchangeStatus.IoError);
                    }

                    if (HidResponses.IsResponseTo(buffer, expectedCommand))
                    {
                        Record(DiagnosticKind.PacketReceived, buffer);
                        return ExchangeResult.Success(buffer);
                    }

                    Record(DiagnosticKind.PacketSkipped, buffer);
                }
            }
            catch (IOException ex)
            {
                _diagnostics.Record(DiagnosticKind.IoError, ex.GetType().Name);
                return ExchangeResult.Failure(ExchangeStatus.IoError);
            }
            catch (OperationCanceledException ex)
            {
                _diagnostics.Record(DiagnosticKind.IoError, ex.GetType().Name);
                return ExchangeResult.Failure(ExchangeStatus.IoError);
            }
            catch (ObjectDisposedException)
            {
                return ExchangeResult.Failure(ExchangeStatus.Closed);
            }
            finally
            {
                _busy = false;
            }
        }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            // Closing the handle also aborts any pending read.
            _stream.Dispose();
            _handle.Dispose();
        }

        private async Task<ExchangeResult> CancelPendingReadAsync(Task<int> read)
        {
            NativeMethods.CancelIoEx(_handle, IntPtr.Zero);
            Task finished = await Task.WhenAny(read, Task.Delay(CancelGracePeriod)).ConfigureAwait(true);
            if (finished != read)
            {
                // The read could not be cancelled; the caller must close the channel.
                _diagnostics.Record(DiagnosticKind.IoError, "CancelFailed");
                return ExchangeResult.Failure(ExchangeStatus.IoError);
            }

            // Observe the outcome of the cancelled read so that no exception is left unobserved.
            if (read.IsFaulted)
            {
                _ = read.Exception;
            }

            return ExchangeResult.Failure(ExchangeStatus.Timeout);
        }

        private void Record(DiagnosticKind kind, byte[] report)
        {
            if (_diagnostics.IsEnabled)
            {
                _diagnostics.Record(kind, DevicePaths.ToHex(report));
            }
        }
    }
}
