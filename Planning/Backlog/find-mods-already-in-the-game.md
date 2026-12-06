# Find mods that are already in the game

- **Status:** Built (2026-11-30) after the technical plan
  ([../Tasks/find-mods-already-in-the-game.md](../Tasks/find-mods-already-in-the-game.md)): the library check, the scan,
  the sending, the mod server's pending import, the desktop's download and review, the install check; the first-start
  scan and its card checked on MuMu; still to check: sending from MuMu and the desktop side in the Windows Sandbox
- **Origin:** user, 2026-11-16: when someone starts the Android app for the first time, mods may already be in the game
- **Related:** [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md),
  [game-hash-manifest-files.md](game-hash-manifest-files.md), [install-mods-on-the-phone.md](install-mods-on-the-phone.md),
  [../importer.md](../importer.md)

## What

The phone app only knows a mod is installed when it wrote the mod itself. Mods can be in the game before that:

- The user copied them in by hand or with another tool, before using the app, or later, beside it.
- The app installed them, but its data was cleared or the app reinstalled since, so its install states are gone.

The app then knows nothing about these files: the library shows its mods as not installed although the game shows
them, and the user cannot see which game files are modded at all, also when no library mod has them. Most people who
start using the suite will already have mods in the game.

## Proposal

Two checks, and a way to turn the modded files no library mod has into library mods.

### 1. Library mods that are already in the game

For each library mod that is not installed, its files are compared with the game's files: a file whose size matches
the mod's is hashed, and compared with the mod's SHA-256 (`ModFile`). This needs neither the game's hash lists nor the
mod's files on the phone (the catalog has the sizes and hashes), so it is part of the check of the installed mods
(`ModInstaller.VerifyInstalledAsync`), which runs each time the library opens. A mod that reaches the phone in a later
sync is found the next time the library opens.

A matching file that is the game's own does not count: mods sometimes include some of the game's files unchanged, and
those match on every phone. So the same read also gives the file's MD5, and a matching file counts only when the
game's hash lists do not name it with that size and MD5. The lists are read only when a check finds a matching file
(user, 2026-11-30: the suite's own data has no sizes or hashes of the game's files, and the phone's lists always fit its
game version).

- Every file of the mod matches: the mod becomes `Installed`.
- Only some of its files match: the mod becomes `BrokenInstall`. The installer already treats a broken install as
  holding its files, for conflicts and for uninstalling.
- In both cases the `InstalledModFile` rows are the mod's matching `ModFile` rows, so an uninstall deletes exactly the
  files that matched, and the game downloads its own again.

A file is only read when its size already matches a library mod, and only once: from then on its mod is installed and
checked as such.

Two mods with an identical file at the same path both match. That is no problem: an uninstall already keeps the files
another installed mod (or broken install) holds.

Found mods are marked quietly: the card shows the status, with no message.

### 2. The game's files that are not its own

The game's own hash lists (see [game-hash-manifest-files.md](game-hash-manifest-files.md)) name every file the game
has, with its size and MD5. The scan compares them with what is on disk:

1. Read the lists (`hashes*.csv` in the game's `files` directory, inside the directory the file reader may read).
2. List the whole `AssetBundles` tree with sizes, in one recursive `find` (the reader only lists one directory now).
3. A file with another size than its entry, or in no list, is not the game's own. A listed file that is missing is
   not a mod (the game downloads some files only when needed) and is left out.

No file content is read. It cannot find a mod with exactly the same size as the original; an MD5 of every file would,
but that reads every game file.

The files that are not the game's own, less those an installed library mod (or broken install) holds, are the modded
files the app knows nothing about.

File ownership is not used. It only tells "not the game's own" for files the app wrote, and files copied in with other
tools can carry the game's owner (see [mod-detection-via-file-ownership.md](mod-detection-via-file-ownership.md)).

### 3. Sending those files to the mod server to import

The modded files no library mod has become library mods through the importer the desktop app already has:

1. **The phone says what it found** (how many files, where by directory, for example "212 paintings", and how large)
   and offers to send them to the mod server. It never sends them without the user's yes: they can add up to
   gigabytes.
2. **The mod server keeps them as a pending import**, each file with its game path. It imports nothing itself. The
   upload is staged, like a mod's upload from the desktop app.
3. **The desktop app shows that files from the game are waiting**, and opens the import review with them. The
   importer already turns a dump of game files into mods: one per skin or picture (`MergedDumpRecognizer`), with the
   ship found from the bundles and a preview created from them. The user checks the mods and uploads them as usual.
4. **The next sync brings the new mods to the phone**, and check 1 marks them installed at once: their files are the
   ones in the game.

The phone remembers the files it sent (game path, size and hash) and offers only files it has not sent before, so a
file the user left out of the review does not come back at every scan. A sent file that changes in the game counts as
new.

This works at any time, not only at the first start: a mod copied into the game beside the app is found by the next
scan and can be sent the same way.

### Installing over a modded file the app does not know

An install overwrites the game's file at each of the mod's paths. When that file is one of the modded files no library
mod has, the app asks first, as it does when two library mods overlap: an uninstall later deletes the file so the game
downloads its own, and the modded file the user had is lost.

Built (2026-11-30) next to the overlap check (`ModInstaller.FindConflictsAsync`, which only looks at the library mods
in the catalog), as `ModInstaller.FindUnknownModdedFilesAsync`; one question names both. The install compares each file it would overwrite with the game's hash lists, the same way as the scan (size
against the entry, or in no list), and leaves out the files an installed library mod holds, which the overlap check
already covers. A file that is not there yet is no problem.

