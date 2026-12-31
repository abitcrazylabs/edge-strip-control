# Contributing

Thank you for your interest in EdgeStripControl.

## Reporting problems and ideas

- **Bugs and feature requests:** please open an [issue](https://github.com/abitcrazylabs/edge-strip-control/issues). Include the version (shown in **About**), your Windows version, and the steps to reproduce.
- **Security problems:** do not open a public issue. Follow [SECURITY.md](SECURITY.md).

## Pull requests

This project does not accept pull requests from outside contributors. Pull requests may be closed without review. If you want a change, please describe it in an issue instead.

You are free to fork the project under the [MIT License](LICENSE).

## How the project is developed

- Every change goes to `main` through a pull request. The CI build (including the self-check) and CodeQL code scanning must pass before merging.
- Commits and release tags are signed.
- The application never uses the network, adds no third-party runtime dependencies, and keeps code comments in English.

## Building and testing

- Build: `dotnet build EdgeStripControl.sln --configuration Release` (requires the .NET SDK in `global.json` on Windows). The build treats warnings as errors and runs the banned-API and security analyzers.
- Tests: the built-in self-check covers the protocol encoding, the allow and deny lists, touch gestures, the startup and resume rules, the color temperature conversion, and the window placement rule, without using hardware. CI runs it on every pull request with `EdgeStripControl.exe --self-check` (exit code 0 means all checks passed); it can also be run from the diagnostics mode in **About**. Each release is also tested by hand on real hardware.
- New or changed protocol, gesture, startup, or resume logic must add matching self-check cases.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
