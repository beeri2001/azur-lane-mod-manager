# The structure of a release

- **Status:** Open: the layout is decided (2026-11-16); how the programs are started and how it is packed are not
- **Origin:** user, 2026-11-15, after testing a release-style publish of the desktop app with the tray's new
  "Open settings file" and "Restart"
- **Related:** [../desktop-app.md](../desktop-app.md) (how the tray program is shipped), [../api.md](../api.md),
  [readme-for-users.md](readme-for-users.md) (the download waits for the first release)

## Today

`dotnet publish` of the desktop app (Release) gives:

- the desktop app at the top: `AzurLaneModManager.DesktopApp.exe` with its own `appsettings.json` and every library;
- the mod server's tray program in `Api\`, with the Api and its `appsettings.json`, published there by the desktop app's
  project file (`PublishShippedApiIntoPublishDirectory`); the desktop app starts it from there, and the tray program
  finds the app one directory up (`DesktopAppLocator`).

What a release has to change anyway (see [../desktop-app.md](../desktop-app.md)):

- the publish also takes the developer's `appsettings.Local.json` and `appsettings.Development.json` along, into `Api\`;
  a release must leave them out;
- the tray program is always framework-dependent, so a self-contained app would still need .NET installed for the tray;
- an update must replace the app's directory, not copy the new files over the old ones: after the move to .NET 11
  (2026-11-16), a publish over a .NET 10 publish left old files behind, and every database route of the mod server
  failed until the directory was published again from empty.

## Decided

- The structure (user, 2026-11-16): one directory at the top with a way to start the desktop app and one to start the
  mod server, and three subdirectories:
  - `DesktopApp\`: the desktop app;
  - `Api\`: the mod server (the tray program and the Api);
  - `ApiData\`: the mod server's data directory, which its settings point to. An update replaces `DesktopApp\` and
    `Api\` and leaves the data alone.

## Open points

- How the two programs are started from the top directory (to be decided later). A `.lnk` shortcut has the icon but
  holds an absolute path, so it breaks when the directory is moved; a script (`.cmd`, `.ps1`) cannot have an icon of its
  own; a small launcher program can have both.
- How the desktop app and the tray program find each other in the new layout (today `Api\` under the app, and
  `DesktopAppLocator` one directory up).
- How it is packed (a zip, an installer, winget) and where the user edits the mod server's settings, which the tray's
  "Open settings file" opens next to the program.
