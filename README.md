# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository contains a single `.NET 10` solution. Each application has its own directory (and a matching solution folder) holding its projects:

- `AzurLaneModManager.Core` - shared code library
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries plus the service that tracks Shizuku's state
  - `AzurLaneModManager.MobileApp.Data` - the phone's local SQLite mod catalog (EF Core)
  - `AzurLaneModManager.MobileApp.Prototyping` - debugging and testing code for the mobile app, kept out of the app project (the debug page with all its test buttons, the debug services, and the old game file scanner)
- `Api/`
  - `AzurLaneModManager.Api` - Windows-targeted minimal API
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Android app

`Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
