using System;
using System.Drawing;
using System.IO;

namespace EdgeStripControl.UI.Resources
{
    /// <summary>
    /// The icons embedded in the executable: the application icon, readable on light and dark backgrounds, and
    /// one-color tray icons for each <see cref="TrayIconState"/>, in a dark version for light taskbars and a white
    /// version for dark taskbars.
    /// </summary>
    internal static class AppIcons
    {
        private const string ResourcePrefix = "EdgeStripControl.Icons.";
        private const string ImagePrefix = "EdgeStripControl.Images.";

        /// <summary>
        /// Loads the studio logo (ABITCRAZY LABS) for a theme: dark strokes for the light theme, light strokes for
        /// the dark theme, on a transparent background.
        /// </summary>
        /// <param name="darkTheme">Whether the dark theme is in use.</param>
        /// <returns>The logo.</returns>
        public static Bitmap StudioLogo(bool darkTheme)
        {
            string name = darkTheme ? "StudioLogoDark.png" : "StudioLogoLight.png";
            using (Stream? stream = typeof(AppIcons).Assembly.GetManifestResourceStream(ImagePrefix + name))
            {
                if (stream is null)
                {
                    throw new InvalidOperationException("The embedded image " + name + " is missing.");
                }

                // A bitmap keeps reading its stream; copy it so the stream can be closed.
                using (var image = Image.FromStream(stream))
                {
                    return new Bitmap(image);
                }
            }
        }

        /// <summary>Loads the application icon in the size closest to <paramref name="size"/>.</summary>
        /// <param name="size">The wanted size in pixels.</param>
        /// <returns>The icon.</returns>
        public static Icon App(Size size)
        {
            return Load("App.ico", size);
        }

        /// <summary>Loads the tray icon for a state and the taskbar color.</summary>
        /// <param name="state">The state to show.</param>
        /// <param name="darkTaskbar">Whether the taskbar is dark (a white icon is used) or light (a dark icon).</param>
        /// <param name="size">The wanted size in pixels.</param>
        /// <returns>The icon.</returns>
        public static Icon Tray(TrayIconState state, bool darkTaskbar, Size size)
        {
            string name = state switch
            {
                TrayIconState.ScreenOff => "TrayScreenOff",
                TrayIconState.Connecting => "TrayConnecting",
                TrayIconState.NotFound => "TrayNotFound",
                TrayIconState.Error => "TrayError",
                TrayIconState.NoDisplay => "TrayNoDisplay",
                _ => "TrayConnected",
            };

            return Load(name + (darkTaskbar ? "Dark.ico" : "Light.ico"), size);
        }

        private static Icon Load(string name, Size size)
        {
            using (Stream? stream = typeof(AppIcons).Assembly.GetManifestResourceStream(ResourcePrefix + name))
            {
                if (stream is null)
                {
                    throw new InvalidOperationException("The embedded icon " + name + " is missing.");
                }

                return new Icon(stream, size);
            }
        }
    }
}
