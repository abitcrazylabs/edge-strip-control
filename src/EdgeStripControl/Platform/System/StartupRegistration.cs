using System;
using System.IO;
using System.Security;
using EdgeStripControl.Core.Abstractions;
using EdgeStripControl.Core.Model;
using Microsoft.Win32;

namespace EdgeStripControl.Platform.System
{
    /// <summary>
    /// Start with Windows: writes or deletes only the program's own value under
    /// HKCU\Software\Microsoft\Windows\CurrentVersion\Run, and reads whether the user turned it off in the Windows
    /// Startup apps list (HKCU StartupApproved).
    /// </summary>
    internal sealed class StartupRegistration : IStartupRegistration
    {
        /// <summary>Per-user programs started at sign-in.</summary>
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        /// <summary>
        /// Per-user Startup apps switches written by Windows (Settings &gt; Apps &gt; Startup, Task Manager).
        /// </summary>
        private const string ApprovedKey = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        /// <summary>The name of the program's value in both keys.</summary>
        private const string ValueName = "EdgeStripControl";

        private readonly string _executablePath;

        /// <summary>Initializes a new instance of the <see cref="StartupRegistration"/> class.</summary>
        /// <param name="executablePath">The full path of the running executable, from the composition root.</param>
        public StartupRegistration(string executablePath)
        {
            if (string.IsNullOrEmpty(executablePath) || !Path.IsPathRooted(executablePath))
            {
                throw new ArgumentException("The executable path must be a full path.", nameof(executablePath));
            }

            _executablePath = Path.GetFullPath(executablePath);
        }

        /// <inheritdoc />
        public StartupState Read()
        {
            try
            {
                string? command;
                using (RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKey, writable: false))
                {
                    command = run?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames) as string;
                }

                byte[]? approved;
                using (RegistryKey? key = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: false))
                {
                    approved = key?.GetValue(ValueName) as byte[];
                }

                return StartupCommand.Evaluate(command, _executablePath, approved);
            }
            catch (SecurityException)
            {
                return StartupState.Unknown;
            }
            catch (UnauthorizedAccessException)
            {
                return StartupState.Unknown;
            }
            catch (IOException)
            {
                return StartupState.Unknown;
            }
        }

        /// <inheritdoc />
        public bool SetEnabled(bool enabled)
        {
            try
            {
                if (enabled)
                {
                    using (RegistryKey run = Registry.CurrentUser.CreateSubKey(RunKey, writable: true))
                    {
                        run.SetValue(ValueName, StartupCommand.Build(_executablePath), RegistryValueKind.String);
                    }

                    // Turned off in Windows Startup apps: delete only the program's own entry, so Windows allows it again.
                    using (RegistryKey? approved = Registry.CurrentUser.OpenSubKey(ApprovedKey, writable: true))
                    {
                        if (approved is not null && StartupCommand.IsDisabledByWindows(approved.GetValue(ValueName) as byte[]))
                        {
                            approved.DeleteValue(ValueName, throwOnMissingValue: false);
                        }
                    }
                }
                else
                {
                    using (RegistryKey? run = Registry.CurrentUser.OpenSubKey(RunKey, writable: true))
                    {
                        run?.DeleteValue(ValueName, throwOnMissingValue: false);
                    }
                }

                return true;
            }
            catch (SecurityException)
            {
                return false;
            }
            catch (UnauthorizedAccessException)
            {
                return false;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
