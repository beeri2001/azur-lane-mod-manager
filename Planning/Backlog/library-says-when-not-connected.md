# The desktop library says when the mod server is not connected

- **Status:** To do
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

## Open

- Find out why the text does not show, and fix that.
- Whether "not connected" deserves more than the empty view's line: something more visible (the home page's mod server
  card's look), with a way to search again from the library.
