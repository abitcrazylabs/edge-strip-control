using System;
using System.Collections.Generic;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Diagnostics
{
    /// <summary>In-memory ring buffer of diagnostic events.</summary>
    internal sealed class DiagnosticsLog : IDiagnosticsSink
    {
        /// <summary>Maximum number of kept events; the oldest are dropped first.</summary>
        public const int Capacity = 200;

        private readonly Queue<DiagnosticEntry> _entries = new Queue<DiagnosticEntry>(Capacity);
        private bool _enabled;

        /// <summary>
        /// Raised on the UI thread after an event was recorded.
        /// </summary>
        public event EventHandler<DiagnosticEntryEventArgs>? EntryAdded;

        /// <inheritdoc />
        public bool IsEnabled => _enabled;

        /// <summary>
        /// Starts recording.
        /// </summary>
        public void Enable()
        {
            _enabled = true;
        }

        /// <summary>
        /// Stops recording and discards all kept events.
        /// </summary>
        public void DisableAndClear()
        {
            _enabled = false;
            _entries.Clear();
        }

        /// <summary>
        /// Returns a copy of the kept events, oldest first.
        /// </summary>
        /// <returns>The events.</returns>
        public DiagnosticEntry[] Snapshot()
        {
            return _entries.ToArray();
        }

        /// <inheritdoc />
        public void Record(DiagnosticKind kind, string? detail)
        {
            if (!_enabled)
            {
                return;
            }

            if (_entries.Count >= Capacity)
            {
                _entries.Dequeue();
            }

            var entry = new DiagnosticEntry(DateTime.Now, kind, detail);
            _entries.Enqueue(entry);
            EntryAdded?.Invoke(this, new DiagnosticEntryEventArgs(entry));
        }
    }

    /// <summary>Event data for <see cref="DiagnosticsLog.EntryAdded"/>.</summary>
    internal sealed class DiagnosticEntryEventArgs : EventArgs
    {
        /// <summary>Initializes a new instance of the <see cref="DiagnosticEntryEventArgs"/> class.</summary>
        /// <param name="entry">The recorded event.</param>
        public DiagnosticEntryEventArgs(DiagnosticEntry entry)
        {
            Entry = entry ?? throw new ArgumentNullException(nameof(entry));
        }

        /// <summary>Gets the recorded event.</summary>
        public DiagnosticEntry Entry { get; }
    }
}
