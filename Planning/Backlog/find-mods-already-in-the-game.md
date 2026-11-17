# Find mods that are already in the game

- **Status:** Designed (2026-11-17), with the user's decisions; open: what the app does with modded files no library
  mod has; not built
- **Origin:** user, 2026-11-16: when someone starts the Android app for the first time, mods may already be in the game
- **Related:** [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md),
  [game-hash-manifest-files.md](game-hash-manifest-files.md), [install-mods-on-the-phone.md](install-mods-on-the-phone.md)

## What

The phone app only knows a mod is installed when it wrote the mod itself. Mods can be in the game before that:

- The user copied them in by hand or with another tool, before using the app.
- The app installed them, but its data was cleared or the app reinstalled since, so its install states are gone.

The app then knows nothing about these files: the library shows its mods as not installed although the game shows
them, and the user cannot see which game files are modded at all, also when no library mod has them.

## Proposal

### Find the game's files that are not its own

The game's own hash lists (see [game-hash-manifest-files.md](game-hash-manifest-files.md)) name every file the game
has, with its size and MD5. A scan compares them with what is on disk:

1. Read the lists (`hashes*.csv` in the game's `files` directory, inside the directory the file reader may read).
2. List the whole `AssetBundles` tree with sizes, in one recursive `find` (the reader only lists one directory now).
3. A file with another size than its entry, or in no list, is not the game's own. A listed file that is missing is
   not a mod (the game downloads some files only when needed) and is left out.

No file content is read, so the scan costs two reads: the lists and the listing. It cannot find a mod with exactly the
same size as the original; an MD5 of every file would, but that reads every game file, so at most it is something the
user starts.

File ownership is not used. It only tells "not the game's own" for files the app wrote, and files copied in with other
tools can carry the game's owner (see [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md)).

### Match those files to library mods

The catalog holds every mod file's target path, size and SHA-256 (`ModFile`). For each mod that is not installed:

- Every file of the mod is among the files that are not the game's own, with the mod's size: hash those files, and when
  every hash matches, the mod becomes `Installed`.
- Only some of its files match: the mod becomes `BrokenInstall`. The installer already treats a broken install as
  holding its files, for conflicts and for uninstalling.
- In both cases the `InstalledModFile` rows are the mod's matching `ModFile` rows, so an uninstall deletes exactly the
  files that matched, and the game downloads its own again.

A file is only read when its size already matches a library mod, and only once: from then on its mod is installed and
checked as such. A mod does not need its files on the phone (not fully synced) to be matched, since the catalog has
the hashes.

Two mods with an identical file at the same path both match. That is no problem: an uninstall already keeps the files
another installed mod (or broken install) holds.

Found mods are marked quietly: the card shows the status, with no message.

### What is left: modded files no library mod has

The files that are not the game's own and that no library mod matched are modded files the app knows nothing about.
The app can tell the user how many there are and where (by directory, for example "212 paintings"), and could offer to
remove them so the game downloads its own again.

### When it runs

At least at the first start, once the first sync has brought the library. Whether it also runs later (for example in
the library check, `ModInstaller.VerifyInstalledAsync`, which runs each time the library opens) is not decided.

## Decisions (user, 2026-11-17)

- The scan runs at least at the first start.
- Found library mods are marked quietly.
- A mod that is only partly in the game becomes `BrokenInstall`.
- Two mods with an identical file at the same path both match.
- File ownership is not used; its item is closed as not pursued.

## Open

- Whether the scan also runs after the first start, and when.
- What the app does with the modded files no library mod has: where it shows them (a page of their own, the settings,
  a message), and whether it offers to remove them.

## To try on MuMu before building

- A recursive listing of `AssetBundles` through Shizuku: how large its output is, and that the reader handles it.
- When the game rewrites its hash lists (at launch, after an update), so the scan does not take the files of an update
  that is half downloaded for mods.
- Deleting a game file through Shizuku that another app's user owns (a file copied in with a file manager), so the
  uninstall of a found mod and the removal of unknown modded files work. Overwriting files owned by the game's own user
  already works.
