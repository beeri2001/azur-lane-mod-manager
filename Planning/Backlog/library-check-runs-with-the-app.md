# The library's check runs with the app, not with the library page

- **Status:** Done (2026-12-08): the check runs when the app starts and each time it comes back from another app, one
  at a time; opening the library only reads it, and closing a mod's details page reads nothing
- **Origin:** user, 2026-12-06, on MuMu: opening the library, going back to the home page, and opening the library
  again while the first check was still running
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md),
  [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md),
  [library-check-speed-on-a-phone.md](library-check-speed-on-a-phone.md)

## What

Opening the library starts its check of the installed mods (`ModInstaller.VerifyInstalledAsync`). Going back to the
home page does not stop it. Opening the library again while it still runs starts no check, because the one from before
is still going.

The cause: the page runs `ModListViewModel.OpenCommand` each time it appears. That command reads the library and then
runs the check, as one command that does not start again while it runs, and leaving the page does not cancel it. So
opening the library again during the check does nothing: no new check, and no new read of the library either.

Closing a mod's details page also ran the whole check again, and read the whole library again, because the library page
appears again under it. That is not needed: what the user does on the details page (install, uninstall) already
updates the mod's state, and the game's files change outside the app only while the user is in another app (a file
manager, the game). Reading the library again also stopped the details page's slide-out partway on a phone with a
large library. Since 2026-12-08 closing the details page reads and checks nothing.

## Decisions (user, 2026-12-06)

- **The check runs with the app, not with the library page:** when the app starts, and when it comes back from another
  app. Opening the library only reads it. Closing a page on top of it, such as a mod's details, does not even read it
  (user, 2026-12-08): the cards follow every change through events.
- With that, leaving the library has nothing to stop, and opening it again has nothing to wait for.
- **The check follows the window's activation,** as the desktop app's `AppWindowActivated` does (from MAUI's
  `Window.Activated`). On Android that comes from the activity's resume: once when the app starts, and each time it
  comes back from another app. A mod's details page is a page of the same activity, so closing it raises nothing.

## Done (2026-12-08)

- **`InstalledModsCheckService`** (mobile app) starts the check in the background from `MainActivity.OnResume`: once
  when the app starts, and each time it comes back from another app. Android's own screens (the installer, a
  permission screen) pause the activity too, so the check also runs after them; that is harmless, as the check is
  quiet. No event is needed for it: the activity calls the service, as it does for Shizuku.
- **MuMu:** the app is not paused while another app is in front, but Android pauses and resumes it on the return, so
  the check runs then too (checked with a file manager and the game).
- **When the game's files cannot be reached:** the service says the installed mods' state is not known
  (`InstallStateUnknownChanged`), at once when Shizuku stops being ready, and runs the check again once it is. The
  library's cards follow that event; the library page no longer runs the check.
- **One check at a time:** `ModInstaller.VerifyInstalledAsync` starts a check only when none runs; a call while one
  runs waits for it and gets its result, and cancelling a call only stops its waiting. So the scan at the first start
  (`GameFileScanner`) keeps running the check first, and shares the app's check when both start together.
- **A library that opens while the check runs:** `ModInstaller.GetActivity` says what is being done to a mod right
  now, and a new card starts from it, hidden and not tappable until the check reaches its mod.
- **Closing a mod's details page** reads and checks nothing (fixed first, on its own, because reading the library
  again stopped the details page's slide-out partway).
- **Tests:** `SharedCheckTests` (a second call joins the running check; a caller that stops waiting leaves it
  running; a mod the check has yet to reach is being checked).
