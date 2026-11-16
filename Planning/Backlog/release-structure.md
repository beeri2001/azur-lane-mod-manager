# The structure of a release

- **Status:** Open: the user wants it a bit different; what it becomes is to be looked at later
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

## Open points

- What the user wants to change in the structure.
- How it is packed (a zip, an installer, winget) and where the user edits the mod server's settings, which the tray's
  "Open settings file" opens next to the program.