## Decisions (user, 2026-11-17)

- The scan runs at least at the first start.
- Found library mods are marked quietly.
- A mod that is only partly in the game becomes `BrokenInstall`.
- Two mods with an identical file at the same path both match.
- File ownership is not used; its item is closed as not pursued.

## Decisions (user, 2026-11-30)

- **Two checks:** library mods already in the game are found in the check of the installed mods, each time the library
  opens, without the game's hash lists (except to leave out a matching file that is the game's own, decided with the
  technical plan); the scan of the whole game with the hash lists finds the modded files no
  library mod has.
- **Those files are sent to the mod server to import**, after the user's yes, and imported through the desktop app's
  import review. Also after the first start, for mods copied in beside the app.
- **The phone remembers what it sent** and offers only files it has not sent before.
- **Sending the files to import is the import from Android**: it is what the phone does with the modded files no
  library mod has.
- **The scan of the whole game runs at the first start**, and when the user taps "Scan game files for unknown mods" in
  the settings. Not each time the library opens.
- **The scan and the sending show their progress** through the app's progress feature (`ProgressService`), as the
  installs and the check of the installed mods do.
- **An install checks the files it would overwrite** against the game's hash lists, as it checks for overlapping
  library mods, and asks first when one of them is a modded file no library mod has.
- **What the scan found shows on the home screen**, as a card that says how many files, where and how large, with
  "Send to mod server for import" and "Not now"; and in the settings, by the scan button. Not in the library, which
  has less room. While it sends, the card shows how many files are sent in place of its buttons.
- **The sent files can be offered again** from the settings, so the user can send them once more (user, 2026-12-01).
  Nothing is deleted or sent by that, so it asks nothing first.
- **The game's own layout files go with modded painting layers** (user, 2026-12-01), as reference files: no part of
  a mod and never remembered as sent; the desktop app's preview puts the mod's layers together with them, leaving out
  the layers the mod does not bring (not every layer has to be there: the layout with the most of them is drawn).
  The game's unchanged layers are not sent.
- **Sending is file by file, each staged:** when the connection drops, only the files not sent yet are left, as the
  phone remembers what it sent. The mod server keeps a pending import until the desktop app reviews it or the user
  discards it, with no time limit.
- **The desktop app downloads the pending files** into its data directory and imports that directory as usual. The
  mod server deletes the pending import once the review's upload is done. Cancelling the review keeps the files
  waiting, to be imported later (user, 2026-12-01); only Discard deletes them without an import.
- **All of it is built before the repository goes public**, sending included.

## Tried on MuMu (2026-11-30, read-only, as the shell user, the user Shizuku runs as on a phone)

- **The recursive listing:** `find AssetBundles -type f -printf "%P\t%s\n"` gives 60,263 files, 2.5 MB of text, in
  0.2 s on the device (2.1 s through adb, with the transfer). The hash lists together are 4.3 MB (59,778 entries).
- **What the scan finds on MuMu:** 3,489 files, 4.6 GB: 2,417 paintings, 476 painting faces, 95 dock cards, 10 Spine
  paintings and 6 Live2D models with another size than their entry, and 479 dock cards, 4 paintings and 2 empty
  files in a directory of the suite's own tests (`alm_prune`) in no list. One of the unlisted paintings is a mod's
  text file (`bulisituoer_3_rw-mesh.txt`), which the importer leaves out as unusable.
- **The game rewrites its hash lists at each launch:** all of them carried the time of the last launch, without an
  update. So the scan reads the lists as of the last launch; a file the game downloads after the scan is not
  mistaken for a mod, as long as the lists are read with the listing.
- **Deleting works for files of any owner:** every file and directory under `AssetBundles` is group-writable for
  `ext_data_rw`, which the shell user is in. The modded files on MuMu belong to the game's user (10050), a file
  manager's (10047) and root (from the suite's own tests through Shizuku as root).
