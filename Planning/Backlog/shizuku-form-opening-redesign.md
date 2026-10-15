# Redesign when the Shizuku form opens

- **Status:** Done (2026-10-13)
- **Origin:** user, 2026-09-25
- **Related:** [central-shizuku-unavailable-handling.md](central-shizuku-unavailable-handling.md), [main-form-ui-redesign.md](main-form-ui-redesign.md), [open-azur-lane-button.md](open-azur-lane-button.md), [mobile-app-ui.md](../mobile-app-ui.md)

## What

The home page opened the Shizuku form at every startup while Shizuku was not ready (`MainViewModel.StartAsync` through
`IShizukuFormLauncher`), on top of the home page. That is in the way when only the library or the sync is needed.
[mobile-app-ui.md](../mobile-app-ui.md) already says Shizuku is required only to apply or remove a mod and to scan the
game's files, and that the form can be dismissed. It also blocked UI test automation on the phone (a test has to close the
form first).

## Decision (user, 2026-10-08)

The form no longer opens at startup. It opens only when an action that needs Shizuku is pressed (install, uninstall,
scan) while Shizuku is not ready, from the Shizuku status card on the home page, or from the settings screen. Nothing is
retried automatically. See [main-form-ui-redesign.md](main-form-ui-redesign.md).

## Done (2026-10-13)

- **Not at startup:** `MainViewModel` no longer opens the form when the app starts; the home page's Shizuku card shows
  the state and opens the form when tapped. `IShizukuFormLauncher.ShowIfUnavailableAsync` had no other caller and is
  removed.
- **Install and uninstall:** when one fails because the game's files cannot be reached, the form opens at once. Before,
  the mod's details opened with "Could not install". The view models recognise it by the
  `AzurLaneFileAccessUnavailableException` inside the installer's `ModInstallFailedException` or
  `ModUninstallFailedException` (`ModInstallExceptionExtensions.IsGameFileAccessUnavailable`), in the library
  (`ModListViewModel`, a tap on a card) and on the details page (`ModDetailsViewModel`, "Replace and install"). With
  Shizuku not ready it is the installer's first check that fails, so nothing was changed yet and no progress shows; a
  connection lost partway opens the form too. Nothing is repeated afterwards: the user taps again. Since the mod
  details page was rebuilt (also 2026-10-13) the two view models no longer do this themselves: `ModInstallActions`
  does it for both. Since 2026-10-15 the installer lets the exception through unwrapped and one handler for every
  command opens the form (see [central-shizuku-unavailable-handling.md](central-shizuku-unavailable-handling.md)).
- **Settings:** a "Shizuku" entry under "Connections" opens the form; since the settings page was restyled (also
  2026-10-13) it shows the state under it.
- **The check of the installed mods** (when the library opens) stays quiet while Shizuku is not ready: it is not an
  action the user pressed, so it opens no form. Since 2026-10-15 every card then says "Unknown - Shizuku unavailable"
  (see [central-shizuku-unavailable-handling.md](central-shizuku-unavailable-handling.md)).
- Checked on MuMu with Shizuku stopped: the app starts on the home page with the Shizuku card saying "Not running", a
  tap on a mod's card opens the form and leaves the mod not installed, the settings button opens the form, and the form
  closes by itself once Shizuku is started. Not checked on a device: "Replace and install" with Shizuku stopped.

## Not built

- A scan of the game's files as a user action does not exist yet; when it does, it opens the form the same way.
