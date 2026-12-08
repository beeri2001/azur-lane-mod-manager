# The library's check runs with the app, not with the library page

- **Status:** Open (2026-12-06)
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

## Open points

- **A library that opens while the check runs:** its cards are created after the check hid every chip, so they would
  show their chips and react to taps while their mods are still to be checked. The cards need to know which mods the
  running check has yet to reach (for example from `ModInstaller`), and start hidden and not tappable for those.
- **The scan at the first start** (`GameFileScanner`) runs the check first. At the first start the app's own check and
  the scan's would both run: the scan should use the app's check, or the app's check should leave the first start to
  the scan.
- **Where the event lives:** the mobile app's own, or one event both apps share in the shared UI project.
- **MuMu:** when Shizuku opens on top of the app there, the activity is not paused and resumed, only its window focus
  changes (`MainActivity` refreshes Shizuku on both for that). Check whether coming back from a file manager or the
  game resumes the activity on MuMu. Focus alone is no good to follow: it also changes when the notification shade
  opens.
- **Android's own screens** (the installer, a permission screen) also pause the activity, so the check runs after them
  too. That looks harmless, as the check is quiet.
- **When the game's files cannot be reached** (Shizuku not ready): the check runs once Shizuku is ready again, as the
  library does now, but from the app.
