# The card of a mod deleted on the mod server loses its picture while it is uninstalled

- **Status:** Open (bug)
- **Origin:** user, 2026-12-19 (Android app on MuMu)
- **Related:** [deleted-mod-stays-installed.md](deleted-mod-stays-installed.md)

## What

In the Android app's library, tapping a card that says "Deleted from mod server" uninstalls the mod, and the card then
leaves the library. Just before it goes, the card shows the large letter of a mod without a preview, and "Not fully
synced". It should keep its picture until it is gone.

## Why (read in the code, not traced yet)

`ModInstaller` ends the uninstall in two steps, and the library reads the mods again after each:

1. It stores "Not installed" and reports the change. The library starts to read the mods, and this one is still there.
2. `RemoveIfDeletedOnModServerAsync` removes the mod from the catalog, deletes its directory with the pictures, and
   reports the change again.

When the directory is deleted while the library is still busy with step 1, the library finds no picture and no files for a
mod it still shows. The read after step 2 then removes the card.

## Idea for the fix

For a mod that is deleted on the mod server, skip step 1: remove it at once and report one change. The library then never
reads it in between. When the app is closed halfway, the mod is still stored as "Uninstalling", which the next check
already handles.
