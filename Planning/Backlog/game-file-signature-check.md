# Check that a game file is a Unity bundle

- **Status:** Done (2026-10-21)
- **Origin:** user, 2026-10-19, while testing the desktop app's mod editing (a png was taken as a game file's
  replacement)
- **Related:** [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md),
  [game-file-from-bundle-contents.md](game-file-from-bundle-contents.md)

## What

The desktop app takes any file as a game file: Replace, Choose files and a drop on a mod's details page accept an
image or a text file just as well, and the import takes any file in a game directory. The mod server then stores it as
the game file, and a phone would write it into the game.

Game files are Unity asset bundles, which start with the bytes `UnityFS`: of the 19,698 files in the user's mod
collection (images and text left out), all but one did (checked 2026-10-19). A file that does not start with them is
not taken:

- on the details page, replacing or adding it is refused with a message naming the file;
- in the import, the file is marked as a problem in the review.

Both use one shared service that reads the first bytes of a file (user, 2026-10-19: "Eventually both (using a shared
service)"). The user expects the check to read the bundle itself in the end, once the apps can
([game-file-from-bundle-contents.md](game-file-from-bundle-contents.md)); the signature is the first step. The mod
server keeps only a file's content under its game file's name, not the name or extension of the file it came from, so
once a replacement is saved nothing shows what it was (a png replacing a bundle was found that way, 2026-10-19).

## Done

`UnityBundleSignatureChecker` reads a file's first seven bytes and tells whether they are `UnityFS`; nothing else of
the bundle is read. It is the first code of `AzurLaneModManager.Bundles` (user, 2026-10-21), the shared project for
reading the game's bundles, which the research into their contents builds on.

- **The details page:** Choose files and a drop add only the bundles among the files, and say which files were not
  added because they are not game files; Replace refuses a file that is not one, with a message naming it. A file
  that cannot be read is left to the save, which reports it as unreadable. Changed 2026-10-22: the page reads the
  bundle itself now; a file that is not a bundle, is damaged or cannot be opened is listed as a row of its own with the
  problem, without a message, and keeps the mod from being saved until it is removed; Replace is gone
  ([game-file-from-bundle-contents.md](game-file-from-bundle-contents.md)).
- **The import review:** when the review opens, its files are checked in the background, and the Upload button waits
  until that is done. A mod with a file that is not a bundle gets the problem `ModReviewProblem.FileNotBundle`, and the
  file's line says "not a game file". The result is kept on the `ReviewedMod` (`NotBundlePaths`), not in the proposal,
  so the failed uploads' database is unchanged, and the files of a mod reviewed again after a failed upload are checked
  again. A file that cannot be read is
  left to the upload, which reports it as unreadable. Changed 2026-10-22: the importer's planner reads every bundle
  itself, and leaves a file that is not a usable bundle out of its mod, with the reason, before the review opens; the
  review's own check is gone ([game-file-from-bundle-contents.md](game-file-from-bundle-contents.md)).

## Open

- Whether the one file that did not start with `UnityFS` is a game file at all.
