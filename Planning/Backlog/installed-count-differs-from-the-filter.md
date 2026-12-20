# The home page counts installed mods that the library's "Installed" filter does not show

- **Status:** Done (2026-12-20): the "Installed" filter shows every installed mod
- **Origin:** user, 2026-12-19 (Android app on MuMu)
- **Related:** [deleted-mod-stays-installed.md](deleted-mod-stays-installed.md)

## What

The Android app's home page said "2 installed" on the mod library's card, but the library showed no mods with the filter on
"Installed".

## Why

Both mods were installed, and deleted on the mod server.

- The home page (`MainViewModel.RefreshLibraryCountsAsync`) counts every mod whose stored install state is `Installed`.
- The library shows one status per mod (`ModListItem.DescribeStatus`), and the filter goes by that status. A mod deleted on
  the mod server says "Deleted from mod server", whatever its install state, and an installed mod with a newer version on
  the mod server says "Update available". The "Installed" filter shows neither.

## The fix

The "Installed" filter shows every installed mod: it also lets the other two through, as they are in the game. The cards keep
their own status, and both mods also still show under that status. Counting only what says "Installed" on the home page was
the other option, but that count would leave out mods that are in the game.

While the game's files cannot be reached every card says its state is not known, and the filter then shows none of them, as
before; the home page still shows the last known count.

Checked on MuMu: "2 installed" on the home page, and the same two mods with the filter on "Installed".
