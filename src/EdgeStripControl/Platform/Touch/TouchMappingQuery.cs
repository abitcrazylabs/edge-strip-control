using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Security;
using EdgeStripControl.Core.Abstractions;
using Microsoft.Win32;

namespace EdgeStripControl.Platform.Touch
{
    /// <summary>Reads the Windows touch-to-monitor mapping records.</summary>
    internal sealed class TouchMappingQuery : ITouchMappingQuery
    {
        /// <summary>The touch mapping key, written by the Windows touch mapping tool.</summary>
        private const string DigimonKey = @"SOFTWARE\Microsoft\Wisp\Pen\Digimon";

        /// <summary>Most records read; a guard against an unexpectedly large key.</summary>
        private const int MaxRecords = 64;

        /// <inheritdoc />
        [SuppressMessage(
            "ApiDesign",
            "RS0030:Do not use banned APIs",
            Justification = "Approved exception: read-only query of the single touch mapping key HKLM\\SOFTWARE\\Microsoft\\Wisp\\Pen\\Digimon.")]
        public IReadOnlyList<KeyValuePair<string, string>> ReadRecords()
        {
            var records = new List<KeyValuePair<string, string>>();
            try
            {
                using (RegistryKey? key = Registry.LocalMachine.OpenSubKey(DigimonKey, writable: false))
                {
                    if (key is null)
                    {
                        return records;
                    }

                    foreach (string name in key.GetValueNames())
                    {
                        if (records.Count >= MaxRecords)
                        {
                            break;
                        }

                        // Each record is a string value; anything else is not a mapping record.
                        if (key.GetValueKind(name) == RegistryValueKind.String && key.GetValue(name) is string data)
                        {
                            records.Add(new KeyValuePair<string, string>(name, data));
                        }
                    }
                }
            }
            catch (SecurityException)
            {
                records.Clear();
            }
            catch (UnauthorizedAccessException)
            {
                records.Clear();
            }
            catch (IOException)
            {
                // A value was removed while reading.
                records.Clear();
            }

            return records;
        }
    }
}
