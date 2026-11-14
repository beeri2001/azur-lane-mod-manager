# Move to .NET 11

- **Status:** Open
- **Origin:** user, 2026-11-14
- **Related:** [flaky-catalog-concurrency-test.md](flaky-catalog-concurrency-test.md)

## What

The solution targets .NET 10: plain `net10.0` for the shared projects and the Api, `net10.0-android` for the Android app,
`net10.0-windows10.0.19041.0` for the desktop app, and `net10.0-windows` for the tray.
Move it to .NET 11, with the packages that go with it (MAUI, EF Core and `Microsoft.Data.Sqlite`, ASP.NET Core).

## Open

- Check that .NET 11 and its MAUI workload are released and supported by Visual Studio on this PC.
- .NET 10 is a long-term support release; .NET 11 is a standard-term release with a shorter support window: decide whether to move now or stay on .NET 10.
- Check what the MAUI and Android parts need: the Android SDK and JDK versions, the Android target, and the Windows SDK version in the desktop app's target.
- Generate no new EF Core migrations for the move itself; check the existing ones still apply.
- Build with zero warnings and run all tests (`Scripts/validate-commit.ps1`), then test both apps on MuMu and the PC.
