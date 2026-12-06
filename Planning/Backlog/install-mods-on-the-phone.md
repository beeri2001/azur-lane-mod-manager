# Install and uninstall mods on the phone

- **Status:** Done. Built, tested (including a real-bundle test on MuMu) and committed 2026-09-26/27 (`5340d68`); the
  game-installed and game-running guards were built afterwards as their own backlog items, see "Still open" below.
- **Origin:** user, 2026-09-26 ("lets have the app actually manage installation of mods in Azur Lane", the main feature of the suite)
- **Related:** [mod-groups.md](mod-groups.md), [mobile-mod-wrapper-class.md](mobile-mod-wrapper-class.md),
  [dont-write-while-game-running.md](dont-write-while-game-running.md), [importer-real-world-problems.md](importer-real-world-problems.md),
  [game-hash-manifest-files.md](game-hash-manifest-files.md), [../mobile-api-contract.md](../mobile-api-contract.md),
  [../domain-model.md](../domain-model.md), the Shizuku reader and writer (`AzurLaneModManager.MobileApp.ShizukuAccess`)

## What

The phone app (`ModInstaller`) writes a synced mod's files into the game's files (through Shizuku) and takes them out
again, and knows what is installed. The file access it builds on was proven earlier with a real mod written by hand; this
is the installer itself, the handling of mods that overlap, the check of what is really installed, and starting it from
the library.

## Decisions (user, 2026-09-26)

1. **The install state is the phone's own.** The Api and the desktop app have no say over which mods are installed: no
   desired-state endpoint, no report back to the Api, no toggling from the desktop app. This replaces the desired-state and
   reconcile-report parts of [../mobile-api-contract.md](../mobile-api-contract.md) and the corresponding part of
   [../domain-model.md](../domain-model.md)'s "Install state" (both corrected 2026-09-27); an Api round trip is not planned.
2. **Uninstall deletes the mod's files and lets the game repair itself** (the game downloads its own genuine bundle again,
   verified with real mods on MuMu, see "Real-bundle test" below). No backups of the original files.
3. **A mod that targets a game file another installed mod already replaces** is installed after a confirmation, and the other
   mod becomes not installed (its files that the new mod does not overwrite are deleted).

## UX decisions (user, 2026-09-26, after the first version worked)

4. `ModInstallStatus` has two extra values, **Installing** and **Uninstalling**, shown on the card as feedback while a
   change is in progress (and used to detect an install/removal the app was closed in the middle of, which becomes
   Broken install the next time the library opens).
5. **No confirmation popup.** Tapping a mod's card just swaps it between installed and not installed. A problem (not
   fully synced, an overlap with an installed mod, or a failure) opens the **mod-details page** with the problem shown,
   instead of a dialog - decision 3's confirmation is this page's "Replace ... and install" button, not a popup.
6. A small button on every card opens the mod-details page regardless of state, for more information later.
7. A mod that is not fully on the phone gets its own card state, **Not fully synced** (computed from what is on disk,
   not stored), and is not offered for install; this also applies to a mod's own automatic re-check (below).
8. The library's own periodic check of what is really installed hides the status chip entirely while it runs (no
   "Checking" text flashing on open), for every mod together at the start, each one revealing again as its own check
   finishes. `ModInstaller` reports only a fact, `ModInstallActivity` (`None`/`Checking`/`CleaningUp`), through
   `ModInstallProgressChanged`; the view model alone turns that into a colour, text, and whether the chip shows at
   all - the service carries no UI text and makes no display decision. Checked afterwards for the same pattern in
   the app's other services (`ModSyncService`, `MobileApiDiscovery`, `ShizukuService`, `ThemeService`,
   `GameLauncher`); all already report a plain enum and, where they also carry a message string, only interpolate
   it into a sentence rather than branch on it - `ModInstaller` was the only place with the smell.
   A card does not react to taps until the check is done with its own mod (user, 2026-12-06): until then the stored
   state may be about to change, and the hidden chip does not say which way a tap goes. The card comes back once the
   list has read the mod's new state (`ModListItem.IsBeingChecked`).

## How it works (built)

- **Install:** refuses when the mod is not fully synced, or when it would replace files an installed mod already uses
  (unless told to replace). Each file is written from the phone's copy to its game path, and its SHA-256 is checked
  where it is (hashed through Shizuku, so the file is not read back); a failure deletes what this attempt wrote and the mod goes back to Not installed (or Broken install if even
  that fails).
