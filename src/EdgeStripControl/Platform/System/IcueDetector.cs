using System;
using System.ComponentModel;
using System.Diagnostics;
using EdgeStripControl.Core.Abstractions;

namespace EdgeStripControl.Platform.System
{
    /// <summary>Looks for iCUE processes by name.</summary>
    internal sealed class IcueDetector : IIcueDetector
    {
        /// <summary>
        /// Process names (without ".exe") of iCUE and its device plug-in host, which may hold the device.
        /// </summary>
        private static readonly string[] ProcessNames =
        {
            "iCUE",
            "iCUEDevicePluginHost",
        };

        /// <inheritdoc />
        public bool IsRunning()
        {
            foreach (string name in ProcessNames)
            {
                Process[] processes;
                try
                {
                    processes = Process.GetProcessesByName(name);
                }
                catch (InvalidOperationException)
                {
                    continue;
                }
                catch (Win32Exception)
                {
                    continue;
                }

                bool found = processes.Length > 0;
                foreach (Process process in processes)
                {
                    process.Dispose();
                }

                if (found)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
