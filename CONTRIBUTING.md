# Contributing

Thank you for your interest in EdgeStripControl.

## Reporting problems and ideas

- **Bugs and feature requests:** please open an [issue](https://github.com/abitcrazylabs/edge-strip-control/issues). Include the version (shown in **About**), your Windows version, and the steps to reproduce.
- **Security problems:** do not open a public issue. Follow [SECURITY.md](SECURITY.md).

## Pull requests

This project does not accept pull requests from outside contributors. Pull requests may be closed without review. If you want a change, please describe it in an issue instead.

You are free to fork the project under the [MIT License](LICENSE).

## How the project is developed

- Every change goes to `main` through a pull request. The CI build and CodeQL code scanning must pass before merging.
- Commits and release tags are signed.
- The application never uses the network, adds no third-party runtime dependencies, and keeps code comments in English.

## Building and testing

- Build: `dotnet build EdgeStripControl.sln --configuration Release` (requires the .NET SDK in `global.json` on Windows). The build treats warnings as errors and runs the banned-API and security analyzers.
- Tests: each release is tested by hand on real hardware. The built-in self-check (97 checks of the protocol and rules, no hardware needed) runs from the diagnostics mode in **About**.

## License

By contributing, you agree that your contributions are licensed under the [MIT License](LICENSE).
