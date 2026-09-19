# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository contains a single `.NET 10` solution. Each application has its own directory (and a matching solution folder) holding its projects:

- `AzurLaneModManager.Core` - shared code library
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries plus the service that tracks Shizuku's state
- `Api/`
  - `AzurLaneModManager.Api` - Windows-targeted minimal API
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Android app

`Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
