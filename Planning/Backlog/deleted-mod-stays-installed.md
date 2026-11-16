# A deleted mod stays installed in the game

- **Status:** Done (2026-11-16): the Android app keeps a deleted mod while it is installed, with only Uninstall left; tested on MuMu
- **Origin:** user, 2026-11-14, found in the second text review ([review-all-texts.md](review-all-texts.md))
- **Related:** [install-mods-on-the-phone.md](install-mods-on-the-phone.md), [import-and-remove-through-the-api.md](import-and-remove-through-the-api.md),
  [../domain-model.md](../domain-model.md) ("Install state")

## What

When a mod is deleted in the desktop app while it is installed in Azur Lane, the Android app's next sync removes it from
its library and its storage (`ModSyncService`), but the mod's files stay in the game.
After that, the Android app no longer knows the mod, so there is nothing left to uninstall it with.

The desktop app's delete dialog says the mod is deleted "from the Android app when it syncs next", which is true for
its library, not for the game.

## To work out

What the nicest way is, for example:

- the sync uninstalls a deleted mod that is installed (it may need Shizuku, and Azur Lane must not be running);
- the Android app keeps a deleted installed mod as "deleted on the mod server", with only Uninstall left;
- the desktop app warns when deleting, if it can know a mod is installed somewhere (it cannot today: the install state
  is the Android app's alone).

## What the code does today (looked at 2026-11-16)

- The sync (`ModSyncService.UpdateLocalCatalogAsync`) removes every mod the mod server no longer has: its row in the
  Android app's catalog (with its install state) and its directory in the app's storage. It does not look at the install
  state.
- Uninstalling does not need the mod's own files: `ModInstaller` deletes the files the install wrote, from the install
  state's record of them (`InstalledModFile`). It does need the mod's row (it sets the install state as it goes),
  Shizuku, and Azur Lane closed.
- The sync starts by itself as soon as the mod server is found, so at that moment Azur Lane may be running and Shizuku
  may not be ready.

## Options

1. **The Android app keeps a deleted mod while it is installed.** The sync removes its files from the app's storage but
   keeps its row while the install state is anything but "Not installed", marked as deleted on the mod server. Its card
   says so and only offers Uninstall; after the uninstall the row goes too.
   Works whatever the state of the game and Shizuku at sync time. Needs a "deleted on the mod server" mark that only the
   Android app stores, and the card's text and actions for it.
2. **The sync uninstalls it.** Only works when Shizuku is ready and Azur Lane is closed; otherwise it needs option 1 as
   a fallback anyway, and it writes in the game during a sync that started by itself, which the user did not ask for.
3. **The desktop app warns.** Not possible without the Android app reporting its install state to the mod server, which
   the decision of 2026-09-26 rules out ([../domain-model.md](../domain-model.md), "Install state").

## Decided

- Option 1 (user, 2026-11-16): the Android app keeps a deleted mod while it is installed, with only Uninstall left.
- The desktop app's delete dialogs say only what happens on the mod server, not what the Android app does: the user
  sees that in the Android app itself (user, 2026-11-16).
- The card's status has a colour of its own, more red than "no longer installed" (user, 2026-11-16).

## Built (2026-11-16)

- `ModInstallState.IsDeletedOnModServer`, a column of the catalog's install states (migration
  `AddIsDeletedOnModServer`); only the Android app sets it (`ModCatalogStore.TryMarkDeletedOnModServerAsync`), and
  only while the stored install state says the mod may be in the game, so an uninstall during the sync wins.
- The sync keeps a mod the mod server no longer has while its install state is anything but "Not installed": it marks
  it and reports it as changed, not removed, and leaves it alone on later syncs. Unlike the first idea above, it keeps
  the mod's files and pictures too, so the card still shows its picture; they go with the mod.
- Uninstalling a marked mod removes it from the catalog and its directory from the app's storage, also when another
  mod's install takes it out as a conflict. A failed uninstall keeps it, as a broken install that is still marked.
- A marked mod can be uninstalled in any state, so uninstalling became safe for all of them: it leaves the paths
  another mod's files may be at alone (after a game update replaced a file, another mod can be installed there),
  deletes nothing for a mod that is not installed, and does nothing for a mod that is no longer in the catalog. The
  library's check marks a mod "no longer applied" or a broken install only while it is free and still in that state.
- The card's status is "Deleted from mod server" (a longer text took two lines on the card), in a red-orange of its
  own (`AppPalette.Status.Deleted`), whatever its install state; tapping the card or the details page's button
  uninstalls it, and the details page closes once it is gone.
- The desktop app's delete dialogs (the library's and the mod's details) no longer mention the Android app: they say
  that the mod and its files are deleted from the mod server.

Tested on MuMu: the migration ran on the app's existing catalog; a mod installed and then deleted on the mod server
stayed after the sync ("1 changed") with its card's status and only Uninstall on its details page; uninstalling it
closed the page and removed it from the library and the app's storage.
