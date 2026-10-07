# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository contains a single `.NET 10` solution, `AzurLaneModManager/AzurLaneModManager.sln`. All its code is in `AzurLaneModManager/`, where each application has its own directory (and a matching solution folder) holding its projects:

- `Shared/`
  - `AzurLaneModManager.Core` - shared code library (the mod models, the colour palette, the game file access interfaces, the typed event bus)
  - `AzurLaneModManager.Data` - the mod catalog database (EF Core and SQLite), shared by the Api and the mobile app
  - `AzurLaneModManager.Importing` - the importer: `ImportPlanner` works out which mods a directory holds, whatever its layout, and proposes them for review (no storage, no database); the desktop app will use it to read a directory on the user's PC and send the mods to the Api, and the test `import` command uses it too
  - `AzurLaneModManager.Mvvm` - the MVVM building blocks for the apps with a UI (commands, `ViewModelBase`, the error reporter); no UI framework dependency, and the Api does not use it
  - `AzurLaneModManager.Ui` - the MAUI code both apps share (the theme, the navigation and dialog services), built for Android and Windows
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries plus the service that tracks Shizuku's state
  - `AzurLaneModManager.MobileApp.Prototyping` - debugging and testing code for the mobile app, kept out of the app project (the debug page with all its test buttons, the debug services, and the old game file scanner)
- `Api/`
  - `AzurLaneModManager.Api` - minimal API: serves the mod catalog and the mod files, and stores the mods uploaded to it
  - `AzurLaneModManager.Api.PrototypingApp` - a console app for testing that changes the Api's catalog directly: `import <directory or file>` (with `ImportPlanner`) and `remove <mod name>`; run it without arguments for the options
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Windows app (unpackaged)

`AzurLaneModManager/Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
