# Don't write or delete mod files while Azur Lane is running

- **Status:** Done
- **Origin:** user, 2026-09-27 ("if Azur Lane is running, I don't know if it is safe to replace bundles. Maybe we should
  make sure we don't write/delete any files to Azur Lane while Azur Lane is running")
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [rule-never-stop-azur-lane-from-the-app.md]
  (memory: the app may open the game, but must never stop/kill it)

## The concern

The game may have a bundle file open (memory-mapped or otherwise) while it runs. Replacing or deleting that file from
underneath a running process could behave unpredictably: at best the game just keeps using its old in-memory copy until
restarted, at worst something worse (a crash, a half-read asset, undefined behaviour depending on how the engine opened the
file). This is unverified either way; only tested so far with the game closed.

## Options for the installer

1. **Refuse to install/uninstall while the game is running**, with a clear message asking the user to close it first. Needs a
   way to check whether the game process is running (Shizuku can likely do this, similar to how the reader/writer already
   reach the game's files).
2. **Detect it but only warn**, letting the user proceed anyway.

Given the app may open the game (`IGameLauncher`) but must never stop it (existing rule), option 1 (refuse and ask the user
to close it themselves) fits best - the app already never kills the game itself.

## Done (2026-09-27)

Option 1, built: `IAzurLaneGameProcessChecker` (Core), implemented by `AzurLaneGameProcessChecker_Shizuku`
(`MobileApp.ShizukuAccess`), runs `pidof <package>` through Shizuku's privileges (exit 0 with a pid = running, exit 1 =
not) - an ordinary app cannot see another app's running processes on modern Android, so this needed Shizuku the same way
the file reader/writer do. `ModInstaller.InstallAsync`/`UninstallAsync` both call a new `EnsureGameIsNotRunningAsync`
right after the existing "is it installed" check and before touching any game file; it throws the new
`RequiresAzurLaneClosedException` ("Close Azur Lane before installing or uninstalling mods.") when the game is running,
or wraps a failed check itself into a `ModInstallException`. `ModListViewModel`/`ModDetailsViewModel` show it the same
way as the other install-guard exceptions. Verified on MuMu: install while the game is closed succeeds normally;
launching the game (via adb, never through the app) then tapping to uninstall shows the message and leaves the mod
untouched (still "Installed"); closing the game again lets the uninstall go through.

Verified again on the real phone (2026-09-27), against the genuine Azur Lane client rather than MuMu's copy: `pidof`
correctly detects the real game process through Shizuku running as `shell` (non-root, unlike MuMu's root Shizuku),
confirming the check works under both privilege levels. With Azur Lane launched via adb, tapping an installed mod's
card opened Mod details and showed "Close Azur Lane before installing or uninstalling mods." with the mod left
"Installed"; closing Azur Lane (adb force-stop) then let the same uninstall go through normally.

While fixing the wording of this message the user caught the underlying design smell - the message itself
(`RequiresAzurLaneClosedException`'s `.Message`) is UI copy authored inside `ModInstaller`, shown directly in the UI;
recorded separately as [exception-messages-shown-in-ui.md](exception-messages-shown-in-ui.md) (deferred, not part of
this item).

Changed 2026-10-16: a process of the game that Android started in the background, without the game being opened,
no longer counts as running; `dumpsys activity processes` tells it apart (see
[game-running-check-background-process.md](game-running-check-background-process.md)).

## Still open

- Whether replacing/deleting a bundle while the game is running is actually unsafe in practice was never confirmed
  either way (see "The concern") - refusing it entirely sidesteps needing to know, which was the point of option 1.
- The game may be installed but not running, yet its data directory still not exist until it has been started once - not
  this item's concern (see the same open point on [validate-azur-lane-is-installed.md](validate-azur-lane-is-installed.md)).
