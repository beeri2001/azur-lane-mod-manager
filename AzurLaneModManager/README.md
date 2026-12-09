# Solution layout

This directory holds the repository's single `.NET 11` solution, `AzurLaneModManager.sln`, and all its code. Each application has its own directory (and a matching solution folder) holding its projects:

- `Shared/`
  - `AzurLaneModManager.ApiContract` - what the Api and the apps agree on: the requests (one route definition each), the JSON settings, the app identity and finding the Api on the network
  - `AzurLaneModManager.ApiSearch` - what the apps use to look for the Api: reading an address the user typed in, checking that an address answers like the Api, and comparing its build with the app's own (`ApiBuildChecker`)
  - `AzurLaneModManager.AppStorage` - where an app keeps its own data (`AppStorageSettings`)
  - `AzurLaneModManager.AzurLaneFiles` - information about the game's files: its paths and known directories, the parts of a bundle's name (`BundleNameParser`), the reader and writer interfaces, the path guard and their exceptions, and checking whether the game is running
  - `AzurLaneModManager.Bundles` - reading the game's Unity asset bundles, through AssetsTools.NET: whether a file is one (`UnityBundleSignatureChecker`, by its first bytes), what a bundle says about itself, such as its game path and the bundles it depends on (`UnityBundleIdentityReader`), its textures and paintings (`UnityTextureReader`, `UnityPaintingReader`), and the screens of the game's UI, such as a faction loading screen, laid out as the game shows them (`UnityScreenReader`)
  - `AzurLaneModManager.Characters` - the game's characters that are not ships (TB, Navi, the Explorer): the model, reading a character data file (`CharacterDataReader`), looking them up (`CharacterIndex`) and the apps' current characters (`CharacterService`)
  - `AzurLaneModManager.Characters.Data` - the character catalog database (EF Core and SQLite), shared by the Api and the mobile app
  - `AzurLaneModManager.Databases` - what the databases share: every database's schema version (`DatabaseSchemas`) and `SqliteDatabase`
  - `AzurLaneModManager.ErrorLog` - the desktop app's error log: one file a day (`ErrorLogStorage`), and writing a failure to it (`FileErrorReporter`)
  - `AzurLaneModManager.Events` - the typed event bus
  - `AzurLaneModManager.FetchableResources` - telling the apps when the mod server holds another version of a fetchable resource, such as the ships (`FetchableResourceVersionService`)
  - `AzurLaneModManager.FetchableResources.Reading` - what every fetchable resource's file must be, for the readers of the ships and the characters (`FetchableResourceReader`)
  - `AzurLaneModManager.Mods` - the mod model (mods, files, drafts, edits, install state, metadata and its file, search), finding the skin of a bundle and the ship or character it belongs to (`PaintingGroupFinder`, `ShipOrCharacterFinder`) and the event for a changed catalog
  - `AzurLaneModManager.Mods.Data` - the mod catalog database (EF Core and SQLite), shared by the Api and the mobile app
  - `AzurLaneModManager.Progress` - the central progress service: operations report their progress to it, and any UI reads it
  - `AzurLaneModManager.Progress.Ui` - the floating progress window the MAUI apps lay over every page, showing what the progress service reports
  - `AzurLaneModManager.Releases` - what the programs that update themselves share about a release: its directory's layout (`ReleaseLayout`), finding that directory from a running program (`ReleaseDirectoryLocator`), unpacking a program's part of the release zip (`ReleaseZipUnpacker`) and the launcher's arguments (`LauncherArguments`)
  - `AzurLaneModManager.Settings` - what the apps remember on the device between runs: the list of settings (`Setting`) and the store that reads and writes them (`ISettingsStore`); no UI framework dependency
  - `AzurLaneModManager.Ships` - the game's ships and skins: the model, reading a ship data file (`ShipDataReader`), looking ships and skins up (`ShipIndex`) and the apps' current ships (`ShipService`)
  - `AzurLaneModManager.Ships.Data` - the ship catalog database (EF Core and SQLite), shared by the Api and the mobile app
  - `AzurLaneModManager.ShipsAndCharacters` - the ships and the characters together (`ShipAndCharacterIndex`, `ShipAndCharacterService`), for what shows or looks up what a mod is of, whether that is a ship or a character
  - `AzurLaneModManager.Updates` - the apps' side of the update check: asking the mod server (the only part that asks GitHub) whether a newer release is available
  - `AzurLaneModManager.WindowsStartup` - starting a program when the user signs in to Windows (`WindowsStartupEntry`), for the desktop app and the tray program
  - `AzurLaneModManager.Importing` - the importer: `ImportPlanner` works out which mods a directory holds, whatever its layout, and proposes them for review (no storage, no database), with the review's rules; the desktop app uses it to read a directory on the user's PC, and the test `import` command uses it too
  - `AzurLaneModManager.DisplayedTexts` - every text the apps show, in English: one `DisplayableText` class with a nested class per screen
  - `AzurLaneModManager.Mvvm` - the MVVM building blocks for the apps with a UI (commands, `ViewModelBase`, the error reporter); no UI framework dependency, and the Api does not use it
  - `AzurLaneModManager.Ui` - the MAUI code both apps share (the theme with the colour palette and the Lucide icon font, the navigation and dialog services, the settings store over the device's preferences), built for Android and Windows
  - `AzurLaneModManager.Ui.Animations` - animations for both apps: `Tween` animates a view, and `PropertyTweener` runs tweens when a view model's property changes
- `MobileApp/`
  - `AzurLaneModManager.MobileApp` - MAUI Android app
  - `AzurLaneModManager.MobileApp.ApiIntegration` - finding the Api on the network from Android (`MobileApiDiscovery`)
  - `AzurLaneModManager.MobileApp.GameFileImport` - the import from Android (`GameFileImportService`): finding the modded files in the game that no library mod has, with the game's hash lists (`GameFileScanner`), and sending them to the Api (`GameFileSender`), which keeps them until the desktop app imports them
  - `AzurLaneModManager.MobileApp.ModInstall` - the synced mods on the phone (`LocalModStorage`) and installing them into the game and removing them (`ModInstaller`)
  - `AzurLaneModManager.MobileApp.ModSync` - copying the mods (`ModSyncService`) and the ships (`ShipSyncService`) from the Api to the phone
  - `AzurLaneModManager.MobileApp.ShizukuAccess` - Shizuku access for the mobile app: the bound Shizuku libraries, the service that tracks Shizuku's state, and reading and writing the game's files through it
  - `AzurLaneModManager.MobileApp.Updating` - the Android app's update (`MobileUpdateService`): downloading the APK from the Api (`ApkDownloader`), checking it and handing it to Android's installer (`IApkInstaller`)
- `Api/`
  - `AzurLaneModManager.Api` - minimal API: serves the mod catalog, the mod files, the ships and the characters, stores the mods uploaded to it and the edits made to them, keeps the game files the phone sends until the desktop app imports them, tells the apps about newer releases, downloads those releases' files from GitHub and serves them to the apps (`ReleaseFileService`), and passes a request to update itself on to the program it runs in (`ServerUpdateService`)
  - `AzurLaneModManager.Api.FetchableResources` - keeps the data the Api fetches from the repository while it runs up to date (`FetchableResourceRefresher`); see `FetchableResources/README.md` in the repository's root
  - `AzurLaneModManager.Api.PrototypingApp` - a console app for testing that changes the Api's catalog directly: `import <directory or file>` (with `ImportPlanner`) and `remove <mod name>`; run it without arguments for the options
  - `AzurLaneModManager.Api.Tray` - the Windows tray program that runs the Api, opens the desktop app and, in a release, updates the Api from a newer release's zip
- `DesktopApp/`
  - `AzurLaneModManager.DesktopApp` - MAUI Windows app (unpackaged)
  - `AzurLaneModManager.DesktopApp.ApiIntegration` - talking to the mod server: finding it (`DesktopApiDiscovery`), starting the Api shipped with the app (`ShippedApiLauncher`), and a client per kind of request (`ModCatalogClient`, `ModDraftClient`, `ShipCatalogClient` and others), and updating the app from the release zip the mod server offers (`DesktopUpdateService`)
  - `AzurLaneModManager.DesktopApp.GameFileImport` - the desktop side of the import from Android (`GameFileImportService`): downloading the game files the phone sent to the Api, importing them like any other directory, and deleting them from the Api once they are uploaded
  - `AzurLaneModManager.DesktopApp.ModEditing` - editing, copying and deleting mods on the mod server (`ModEditService`)
  - `AzurLaneModManager.DesktopApp.ModExport` - exporting mods from the mod server into directories on this PC (`ModExportService`)
  - `AzurLaneModManager.DesktopApp.ModUpload` - uploading reviewed mods to the mod server (`ModUploadService`), and the uploads that failed or did not finish
  - `AzurLaneModManager.DesktopApp.Uploads` - the model of a failed upload (`FailedUpload`) and the outcome of an upload
  - `AzurLaneModManager.DesktopApp.Uploads.Data` - the database that keeps failed uploads on this PC (`FailedUploadStore`)
- `Launcher/`
  - `AzurLaneModManager.Launcher` - the small program at the top of a release, built once for the desktop app and once for the tray program: it starts its program and, for an update, first swaps in the new version (`ProgramSwapper`), undoing a swap that fails
- `Tests/` - the test projects, in the same directories as the projects they test (`Shared/`, `MobileApp/`, `Api/`, `DesktopApp/`, `Launcher/`), and their shared support projects

`Directory.Build.props` centralizes the shared C# settings for every project, such as treating warnings as errors.
