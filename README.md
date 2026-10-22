# azur-lane-mod-manager

Mod management application(s) for Azur Lane.

## Solution layout

This repository contains a single `.NET 10` solution, `AzurLaneModManager/AzurLaneModManager.sln`. All its code is in `AzurLaneModManager/`, where each application has its own directory (and a matching solution folder) holding its projects:

- `Shared/`
  - `AzurLaneModManager.ApiContract` - what the Api and the apps agree on: the requests (one route definition each), the JSON settings, the app identity and finding the Api on the network
  - `AzurLaneModManager.AzurLaneFiles` - information about the game's files: its paths and known directories, the reader and writer interfaces, the path guard and their exceptions
  - `AzurLaneModManager.Bundles` - reading the game's Unity asset bundles, through AssetsTools.NET: whether a file is one (`UnityBundleSignatureChecker`, by its first bytes) and what a bundle says about itself, such as its game path and the bundles it depends on (`UnityBundleIdentityReader`)
  - `AzurLaneModManager.Events` - the typed event bus
  - `AzurLaneModManager.Mods` - the mod model (mods, files, drafts, install state, characters, search) and the event for a changed catalog
  - `AzurLaneModManager.Mods.Data` - the mod catalog database (EF Core and SQLite), shared by the Api and the mobile app
  - `AzurLaneModManager.Progress` - the central progress service: operations report their progress to it, and any UI reads it
  - `AzurLaneModManager.Progress.Ui` - the floating progress window the MAUI apps lay over every page, showing what the progress service reports
  - `AzurLaneModManager.Settings` - what the apps remember on the device between runs: the list of settings (`Setting`) and the store that reads and writes them (`ISettingsStore`); no UI framework dependency
  - `AzurLaneModManager.Updates` - the apps' side of the update check: asking the mod server (the only part that asks GitHub) whether a newer release is available
  - `AzurLaneModManager.Importing` - the importer: `ImportPlanner` works out which mods a directory holds, whatever its layout, and proposes them for review (no storage, no database); the desktop app will use it to read a directory on the user's PC and send the mods to the Api, and the test `import` command uses it too
  - `AzurLaneModManager.DisplayedTexts` - every text the apps show, in English: one `DisplayableText` class with a nested class per screen
  - `AzurLaneModManager.Mvvm` - the MVVM building blocks for the apps with a UI (commands, `ViewModelBase`, the error reporter); no UI framework dependency, and the Api does not use it
  - `AzurLaneModManager.Ui` - the MAUI code both apps share (the theme with the colour palette and the Lucide icon font, the navigation and dialog services, the settings store over the device's preferences), built for Android and Windows
  - `AzurLaneModManager.Ui.Animations` - animations for both apps: `Tween` animates a view, and `PropertyTweener` runs tweens when a view model's property changes
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries plus the service that tracks Shizuku's state
- `Api/`
  - `AzurLaneModManager.Api` - minimal API: serves the mod catalog and the mod files, and stores the mods uploaded to it
  - `AzurLaneModManager.Api.PrototypingApp` - a console app for testing that changes the Api's catalog directly: `import <directory or file>` (with `ImportPlanner`) and `remove <mod name>`; run it without arguments for the options
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Windows app (unpackaged)

`AzurLaneModManager/Directory.Build.props` centralizes the shared C# settings so future shared projects can inherit the same defaults.
