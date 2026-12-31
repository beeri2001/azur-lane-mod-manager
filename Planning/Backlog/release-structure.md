# The structure of a release

- **Status:** Open: the release tool, the release key, a standalone release with its launchers and a test of the whole
  release are done (2026-11-16), and the test releases 0.1.0 to 0.1.5 are on GitHub (2026-12-23); 1.0 is not
- **Origin:** user, 2026-11-15, after testing a release-style publish of the desktop app with the tray's new
  "Open settings file" and "Restart"
- **Related:** [../desktop-app.md](../desktop-app.md) (how the tray program is shipped), [../api.md](../api.md),
  [readme-for-users.md](readme-for-users.md) (the download waits for the first release),
  [first-release-checklist.md](first-release-checklist.md) (what else a first release needs)

## Before (until 2026-11-16)

`dotnet publish` of the desktop app (Release) gave the desktop app at the top, with the mod server's tray program in
`Api\` inside it (`PublishShippedApiIntoPublishDirectory`), and the developer's `appsettings.Local.json` along with
both programs. There was no Android release.

What a release still has to deal with:

- the tray program was always framework-dependent, so a self-contained app would still need .NET installed for the tray
  (solved: see "Built");
- an update must replace the app's directory, not copy the new files over the old ones: after the move to .NET 11
  (2026-11-16), a publish over a .NET 10 publish left old files behind, and every database route of the mod server
  failed until the directory was published again from empty.

## Decided

- The structure (user, 2026-11-16): one directory at the top with a way to start the desktop app and one to start the
  mod server, and these subdirectories:
  - `DesktopApp\`: the desktop app;
  - `Api\`: the mod server (the tray program and the Api);
  - `ApiData\`: the mod server's data directory, which its settings point to. An update replaces `DesktopApp\` and
    `Api\` and leaves the data alone.
- Builds and debugging stay as they are; only the release gets the shape (user, 2026-11-16). A tool builds everything
  as a release, puts it into the release directory (replacing the previous one) and can zip it for the GitHub release;
  it is a C# file-based app (user, 2026-11-16).
- The Android app's APK is in the release directory and also next to the zip, to offer on its own (user, 2026-11-16).
- The APK is signed with a release key of the user's own, kept outside the repository, so every release installs over
  the previous one (user, 2026-11-16).
- The builds go into `AzurLaneModManager/Build/`, one directory for each system, and the files to upload into
  `AzurLaneModManager/Release/`, which holds nothing else (user, 2026-12-23; both ignored by git). Until then both were
  in `Release/`.

## Built (2026-11-16)

- `Scripts/publish-release.cs` (`dotnet run Scripts/publish-release.cs -- --version <1.2.3> --keystore <path> [--zip]`):
  `--version` (since 2026-12-21, always required; minor and patch from 0 to 999) becomes the Android app's version
  name, and its version code major × 1000000 + minor × 1000 + patch, which grows with every release (before, every
  release was 1.0 with code 1); the file list records it as `version`. It publishes the
  desktop app into `Build/win-x64/DesktopApp`, the tray program into `.../Api` (through
  `ShippedApiPublishDir`), sets the published mod server's `DataDirectory` to `..\ApiData`, and publishes the Android app
  as a signed APK into `.../MobileApp`. With `--zip` it also creates the files to upload in `Release/`: that build
  without `ApiData` as `AzurLaneModManager-desktop-and-api-win-x64.zip`, the APK on its own, and the list of the
  release's files (`release-files.json`, see [self-update.md](self-update.md)). It replaces an earlier build but leaves
  `ApiData` alone, and without `--zip` it leaves `Release/` alone. The keystore's password is asked for (or read
  from `AZLM_KEYSTORE_PASSWORD`), and reaches the build through the environment; the JDK's keytool checks it and the alias before anything is built. The Android app's release build is
  removed first: an earlier one counts as up to date when only the keystore changed, and its APK, signed with the
  earlier key, was published again.
- The Linux downloads (2026-12-22): with `--zip`, the tool also publishes the Api alone, self-contained, for linux-arm64
  and linux-x64, into `Build/linux-arm64` and `Build/linux-x64` with its start script
  (`Scripts/azurlanemodmanager-api.sh`) and `DataDirectory` set to `../ApiData`, and packs each into
  `AzurLaneModManager-api-linux-arm64.tar.gz` and `AzurLaneModManager-api-linux-x64.tar.gz` in `Release/`. At the end it
  lists the files to upload. The plan is [../Tasks/linux-release-self-update.md](../Tasks/linux-release-self-update.md).
- The desktop app looks for the tray program in its own `Api` directory (a build) and then in `..\Api` (a release)
  (`ShippedApiLauncher`); the tray program looks for the desktop app one directory up (a build) and then in
  `..\DesktopApp` (a release) (`DesktopAppLocator`).
- `AppStorageSettings` reads a relative path from the program's directory, not the current one, so `..\ApiData` does
  not depend on where the mod server was started from.
- A publish leaves `appsettings.Local.json` out, for both programs.
- Standalone (user, 2026-11-16: a user should not need to install .NET): the release publishes the desktop app
  self-contained for win-x64 (`RuntimeIdentifierOverride`: a runtime given with `--runtime` also goes to the shared
  WinUI libraries, whose builds for one runtime give the app no resources), and the desktop app's project then publishes
  the tray program self-contained for the same runtime and as a single file. The debug symbols are embedded in the
  assemblies (stack traces keep their line numbers) and the doc comment files are left out. The desktop app stays a
  directory of files: a single file needs the Windows App SDK's base directory set before MAUI's generated entry point,
  and the launcher at the top is what a user starts. Its language subdirectories (mostly the Windows App SDK's) stay
  for now (user, 2026-11-16).
- The launchers (user, 2026-11-16): `AzurLaneModManager - Desktop.exe` and `AzurLaneModManager - Api.exe` at
  the top of the release start the desktop app and the mod server's tray program one directory down, in that program's
  own directory and with the launcher's arguments, and end. With `--apply-update` (2026-11-17), a launcher swaps in its
  program's new version from `Update\` first ([self-update.md](self-update.md)). One project (`Launcher/AzurLaneModManager.Launcher`),
  published by the release tool once for each program (`LaunchedProgram`), as Native AOT: about 2 MB each, with the
  suite's icon, needing nothing installed. When the program is missing or Windows cannot start it, a message box says
  so. Building them needs Visual Studio's "Desktop development with C++" workload.

Tested: a release with a test key gave `DesktopApp\`, `Api\` (its data set to `..\ApiData`, no
`appsettings.Local.json`) and `MobileApp\`, a signed APK for phones (arm64) and emulators (x86_64), and a zip that
unpacks into one directory; the published mod server, started from `Api\`, created its data in `ApiData\`. A release
with the user's own key (created and backed up outside the repository, 2026-11-16) gave an APK signed with it.

The whole release, tested on 2026-11-16: the desktop app started the mod server from `..\Api` and connected to it; the
mod server kept its data in `ApiData\` and nothing in `%LocalAppData%`; mods imported with the desktop app synced to
the release APK on MuMu, which installed and removed one through Shizuku. The Android release build trims unused code,
which can break code that relies on reflection (EF Core, for example); nothing broke. A release APK is signed with
another key than the debug builds, so installing it means uninstalling the debug app first (losing its data).
Without the ship and character lists the release could not import: its mod server fetches them from the public
repository, which was still private, so the test used copies of them.

## Open points

- ~~A Linux version of the mod server in the release~~ (user, 2026-11-16; released with 0.1.5, 2026-12-23): see "The
  Linux downloads" above.
- ~~Started from another directory, the Api on its own misses its settings files~~ (fixed 2026-12-22): like the tray
  program, it reads them from its own directory, so a Linux service can start it from anywhere.
