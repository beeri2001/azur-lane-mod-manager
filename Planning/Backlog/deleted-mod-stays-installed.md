# A deleted mod stays installed in the game

- **Status:** Open: the nicest way to fix it is still to be worked out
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
