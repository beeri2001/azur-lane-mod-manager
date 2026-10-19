# Check that a game file is a Unity bundle

- **Status:** To do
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

## Open

- Whether the one file that did not start with `UnityFS` is a game file at all.
