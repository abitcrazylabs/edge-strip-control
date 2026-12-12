using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Core.Model
{
    /// <summary>What to do with a Windows power event.</summary>
    internal enum ResumeDecision
    {
        /// <summary>Nothing.</summary>
        None = 0,

        /// <summary>Start (or restart) the single wait before reading the device again.</summary>
        Schedule = 1,

        /// <summary>The computer is going to sleep again: cancel the wait that has not ended yet.</summary>
        Cancel = 2,
    }

    /// <summary>Decides when the device is read again after the computer woke up.</summary>
    internal sealed class ResumeTrigger
    {
        private bool _displayWasOff;
        private bool _pending;
        private bool _slept;

        /// <summary>
        /// Returns what to do for a power event and updates the state.
        /// </summary>
        /// <param name="powerEvent">The event.</param>
        /// <returns>The decision.</returns>
        public ResumeDecision OnEvent(SystemPowerEvent powerEvent)
        {
            switch (powerEvent)
            {
                case SystemPowerEvent.Suspending:
                case SystemPowerEvent.DisplayOff:
                    _displayWasOff = true;
                    _slept |= powerEvent == SystemPowerEvent.Suspending;
                    if (_pending)
                    {
                        _pending = false;
                        return ResumeDecision.Cancel;
                    }

                    return ResumeDecision.None;

                case SystemPowerEvent.ResumedAutomatic:
                case SystemPowerEvent.ResumedByUser:
                    _slept = true;
                    return Schedule();

                case SystemPowerEvent.DisplayOn:
                    // Only after the display was off (or while a wait runs, so the wait ends after the display is on).
                    return _displayWasOff || _pending ? Schedule() : ResumeDecision.None;

                default:
                    return ResumeDecision.None;
            }
        }

        /// <summary>Records that the wait ended and the device is being read again.</summary>
        /// <returns><see langword="true"/> if the computer really slept or hibernated since the last handling (connect again); <see langword="false"/> if only the display was off (read again).</returns>
        public bool Executed()
        {
            bool slept = _slept;
            _pending = false;
            _slept = false;
            return slept;
        }

        private ResumeDecision Schedule()
        {
            _displayWasOff = false;
            _pending = true;
            return ResumeDecision.Schedule;
        }
    }
}
