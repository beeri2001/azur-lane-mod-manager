# Validate that Azur Lane is installed

- **Status:** In progress (home-page chip built 2026-09-26; the disabled install and uninstall buttons wait for those buttons)
- **Origin:** user, 2026-09-26 ("our app currently just assumes that Azur Lane is installed, I suppose we need to validate that")
- **Related:** [open-azur-lane-button.md](open-azur-lane-button.md), [shizuku-form-opening-redesign.md](shizuku-form-opening-redesign.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [other-azur-lane-clients.md](other-azur-lane-clients.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The app works with the game's files (`Android/data/com.YoStarEN.AzurLane/files/AssetBundles`, through Shizuku) and assumed the
game is installed. If the game is missing, scanning, installing and uninstalling would fail in unclear ways. The check itself
is `IGameLauncher.IsInstalled` (package manager, added with the "Open Azur Lane" button); this item is about using it.

## What the app can do without the game

Everything that does not touch the game's own files: finding the Api, syncing, browsing and searching the library, the
Shizuku setup and status, the settings and the theme. Only installing, uninstalling and scanning the game's files need the
game and its data folder.

## Decisions (user, 2026-09-26)

1. **The mod cards keep their real statuses** (Installed, Pending, ...). "The game is not installed" is a separate status
   shown next to them, never one of the mod statuses.
2. **Install and uninstall buttons** (they do not exist yet): when they are built they are shown **disabled** (greyed out)
   while the game is not installed, not hidden.
3. **Home page:** a chip, "Azur Lane (EN) is not installed", in the same place as the "Open Azur Lane" button. The chip and the
   button are mutually exclusive (`IsGameInstalled` / `IsGameNotInstalled`), so the button is not shown disabled. This
   overrides decision 2 for the "Open Azur Lane" button only.
4. **Other regions' clients** (JP, CN, ...): not planned, depends on demand; see
   [other-azur-lane-clients.md](other-azur-lane-clients.md).

## Done

- The home page checks the game every time it appears and swaps the "Open Azur Lane" button for the chip
  (`MainViewModel.IsGameNotInstalled`, `MainPage.xaml`).

## Still open

- Disabled, greyed-out install and uninstall buttons when they are built (decision 2), and a check before any action that
  touches the game's files (install, uninstall, scan).
- The game may be installed but never started, so its data folder does not exist yet: a different message ("start the game
  once") from "not installed". Not built.
- Whether the library page should also show the "game not installed" status (decision 1 says it is separate from the card
  statuses; only the home page has it so far).
