# How fast the library's check is on a phone

- **Status:** Done (2026-12-06): the game's files are hashed on the Shizuku side, many mods' files per command
  (`ccf96cd`, `64a8a8b`); skipping the files that did not change is not needed for now (user)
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

## Timed on a real phone and on MuMu (2026-12-06)

With a library of over 500 mods synced to a real phone and **none of them installed**, the check was quick, after a
fresh start of the app and when the library opened again. Only a handful of mods had a file of the right size in the
game, so it hashed little; listing the game's files took the largest part.

With **every mod in the game**, the check took long on both MuMu and the phone: the first time, when it finds the mods
in the game, and again on every later open, after a fresh start or not. The phone was slower than MuMu.

## Where the time goes

Measured on the phone with every mod installed:

- Listing the game's directories and the catalog writes take next to nothing.
- Hashing the files takes about a tenth of the time.
- The rest is getting the files' bytes into the app. `ShizukuAzurLaneFileReader.OpenReadAsync` starts a new `cat`
  process through Shizuku for every file and streams its bytes back over a pipe: starting the process is about a third
  of the time, the transfer more than half.

The same files, read and hashed directly in the phone's shell (`sha256sum`, a few at a time), took a small part of the
time the app needed. So neither the storage nor the hashing is the limit; the way the files travel through Shizuku is.

## To do

1. **Hash on the Shizuku side (done).** Run one command over many files at once (`sha256sum`, and `md5sum` where
   finding a mod in the game needs the MD5 for the game's hash lists) and read back only the hashes. No file's bytes
   cross the pipe, and far fewer processes start. This speeds up every case, also the first check that finds mods in
   the game, and the check stays as exact as it is now.
2. **Skip the files that did not change.** Keep each file's size and modified time when it is installed or checked, and
   hash it again only when one of them changed. An open of the library then costs about as much as listing the
   directories. This needs a migration of the mod catalog, and it trusts the modified time the game's files report.
   **Not needed for now** (user, 2026-12-06): with step 1 the check is fast enough.

## Open points

- Whether the listing already gives the modified time, or a second command is needed for it (for step 2, if it is ever
  built).
- Answered by step 1: one command takes the files of a group of up to 20 mods, and a file that went away between the
  listing and the hashing counts as not in the game.
