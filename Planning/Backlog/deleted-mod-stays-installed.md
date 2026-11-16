# A deleted mod stays installed in the game

- **Status:** Open: decided (2026-11-16), not built yet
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

- Option 1 (user, 2026-11-16): the Android app keeps a deleted mod while it is installed, with only Uninstall left, and
  the desktop app's delete dialog says that an installed mod stays in the game until it is uninstalled in the Android
  app.
