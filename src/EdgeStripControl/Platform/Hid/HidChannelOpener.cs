using System;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Platform.Hid
{
    /// <summary>Opens <see cref="HidControlChannel"/> instances.</summary>
    internal sealed class HidChannelOpener : IEdgeControlChannelOpener
    {
        private readonly IDiagnosticsSink _diagnostics;

        /// <summary>Initializes a new instance of the <see cref="HidChannelOpener"/> class.</summary>
        /// <param name="diagnostics">Receives packet events from opened channels.</param>
        public HidChannelOpener(IDiagnosticsSink diagnostics)
        {
            _diagnostics = diagnostics ?? throw new ArgumentNullException(nameof(diagnostics));
        }

        /// <inheritdoc />
        public IEdgeControlChannel? TryOpen(string devicePath)
        {
            return HidControlChannel.TryOpen(devicePath, _diagnostics);
        }
    }
}
