# The desktop library says when the mod server is not connected

- **Status:** Done 2026-10-20 (step 7.1 of [../desktop-app.md](../desktop-app.md))
- **Origin:** user, 2026-10-20, while testing the export on their PC (the shipped Api had not started)
- **Related:** [../desktop-app.md](../desktop-app.md)

## What

When the desktop app is not connected to the mod server, the mod library stays empty, with nothing saying why. It
should tell the user that the mod server is not connected, so the mods cannot be read, and not look like a library
without mods.

## Found so far

The library's view model already has the text: when the search for the mod server ends without finding it,
`ModLibraryViewModel` shows "Not connected to the mod server." as the text for no cards (`EmptyText`, through the
`CollectionView`'s `EmptyView`). In the user's test the library was empty without it, so something keeps it from showing:
the empty view not drawn on Windows, or the library in another state than "not found" (still searching, or loaded before
the search ended).

## Done

- The cause: on Windows the `CollectionView` never drew its `EmptyView`, so none of its texts showed (not connected, no
  mods, no matches, loading, reading failed). Seen on the user's PC and in the Windows Sandbox: the search had ended
  ("Not found") and the library stayed blank.
- The library's page now shows them itself, over the empty list (`ModLibraryViewModel.HasNoCards`). Since the move to
  .NET 11 (2026-11-16) MAUI draws the `EmptyView`, so these texts are the list's `EmptyView` and `HasNoCards` is gone.
  Not connected is
  more than a line: the mod server's icon in the warning's colour, "Not connected to the mod server", that the mods
  cannot be shown until the app finds it, and "Search again" (`SearchAgainCommand`, the search the sidebar's mod server
  card starts). The library now loads again on every change of the search, so a search that starts again shows
  "Loading mods..." in its place.
- Tried in the Windows Sandbox (recorded), with the shipped Api hidden: not connected, Search again back to loading and
  to not connected, then with the Api back, connected and "No mods in the library yet.".
