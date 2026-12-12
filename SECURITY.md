# Security Policy

## Supported versions

Only the latest release receives security fixes.

| Version | Supported |
|---|---|
| Latest release | Yes |
| Latest release candidate (RC) | Best effort |
| Older versions | No |

Only files downloaded from the [Releases page](https://github.com/abitcrazylabs/edge-strip-control/releases) of this repository are supported. Copies from other websites and modified versions (forks) are not covered; report problems with those to whoever distributed them.

## Reporting a vulnerability

Please **do not** open a public issue for security problems.

Report privately through GitHub:

1. Go to the repository's **Security** tab.
2. Click **Report a vulnerability**.
3. Describe the issue, the affected version, and the steps to reproduce.

Only the maintainer can see private reports. This project is maintained in spare time; the maintainer will try to respond within 14 days, but cannot guarantee it.
Please allow time for a fix before any public disclosure.

## Security design

- **No network access.** The application contains no network code, and network APIs are banned at build time. It has no telemetry and never downloads or installs anything. **Check for updates** only opens this project's Releases page in your browser.
- **Standard user rights.** It does not request administrator rights and does not write to `HKLM`. The only registry write is the **Start with Windows** entry under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`, made only when you turn the option on or off.
- **No external code.** It does not load plugins, scripts, or other code at runtime. It starts other programs only when you click a button: your browser for the Releases or project page, File Explorer for the settings folder, and the Windows touch calibration tool (`MultiDigiMon.exe`). All targets are fixed in the code.
- **Limited file writes.** Settings and the error log are written only to `%APPDATA%\EdgeStripControl\`. The only other file it may create is `EdgeStripControl.exe.config` next to the executable, and only when that file is missing.
- **Privacy.** No personal data is collected or sent. Serial numbers are never stored; only a local HMAC-SHA256 hash is kept to tell units apart. The error log masks paths and serial numbers.
- **Hardware safety.** It sends only an approved list of display commands with range checks. Firmware update and factory reset are never implemented.
- **No third-party runtime dependencies.** It uses only .NET Framework and built-in Windows APIs.

## Build and release

- Every build runs a banned-API analyzer and the .NET security analyzers with warnings treated as errors.
- Continuous integration checks for vulnerable packages and scans for secrets. CodeQL code scanning runs on this repository.
- Releases are built by GitHub Actions from this repository. Each release lists the SHA-256 checksum and includes a build provenance attestation.

## Verifying downloads

Check the SHA-256 in PowerShell and compare it with the value on the release page:

```powershell
Get-FileHash .\EdgeStripControl-<version>.zip -Algorithm SHA256
```

Check the build provenance with the [GitHub CLI](https://cli.github.com/):

```powershell
gh attestation verify .\EdgeStripControl-<version>.zip --repo abitcrazylabs/edge-strip-control
```
