# Validate that Azur Lane is installed

- **Status:** To do
- **Origin:** user, 2026-09-26 ("our app currently just assumes that Azur Lane is installed, I suppose we need to validate that")
- **Related:** [open-azur-lane-button.md](open-azur-lane-button.md), [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The app works with the game's files (`Android/data/com.YoStarEN.AzurLane/files/AssetBundles`, through Shizuku) and assumes the
game is installed. Nothing checks it. If the game is missing (or is another client than the EN/Global one), scanning, installing
and uninstalling fail in unclear ways, and the user is not told why.

`IGameLauncher.IsInstalled` (added with the "Open Azur Lane" button) already answers "is the EN client installed?" through the
package manager, so the check itself exists; what is missing is using it.

## To decide

- Where to check: at startup and whenever the home page appears (the button already does this), and before any action that
  touches the game's files (install, uninstall, scan).
- What to tell the user: a clear message when the game is not installed ("Azur Lane (EN) is not installed"), and what to do
  (install it, or that another region's client is not supported), instead of a file error.
- Whether browsing the library and syncing stay possible without the game (they should: only touching the game's files needs
  it), see [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md).
- Other clients: only the EN/Global client is supported (`AzurLaneGame.PackageName`); say so when a different Azur Lane client
  is the only one installed, if that can be detected.
- Whether the game's data folder exists and is readable (the game may be installed but never started, so the folder may not
  exist yet).
