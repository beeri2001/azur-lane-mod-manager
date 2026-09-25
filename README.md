# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository contains a single `.NET 10` solution. Each application has its own directory (and a matching solution folder) holding its projects:

- `AzurLaneModManager.Core` - shared code library (the mod models, the colour palette, the game file access interfaces, the typed event bus)
- `AzurLaneModManager.Data` - the mod catalog database (EF Core and SQLite), shared by the Api and the mobile app
- `AzurLaneModManager.Mvvm` - the MVVM building blocks for the apps with a UI (commands, `ViewModelBase`, the error reporter); no UI framework dependency, and the Api does not use it
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries plus the service that tracks Shizuku's state
  - `AzurLaneModManager.MobileApp.Prototyping` - debugging and testing code for the mobile app, kept out of the app project (the debug page with all its test buttons, the debug services, and the old game file scanner)
- `Api/`
  - `AzurLaneModManager.Api` - Windows-targeted minimal API: serves the mod catalog and the mod files, and imports mods from folders (`dotnet run --project Api/AzurLaneModManager.Api -- formats` lists the import formats)
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Android app

`Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
