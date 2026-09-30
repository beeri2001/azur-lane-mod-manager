# The DesktopApp targets Android instead of the desktop

- **Status:** To do, before the DesktopApp's first real screen (the import review)
- **Origin:** found 2026-09-29 while planning the importer tasks
- **Related:** [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md), [../importer.md](../importer.md),
  [../desktop-app.md](../desktop-app.md)

## What

`DesktopApp/AzurLaneModManager.DesktopApp` is still the empty MAUI template, and its only target framework is
`net10.0-android`. The DesktopApp is meant to run on the user's PC: it reads mod folders with the importer, shows the
import plan for review, and uploads through the Api's draft endpoints. So it needs a desktop target, for example
`net10.0-windows10.0.19041.0` for MAUI on Windows, or another desktop UI framework.

## Open points

- Which UI framework: MAUI on Windows (shares XAML habits and `AzurLaneModManager.Mvvm` with the MobileApp), or another
  one (for example Avalonia, which would also run on Linux and macOS).
- Only Windows, or other desktop systems too.
- Building a Windows target needs the Windows workload; the cloud sessions (Linux) cannot build it, like the MobileApp.
