# Keep the scroll position when the library reloads

- **Status:** Done (2026-09-26)
- **Origin:** noted while doing [reload-library-after-sync.md](reload-library-after-sync.md), 2026-09-25; user: "yes, that is a good change", and the design of the self-updating card is the user's idea

## What

When the library reloaded (after a sync, when the page appeared again, and on every search or filter change), the list was
cleared and filled again, so the scroll position was lost.

## Done

- **The list is updated in place** (`ModListViewModel.ShowMatches`, since 2026-10-17 the shared `FilteredItems.Show`): a card that is no longer shown is removed, a card that is
  new (or now matches the filters) is inserted where it belongs, and every other card is not touched. Identical lists cause no
  change at all, so reopening the page or picking the filter that is already chosen leaves the list where it is.
- **A card updates itself.** `ModListItem` wraps the mod it shows (`ModListItem(Mod mod, string? previewPath)`) and is an
  `ObservableObject` (a new small base class in the Mvvm project, which `ViewModelBase` now derives from). When a reload finds
  a mod the list already has, it calls `ModListItem.Update(mod, previewPath)` on the existing card: everything the card shows
  is worked out again, and only the properties whose value changed tell the page. So a changed mod (renamed, new status, a
  preview that arrived, replaced or was removed) changes the card's bindings in place, without the card being rebuilt or
  blinking. Only a new mod gets a new card.
- Checked with a throwaway console test of the list logic (20,000 random old and new lists: the result always equals the new
  list; identical list: no changes; one new card: one insert; one removed card: one remove) and on MuMu with a 65-mod catalog
  (while a slow sync ran, the library was opened and scrolled, and after the reload with a mod renamed, one removed and one
  added the same cards were still in view), and with previews added, replaced and removed while the library was open.

## A replaced preview kept showing the old picture (found and fixed 2026-09-26)

While testing previews that arrive, change and disappear with the library open, a replaced preview kept showing the OLD
picture although the new file was on the phone (checked byte for byte). The phone's image loader (Glide, which .NET MAUI uses
on Android for file, stream and font sources) keeps decoded pictures under a key made from the file path, with no setting to
switch that off and no check of the file's write time, and a preview always lived at the same path (`preview.png`). Deleting
the file first does not clear it; a fresh `ImageSource` for the same path does not either; `UriImageSource` with caching off
cannot load local files on Android (Glide fails to load them).

The fix is the usual one, a different path for a different picture, and it is kept out of the download code:
`LocalModStorage.StampPreview` (an instance method since 2026-10-06; `StampImages` since 2026-10-20, which stamps the card
image the same way) renames a just-downloaded `preview.png` to `preview.<UTC ticks>.png`, and `ModListViewModel`
calls it before it looks the preview up. The existing `preview.*` lookup still finds it and the sync's cleanup of an outdated
preview still deletes it, so at most one preview file exists per mod (checked on the device). Because the path changes, the
picture the card shows (its card image since 2026-10-20, the preview while there is none) changes path too, and the card
updates in place without a blink.

Checked on MuMu with the library open during a slow sync: no preview to a red one (the card turned red), red to blue (blue,
never absent, no app restart), and removed (the placeholder, no file left).

## Notes

- A search or filter change also keeps the list where it is now, instead of jumping to the top; when the list gets shorter the
  view simply clamps to its end.
- `FilterChip` had its own copy of the change notification; it derives from `ObservableObject` too now (2026-09-26).
