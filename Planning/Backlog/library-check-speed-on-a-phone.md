# How fast the library's check is on a phone

- **Status:** Open (2026-12-06)
- **Origin:** user, 2026-12-06, testing finding mods that are already in the game on MuMu: with a library of over 500
  mods, the check the library runs when it opens took long
- **Related:** [find-mods-already-in-the-game.md](find-mods-already-in-the-game.md),
  [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## What

When the library opens, `ModInstaller.VerifyInstalledAsync` checks every installed mod against the game's files and looks
for library mods that are in the game although the app did not install them. Since finding mods in the game it also reads
and hashes every game file that has the size of a library mod's file, and it checks broken installs again.

On MuMu, which has far less to work with than a phone, the check took long with a large library. While it runs, the
cards hide their state chips.

## Open points

- Time the check on a real phone with a large library, after a fresh start of the app and when the library opens again.
- Only if it is slow there: find where the time goes (listing the directories, reading and hashing the files, the
  catalog writes) and decide what to change.
