# Small touches to the desktop app's mod details page

- **Status:** Done (2026-11-09); opening the directory of a mod server on another machine is an idea for later
- **Origin:** user, 2026-11-09
- **Related:** [small-mobile-ui-touches.md](small-mobile-ui-touches.md)

## What

Two changes to the mod details page, seen in the desktop app.

- **The included files' rows were too tall.** A file whose row fit on one line still took the height of two lines.
- **An "Open in Explorer" button**, like the one the import review has for a mod's source directory, here opening the
  mod's directory.

## Done (2026-11-09)

- **One-line rows are as high as their text.** The remove "X" on each game file and unused file row asked for a 30-high
  box, which set the row's height; it now reaches into the row's padding, so its click area stays the same.
- **"Open in Explorer" next to the files' title** opens the mod's directory in the library (a card of its own was tried
  first; the button belongs with the files, user). The Api tells where it is (`GET /mods/{modId}/directory`: the path
  and the Api's machine name), and the button shows only when that machine is this PC. Each click asks again, since a
  new name moves the directory.

- **The mobile app's details page needs neither (user).** Its file rows are a selectable path with no remove button, so
  they are already as high as their text, and the phone cannot open a directory on the mod server's machine.

## Later, if wanted

- **A mod server on another machine:** the button stays hidden. If the Api's data directory is shared on the network (a
  Windows share, or Samba on a Pi), a setting for the share's address could let the button open the mod's directory
  there.
