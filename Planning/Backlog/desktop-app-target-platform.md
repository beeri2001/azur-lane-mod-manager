# The DesktopApp targets Android instead of the desktop

- **Status:** Done (2026-10-06): MAUI on Windows only, sharing the theme and services through `AzurLaneModManager.Ui`
- **Origin:** found 2026-09-29 while planning the importer tasks
- **Related:** [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md), [../importer.md](../importer.md),
  [../desktop-app.md](../desktop-app.md)

## What

`DesktopApp/AzurLaneModManager.DesktopApp` was still the empty MAUI template, and its only target framework was
`net10.0-android`. The DesktopApp is meant to run on the user's PC: it reads mod directories with the importer, shows
the import plan for review, and uploads through the Api's draft endpoints. So it needed a desktop target.

## Decisions (user, 2026-10-06)

- MAUI, so it shares XAML habits, `AzurLaneModManager.Mvvm` and the theme with the MobileApp.
- Windows only.
- Code both apps use goes into a shared MAUI library, `AzurLaneModManager.Ui`; the mod cards are not shared now,
  because the desktop's card has no install state (see [../desktop-app.md](../desktop-app.md)).

## What was done

- `AzurLaneModManager.Ui` (Android and Windows): `AppColors`, `Styles.xaml`, `ThemeService`, the navigation and dialog
  services and `MainThreadGuard`, moved out of the MobileApp (tested on MuMu).
- The DesktopApp targets `net10.0-windows10.0.19041.0`, unpackaged (`WindowsPackageType` `None`): the Android platform
  files are gone, `Platforms/Windows` has the WinUI application and its manifest, and the main page is a XAML
  placeholder that uses the shared styles and the saved theme. It starts and shows its window on Windows.
- Building the Windows target needs the `maui-windows` workload; the cloud sessions (Linux) cannot build it, like the
  MobileApp.
