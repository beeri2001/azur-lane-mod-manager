# Mod detection via file ownership

- **Status:** Not pursued (user, 2026-11-17): finding mods already in the game uses the game's hash lists instead,
  since ownership misses files copied in by other tools (see
  [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md))
- **Origin:** observed on MuMu, 2026-09-22

## What

A bundle's file owner differs depending on who last wrote it (observed on MuMu, several samples):

- The game's own files, including a bundle it auto-repaired itself, are owned by the game's own app user (`u0_a50` on
  MuMu).
- Every file our app has written through Shizuku is owned by whatever Shizuku itself runs as: `root` on MuMu (rooted
  Shizuku), `shell` on the user's phone (adb-started Shizuku). Never the game's own uid.

**Feature idea:** use the file owner as a cheap "is this bundle modded" check. A bundle that is not owned by the game's own
app uid is very likely modded, with no hash database or reference copy needed. It could power a "which files are currently
modded" scan across the whole `AssetBundles` tree.

## Not built

`AzurLaneFileEntry` has only `Name`, `FullPath`, `IsDirectory` and `Length`, no owner. It needs either a new field on the
listing (the `find -printf` command needs `%u` added to its format, see `Docs/shizuku-file-commands.md`) or a separate
`stat`-based lookup.

## Caveats

- It tells you "not vanilla", not what changed or which mod wrote it.
- It depends on Shizuku's own uid never matching the game's app uid: true for root (MuMu) and shell (the phone) so far;
  re-check if Shizuku ever runs some other way.
- If anything else resets a file's ownership back to the game's uid without changing its content (for example a root
  `chown`), the signal would be wrong.
- **A file copied by other means can carry the game's owner** (found 2026-10-16 on MuMu): a painting from a mod pack
  copied onto MuMu on 2026-09-15 is owned by the game's own user, and an icon from the same copy by another app's user.
  So ownership only reliably flags files our app wrote. The game's own hash lists do not have this gap (see
  [game-hash-manifest-files.md](game-hash-manifest-files.md)).
- No feature waits on this (2026-10-16): it would make the check of the installed mods cheaper, or power a scan for
  modded files, both of which the hash lists can do too.
- The game's own app uid has to be discovered per install (`u0_a50` on this MuMu instance; not necessarily the same on
  every device or user slot).

Related: the game re-downloads a fresh (not restored) bundle when one goes missing, which is also why a repaired file is
owned by the game.
