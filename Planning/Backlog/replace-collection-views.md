# Replace the CollectionViews

- **Status:** Open: the lists keep their `CollectionView`s for now; what replaces them is not decided
- **Origin:** user, 2026-10-28, while fixing the import review's rows that a screen reader read as a type name
- **Related:** [library-says-when-not-connected.md](library-says-when-not-connected.md),
  [update-maui-to-10-0-90.md](update-maui-to-10-0-90.md)

## What

MAUI's `CollectionView` has needed a workaround in every app it is used in. Three lists still use it: the desktop
library's cards (`ModLibraryPage`), the import review's mods (`ImportReviewPage`) and the phone's mod list
(`ModListPage`). The smaller lists in the details panes are `BindableLayout`s already.

Its problems so far:
- On Windows it never drew its `EmptyView`; the desktop library shows its texts for no mods itself (2026-10-20).
- On Windows a screen reader read every item as MAUI's wrapper type (`ItemTemplateContext`); `ListItemNamer` names the
  items after their view model's name (2026-10-28).
- On Android its items were sized wrongly after a rotation and it lost its scroll position, until the MAUI update.
- Possibly: the desktop library goes back to the top after a mod's details page (to check while fixing that).

## Open points

- What replaces it. A `BindableLayout` in a `ScrollView` creates every item at once, which is slow for a library of
  hundreds of mods; a large list needs something that only creates the items on screen.
- Remove the workarounds with them: `ListItemNamer` and its `INamedListItem` (kept for now, but the user sees them as
  bloat that only exists for the `CollectionView`), and the library's own texts for no mods if the replacement shows
  an empty list's text itself. Whatever replaces it must still give its items a name a screen reader can read.
