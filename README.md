# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository now contains a single `.NET 10` solution with the following top-level project directories:

- `AzurLaneModManager.Core` - shared code library
- `AzurLaneModManager.MobileApp` - MAUI Android app
- `AzurLaneModManager.Api` - Windows-targeted minimal API
- `AzurLaneModManager.DesktopApp` - MAUI Android app

`Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
