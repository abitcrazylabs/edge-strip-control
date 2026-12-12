<h1><img src=".github/assets/icon.png" width="64" height="64" alt="" align="absmiddle"> EdgeStripControl for Corsair XENEON EDGE</h1>

**Unofficial · Portable · No installer · ~800 KB**

**English** | [繁體中文](README.zh-Hant.md) | [简体中文](README.zh-Hans.md) | [日本語](README.ja.md) | [한국어](README.ko.md)

A small system-tray app for Windows that controls the Corsair XENEON EDGE display without iCUE.
This is an independent community project. It is not made or endorsed by Corsair.

[![Latest release](https://img.shields.io/github/v/release/abitcrazylabs/edge-strip-control?include_prereleases&sort=semver)](https://github.com/abitcrazylabs/edge-strip-control/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-blue.svg)](LICENSE)
[![CI](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml/badge.svg)](https://github.com/abitcrazylabs/edge-strip-control/actions/workflows/ci.yml)
[![OpenSSF Best Practices](https://www.bestpractices.dev/projects/18061/badge)](https://www.bestpractices.dev/projects/18061)

- **Portable (green) software.** No installer, no administrator rights, no background service. Just two files, about 800 KB in total. To remove it, delete the folder and its settings (see [Remove](#download-and-run)).
- **Never connects to the internet.** No telemetry, no automatic updates.
- **Free and open source** (MIT). No account needed.

<p>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-display-dark.png">
    <img src=".github/assets/main-display-light.png" width="400" align="top" alt="Display">
  </picture>
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset=".github/assets/main-settings-dark.png">
    <img src=".github/assets/main-settings-light.png" width="400" align="top" alt="Settings">
  </picture>
</p>

## Compatibility

Works **only** with the Corsair XENEON EDGE (14.5" touch display, USB ID `1B1C:1D0D`). Other monitors and other Corsair products are not supported; the app ignores them.

## Features

- **Screen on/off** from the tray menu or the main window.
- **Brightness, contrast, backlight, and RGB color** with sliders.
- **Presets:** 8 built-in presets, up to 20 of your own, and "My initial values" (the values read from the display when it connects).
- **Touch gesture to turn the screen off** (optional). Default: five-finger swipe down on the XENEON EDGE. You can choose 3–5 fingers and the direction. Only the touch screen of the XENEON EDGE is used, and only the unit you touch is turned off.
- **Touch mapping check:** tells you when the XENEON EDGE touch input is mapped to another monitor, and opens the Windows touch calibration tool in one click.
- **Tray icon shows the status:** connected, screen off, connecting, not found, or error. It follows the light or dark taskbar.
- **Apply mode:** apply changes manually (default) or automatically after 1, 2, or 3 seconds.
- **Start with Windows** (optional, off by default).
- **Sleep and hibernate aware:** after the PC wakes up, the app reconnects and reads the current values. It never changes your display settings on its own.
- **Light, dark, or system theme**; small, medium, or large text; per-monitor DPI.
- **5 languages:** English, 繁體中文, 简体中文, 日本語, 한국어. Corrections to the translations are welcome. Please open an issue.

<!-- Screenshots will be added before the first release. -->

## Download and run

**Official downloads:** The only official source is the [Releases page](https://github.com/abitcrazylabs/edge-strip-control/releases) of this repository (`abitcrazylabs/edge-strip-control`). Copies from other websites, re-uploads, or modified versions (forks) are not made or checked by ABITCRAZY LABS and may contain malware. The authors are not responsible for any version obtained elsewhere. Always [verify the download](#verify-your-download) before running it.

1. Download `EdgeStripControl-<version>.zip` from [Releases](https://github.com/abitcrazylabs/edge-strip-control/releases).
2. Optional: [verify the download](#verify-your-download).
3. Extract the zip to a folder of your choice, for example `C:\Tools\EdgeStripControl`.
   Keep **both files** in the same folder:
   - `EdgeStripControl.exe`
   - `EdgeStripControl.exe.config` (needed for sharp text on high-DPI monitors; if it is missing, the app recreates it)
4. Run `EdgeStripControl.exe`. The app appears in the system tray. Left-click the icon to open the main window; right-click for the menu.

**Windows SmartScreen:** release candidates are not code signed yet, so Windows may show "Windows protected your PC". Click **More info**, then **Run anyway**. Code signing is planned for version 1.0.0.

**Update:** use **Check for updates** in the tray menu or About. It only opens the Releases page in your browser. Download the new zip and replace both files.

**Remove:** turn off **Start with Windows** in Settings, quit the app from the tray menu, then delete the app folder and `%APPDATA%\EdgeStripControl`.

## Requirements

- Windows 11 (tested). Windows 10 version 1903 or later should also work but hasn't been tested; please report any problems.
- Corsair XENEON EDGE connected by USB
- For **screen on/off:** the display connected by HDMI or USB-C (DisplayPort) with DDC/CI available. Without it, the other features still work.
- Nothing to install. .NET Framework 4.8 is part of Windows.

## Security and privacy

| | |
|---|---|
| **No network access** | The app contains no network code. Network APIs are banned at build time, so any use fails the build. "Check for updates" only opens the Releases page in your browser. |
| **No personal data** | Nothing is collected or sent. Serial numbers are never stored; only a local one-way hash is kept to tell units apart. |
| **Your data stays in one place** | Settings and the error log are in `%APPDATA%\EdgeStripControl\`. The error log is on by default, records only unexpected errors, keeps one day (up to 1,000 lines), and masks paths and serial numbers. |
| **Standard user rights** | No administrator rights. It does not write to `HKLM`. The only registry write is the **Start with Windows** entry under `HKCU`, and only when you turn it on or off. |
| **No third-party code at runtime** | Only .NET Framework and built-in Windows APIs. No plugins, no scripts, and no code loaded at runtime. |
| **Hardware safety** | Only an approved list of display commands is sent, with range checks. Firmware update and factory reset are never implemented. Values are read when the display connects or the PC wakes up; they are written only when you change something. |
| **Checked on every build** | Banned-API analyzer, .NET security analyzers (warnings as errors), vulnerable package check, and secret scanning. CodeQL code scanning runs on this repository. |

See [SECURITY.md](SECURITY.md) for how to report a vulnerability.

### Verify your download

Every release is built by GitHub Actions from this repository. The release page lists the **SHA-256** checksum and a **VirusTotal** report for the zip.

Check the SHA-256 in PowerShell:

```powershell
Get-FileHash .\EdgeStripControl-<version>.zip -Algorithm SHA256
```

Check the build provenance (proof that the zip was built by this repository's workflow) with the [GitHub CLI](https://cli.github.com/):

```powershell
gh attestation verify .\EdgeStripControl-<version>.zip --repo abitcrazylabs/edge-strip-control
```

## Code signing policy

From version 1.0.0, Windows releases will be signed through the SignPath Foundation open-source program (application in progress). Release candidates are not signed.
Once approved, signed releases use free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

- Committers and reviewers: [ABITCRAZY LABS (@abitcrazylabs)](https://github.com/abitcrazylabs)
- Approvers: [ABITCRAZY LABS (@abitcrazylabs)](https://github.com/abitcrazylabs)

Every signed release is built by GitHub Actions from this repository and approved by hand before signing.

**Privacy policy:** This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

## iCUE

EdgeStripControl covers basic display control, so you can use the XENEON EDGE without iCUE. Running it together with iCUE has not been tested. Two programs controlling the same display at the same time might interfere with each other. If EdgeStripControl can't access the display, it checks whether iCUE is running and suggests closing iCUE and retrying. It never closes iCUE itself.

## One XENEON EDGE at a time

The app is designed for more than one XENEON EDGE, but for now it controls **only one unit**. If more than one is connected, it controls the first one (#1) and tells you that the others are not controlled. Support for more units will be turned on after testing with a second unit.

## Troubleshooting

- **Tray icon shows "Not connected":** check the USB cable. The app connects automatically when the display is plugged in. If it shows "Device error", choose **Retry connection** in the tray menu.
- **Screen on/off is unavailable:** DDC/CI is not available over the current video connection. Make sure the video cable (HDMI, or USB-C with DisplayPort) is connected.
- **Touch goes to the wrong monitor:** open Settings and click **Adjust…** next to touch mapping.
- **Diagnostics for bug reports:** open **About** and press <kbd>Ctrl</kbd>+<kbd>Shift</kbd>+<kbd>`</kbd>. A read-only **Diagnostics** tab appears in the main window. It sends nothing; you can include what it shows in your issue.

## Support

EdgeStripControl is a free, open-source project maintained in spare time. It is provided "as is", without warranty of any kind (see the [MIT License](LICENSE)).

- Bug reports are welcome through [Issues](https://github.com/abitcrazylabs/edge-strip-control/issues). Fixes are made on a best-effort basis, with no guaranteed response time.
- Feature requests may be considered, but there is no commitment to implement them.
- No official or personal support is provided. Corsair does not support this app; please do not contact Corsair about it.
- Pull requests from outside contributors are not accepted. See [CONTRIBUTING.md](CONTRIBUTING.md).

## Release history

| Version | Highlights |
|---|---|
| 0.9.0 (RC1) | Initial release. |

See [CHANGELOG.md](CHANGELOG.md) for details.

## Acknowledgements

Thanks to these MIT-licensed projects for documenting how the XENEON EDGE communicates:

- [Corsair-Labs/XENEON-EDGE-Tuner-Console](https://github.com/Corsair-Labs/XENEON-EDGE-Tuner-Console)
- [lunetics/corsair-xeneon-edge-ctl](https://github.com/lunetics/corsair-xeneon-edge-ctl)

EdgeStripControl is written from scratch and contains no code from these projects.

## License

[MIT](LICENSE) © ABITCRAZY LABS

## Disclaimer

This is an unofficial community project. It is not affiliated with, endorsed by, or supported by Corsair.
CORSAIR, iCUE, and XENEON are trademarks of CORSAIR MEMORY, Inc. Use at your own risk. The authors are not responsible for any damage to your hardware, data, or system. This also applies to modified versions and copies distributed by others.
