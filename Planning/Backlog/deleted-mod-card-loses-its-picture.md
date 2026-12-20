# The card of a mod deleted on the mod server loses its picture while it is uninstalled

- **Status:** Done (2026-12-20): the card keeps its picture until it is gone
- **Origin:** user, 2026-12-19 (Android app on MuMu)
- **Related:** [deleted-mod-stays-installed.md](deleted-mod-stays-installed.md)

## What

In the Android app's library, tapping a card that says "Deleted from mod server" uninstalls the mod, and the card then
leaves the library. Just before it goes, the card shows the large letter of a mod without a preview, and "Not fully
synced". It should keep its picture until it is gone.

## Why (read in the code)

`ModInstaller` ended the uninstall in two steps, and the library reads the mods again after each:

1. It stores "Not installed" and reports the change. The library starts to read the mods, and this one is still there.
2. `RemoveIfDeletedOnModServerAsync` removes the mod from the catalog, deletes its directory with the pictures, and
   reports the change again.

When the directory is deleted while the library is still busy with step 1, the library finds no picture and no files for a
mod it still shows. The read after step 2 then removes the card.

The same can happen one step earlier: the library also reads the mods when the uninstall begins, and a mod with few files is
gone before that read is done.

## The fix

- For a mod that is deleted on the mod server, step 1 is skipped: it is removed at once, with one change reported. When the
  app is closed halfway, the mod is still stored as "Uninstalling", which the next check already handled.
- A card that is already shown keeps its pictures once its mod is deleted on the mod server, and so stays "fully synced".
  Nothing new comes in for such a mod, so there is nothing to look up again.

## Checked

- A test goes through the changes that are reported: first "Uninstalling", then the mod is gone.
- MuMu, frame by frame: the card says "Uninstalling" with its picture, and then leaves.
