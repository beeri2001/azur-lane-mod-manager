# The import review's import button turns orange while mods are still to check

- **Status:** Open (small UI change, not planned yet)
- **Origin:** user, 2026-11-16 ("When 1 or more mods are still 'to review', make the button orange.")
- **Related:** [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md)

## What

In the desktop app's import review, the button that imports the proposed mods is orange (`AppPalette`'s
`NeedsAttention`, the warning colour) while one or more mods are in the "To check" state, and has its usual colour once
none are.
It stays usable: the colour only tells the user that some mods have not been looked at yet.

## To check before building

- That "to review" is the review's "To check" state (`StateToCheck`), and whether "To fix" counts too.
- Which button: the one that imports all the proposed mods, or also the one that imports a single mod.
