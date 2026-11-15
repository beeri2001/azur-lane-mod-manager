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

## Found in a first try (2026-11-14)

The desktop app and the projects it uses built on .NET 11.0.100 with MAUI 11.0.10 (Visual Studio 2026 18.12 brings the
release workloads; 18.10 had preview ones). What the move needs:

- AppStorage's `Microsoft.Extensions.Configuration.Abstractions` reference goes: .NET 11 includes it, and NuGet's
  NU1510 fails the build.
- CsWinRT1032 fails the build where a collection expression is given to an `IReadOnlyList<T>` in the `Ui` project
  (`ThirdPartyCredits`, `AppPalette`, `ChipFilter`, `ThemeChoices`): give those a concrete type.
- On Windows, MAUI 11 shows a CollectionView with a new handler (`CollectionViewHandler2`, on WinUI's `ItemsView`).
  The library's grid of cards broke with it: the first card took the full width. Registering the old handler
  (`Microsoft.Maui.Controls.Handlers.Items.CollectionViewHandler`) brought the grid back; decide between that, for as
  long as MAUI ships it, and making the grid work with the new handler.
- The desktop app's sections still slide in again when the user comes back to one after a page change in it: MAUI 11
  does not change that ([desktop-section-slides-in-again.md](desktop-section-slides-in-again.md)).