- **Uninstall:** deletes each of the mod's files (idempotent); a failure halfway leaves Broken install and can be
  repeated.
- **Check what is really installed:** for each installed mod, compares the game's files with the mod's hashes (the
  directory listing's size first, a hash only when the size matches). A changed or missing file means "No longer
  applied". Runs whenever the library page opens.
- **Per-mod locking, not a single gate (2026-09-27 redesign):** each mod has its own `SemaphoreSlim`, created on first use and
  entered with a 5-second timeout (`ModInstallException` on timeout, so a busy mod fails fast instead of hanging). Installing
  a mod that replaces conflicts locks the mod's id and every conflict's id together, sorted before entering, so two installs
  that need overlapping mods can never deadlock. Two unrelated mods can install/uninstall at the same time; only operations on
  the *same* mod (or mods that conflict) are serialized. `VerifyInstalledAsync` takes no lock of its own: a mod actually
  Installing/Uninstalling is checked for "is its gate still held" instead - held means it is genuinely busy (left alone), free
  means the app was closed mid-way (marked Broken install) - so one mod's active install never blocks the check for every
  other mod. Since 2026-11-17 the check takes several mods at once, as many as half the processors; since 2026-12-06
  it takes them in groups of up to 20 mods, whose files are hashed in one command, and several groups at once. A mod's gate is forgotten (not held ones, just the dictionary entry) when a sync removes it from the catalog,
  via a new `ModCatalogChanged` event (`AddedMods`/`ChangedMods`/`RemovedMods`, published by `ModSyncService` as soon as the
  catalog itself is updated, before the sync's downloads even start).
- **Started from the library:** tapping a card installs, uninstalls, or opens the details page on a problem; a small
  button on every card opens the details page directly. Each card has its own select command (`ModListItem.CardTapCommand`),
  so a double-tap on the same card cannot start a second install/uninstall for it, without blocking any other card - verified
  on MuMu by tapping two different large mods back to back and seeing both show "Installing" at the same time.
- **The catalog database needed WAL mode:** once installs/uninstalls and `VerifyInstalledAsync` could genuinely write at the
  same time, `SQLite Error 5: database is locked` showed up on a real device (not reproducible on desktop - the collision
  window is too small on a fast local SSD). Fixed in `ModCatalogDatabase`/`ModCatalogServiceCollectionExtensions`: WAL journal
  mode (turned on once, persists in the database file) plus a 5-second `Default Timeout` (SQLite busy-timeout) on the
  connection string. No extra in-process write lock was needed on top of that. (2026-10-06: the timeout turned out to
  shorten the library's own 30-second retries rather than add them, and was removed again; WAL mode was the real fix, see
  [sqlite-default-timeout-shortens-retries.md](sqlite-default-timeout-shortens-retries.md).)

## Real-bundle test (2026-09-27)

Before committing, per the user's requirement, tested with two real mods (not the `alm_probe` scratch directory): the
Amagi(CV) "Throne of Fallen Petals" live2d skin and a freshly downloaded login screen (`login_260924`), imported through
the actual importer, installed and uninstalled through the app's own UI on MuMu. Both verified byte-for-byte on-device
(`adb sha256sum`, `root`-owned confirming Shizuku wrote them) and **confirmed visually correct in-game** by the user
(both the skin and the login screen). Backed up both genuine files first and confirmed the game restored them exactly
after uninstalling. Found along the way: `AssetBundles/loadingbg/` holds several dated/rotating login variants (see
[importer-real-world-problems.md](importer-real-world-problems.md)), and Azur Lane keeps its own hash-manifest CSVs
(see [game-hash-manifest-files.md](game-hash-manifest-files.md)).

## Still open

- `Mod.InstallState` still lives in the shared model and the Api's own catalog carries an unused copy of the table
  (a mapping detail, not a second source of truth) - a phone-only type would be cleaner, not done.
- Grouping and group installs: [mod-groups.md](mod-groups.md).
- A wrapper class around `Mod` for the mobile app's own per-mod facts, if a fourth one shows up: [mobile-mod-wrapper-class.md](mobile-mod-wrapper-class.md).
