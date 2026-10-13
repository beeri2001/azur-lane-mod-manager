# Validate that Azur Lane is installed

- **Status:** Done
- **Origin:** user, 2026-09-26 ("our app currently just assumes that Azur Lane is installed, I suppose we need to validate that")
- **Related:** [open-azur-lane-button.md](open-azur-lane-button.md), [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [other-azur-lane-clients.md](other-azur-lane-clients.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The app works with the game's files (`Android/data/com.YoStarEN.AzurLane/files/AssetBundles`, through Shizuku) and assumed the
game is installed. If the game is missing, scanning, installing and uninstalling would fail in unclear ways. The check itself
is `IGameLauncher.IsInstalled` (package manager, added with the "Open Azur Lane" button); this item is about using it.

## What the app can do without the game

Everything that does not touch the game's own files: finding the Api, syncing, browsing and searching the library, the
Shizuku setup and status, the settings and the theme. Only installing, uninstalling and scanning the game's files need the
game and its data directory.

## Decisions (user, 2026-09-26)

1. **The mod cards keep their real statuses** (Installed, Pending, ...). "The game is not installed" is a separate status
   shown next to them, never one of the mod statuses.
2. **Install and uninstall buttons** (they do not exist yet): when they are built they are shown **disabled** (greyed out)
   while the game is not installed, not hidden.
3. **Home page:** a chip, "Azur Lane (EN) is not installed", in the same place as the "Open Azur Lane" button. The chip and the
   button are mutually exclusive (`IsGameInstalled` / `IsGameNotInstalled`), so the button is not shown disabled. This
   overrides decision 2 for the "Open Azur Lane" button only. **Changed 2026-10-08, built 2026-10-13** (the UI redesign,
   [main-form-ui-redesign.md](main-form-ui-redesign.md)): the button is always shown, and while the game is missing it
   is disabled and reads "Azur Lane is not installed" (`MainViewModel.GameButtonText`); the chip is gone.
4. **Other regions' clients** (JP, CN, ...): not planned, depends on demand; see
   [other-azur-lane-clients.md](other-azur-lane-clients.md).

## Done

- The home page checks the game every time it appears and swaps the "Open Azur Lane" button for the chip
  (`MainViewModel.IsGameNotInstalled`, `MainPage.xaml`).
- `RequiresAzurLaneInstalledException` (new type): thrown by `ModInstaller.InstallAsync`/`UninstallAsync` before touching
  any game file, and by `GameLauncher.Launch` (replacing a generic `InvalidOperationException` there). `VerifyInstalledAsync`
  (the background scan) does nothing while the game is not installed instead of touching game files at all.
  This is the backend guarantee: it holds regardless of what the UI does or does not check first.
  (2026-09-27)
- Mod list cards (`ModListItem.IsGameInstalled`, checked and pushed to every card each time the list loads): faded
  (`Opacity 0.45`) and their `CardTapCommand` refuses to run while the game is not installed - decision 2's "disabled,
  greyed out, not hidden", now built now that the card itself is the install/uninstall control. Verified on MuMu with
  `pm disable-user`/`pm enable` (the reversible way to simulate "not installed"): cards fade, a tap on a faded card does
  nothing (no "Installing" flicker), and they return to normal once re-enabled. The mod details page (opened via the "i"
  button, unaffected by the fade) still opens correctly, including its own "Replace and install" flow, which now also
  catches `RequiresAzurLaneInstalledException` and shows its message as the mod's problem, same as `ModInstallException`.
  (2026-09-27)

## Decided not to build

- A library-page "game not installed" banner/status (the other half of the last "still open" item below): the user
  decided the home page's existing chip is enough, disabled cards need no extra explanation on this page (2026-09-27).

## Still open

- The game may be installed but never started, so its data directory does not exist yet: a different message ("start the game
  once") from "not installed". Not built.
