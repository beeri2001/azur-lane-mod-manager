# MobileApp

## Role

Runs on the Android device that has Azur Lane installed. The only one of the three apps that actually
changes the game's files. Discovers and syncs with the `Api` over the local network. See
[architecture-overview.md](architecture-overview.md).

## Current state

The Shizuku-based file access layer is complete and verified on real devices (MuMu emulator, Android 12;
a Samsung phone, Android 16): reading, writing, deleting and creating directories under the Azur Lane
EN/Global install, with a write-in-progress guard for concurrent same-path writes and idempotent
delete/mkdir. Full detail in the project's own memory (`shizuku-file-access-plan`) and
`Docs/shizuku-file-commands.md`. The UI is a home page with status cards (`MainPage`, with `MainViewModel`), a floating
progress window over every page, the mod library, the mod details page, the settings and the Shizuku form
(`ShizukuPage`), all as XAML pages bound to view models (see [mobile-app-ui.md](mobile-app-ui.md) and the
"App structure" section in [architecture-overview.md](architecture-overview.md)). The old debug page with its test
buttons and debug services (the `AzurLaneModManager.MobileApp.Prototyping` project) was removed on 2026-10-13: the
automated tests and the device test scripts cover what it tested. The Updates row in the settings downloads a newer
APK from the mod server and installs it through Android's installer, where the user confirms (`MobileUpdateViewModel`,
`MobileUpdateService`, 2026-11-18; the app has the `REQUEST_INSTALL_PACKAGES` permission for it): see
[Backlog/self-update.md](Backlog/self-update.md).

Mods already in the game (2026-11-30, [Backlog/find-mods-already-in-the-game.md](Backlog/find-mods-already-in-the-game.md),
plan in [Tasks/find-mods-already-in-the-game.md](Tasks/find-mods-already-in-the-game.md)):

- **The check of the installed mods** (`ModInstaller.VerifyInstalledAsync`) runs with the app since 2026-12-08, not with
  the library page: `InstalledModsCheckService` starts it when the app starts and each time it comes back from another
  app (`MainActivity.OnResume`), and again once Shizuku is ready after the game's files could not be reached. One
  check runs at a time; a second call waits for the running one and gets its result. Opening the library only reads
  it, and closing a mod's details page reads nothing. A card created while the check runs starts from its mod's
  activity (`ModInstaller.GetActivity`). The check also looks for
  the mods that are not installed or no longer applied: a mod whose files are all in the game (size, then SHA-256)
  becomes installed, one with only some of them a broken install that holds those. A matching file the game's hash
  lists name with its size and MD5 is the game's own and counts for nothing. Each directory is listed once per check.
- **The scan for modded files no library mod has** (`GameFileScanner`, in `MobileApp.GameFileImport`) lists the whole
  AssetBundles tree in one `find` and compares it with the hash lists (`GameHashListReader` in `AzurLaneFiles`): a file
  in no list, or of another size, is not the game's own. It runs the library check first and leaves out the files
  the library mods hold and empty files. It runs once on its own when the game's files can first be reached
  (`Setting.GameFilesScanned`), and from the settings ("Scan game files for unknown mods"); its result is kept in
  memory only.
- **Sending them to the mod server for import** (`GameFileSender`, `GameFileImportService`): file by file, each hashed
  on the way and remembered as sent (`SentGameFile`, a table of the phone's catalog) only when the mod server stored
  exactly that, after checking the mod server's disk has room (`UploadSpaceRule`). A file sent before is offered again
  only when it changed (size, or time and hash). The home page's card ("Mods found in the game", with "Send to mod
  server for import" and "Not now", which give way to how many files are sent while it sends) and the settings'
  "Game files" row show it. The settings' "Offer sent files again" forgets which files were sent
  (`GameFileImportService.TryOfferSentFilesAgainAsync`), so the last scan's files are offered again, to send them once
  more; it says how many files were sent. With the first sent layer of a modded painting go the game's own layout
  files of that painting (`ReferenceGameFile`, collected by the scan from its listing), as reference files for the
  desktop app's previews: never remembered as sent, and one that fails counts for nothing.
- **The install check** (`ModInstaller.FindUnknownModdedFilesAsync`): an install that would overwrite a modded file no
  library mod has is refused like an overlap (`ModConflictException.UnknownModdedFiles`), and one question names both;
  installing anyway replaces the overlapping mods and overwrites the files.

## Responsibilities (target)

- Discover the Api automatically via mDNS/DNS-SD (Android `NsdManager`), falling back to manual IP entry if
  discovery fails (blocked multicast, etc.) - see [architecture-overview.md](architecture-overview.md).
  Android 17 (API 37) and up need the `ACCESS_LOCAL_NETWORK` permission for it (`LocalNetworkPermission`). It is asked
  for once at the first start; without it, only the saved address is asked, and the search ends as
  `ApiDiscoveryState.PermissionRequired`. A tap on the Mod server card asks again, or opens Android's settings.
- Cache the catalog and its own last-known install state locally in SQLite, so the app works (read-only)
  even when the Api is unreachable, and has something to diff against once it reconnects. Decided
  2026-09-23 (user) - see [mobile-api-contract.md](mobile-api-contract.md).
- Apply/remove mods against the real Azur Lane installation using the existing Shizuku file-access layer,
  and report resulting state back to the Api once reachable - full request/response shape in
  [mobile-api-contract.md](mobile-api-contract.md).

## Open questions

- Exact schema for the local SQLite cache - see [mobile-api-contract.md](mobile-api-contract.md)'s open
  questions.
- How this connects to the planned full UI redesign (out of scope here; not to be conflated with it).
