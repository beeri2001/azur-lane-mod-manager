# The import review's import button turns orange while mods are still to check

- **Status:** Done (2026-11-16)
- **Origin:** user, 2026-11-16 ("When 1 or more mods are still 'to review', make the button orange.")
- **Related:** [../desktop-app.md](../desktop-app.md), [../importer.md](../importer.md)

## What

In the desktop app's import review, the button that imports the proposed mods is orange (`AppPalette`'s
`NeedsAttention`, the warning colour) while one or more mods are in the "To check" state, and has its usual colour once
none are.
It stays usable: the colour only tells the user that some mods have not been looked at yet.

## Done

- "To review" is the review's "To check" state (`ModReviewState.ToCheck`); the review has no "To fix" state, and
  mods that are not valid or left out do not change the colour.
- The button is the review's Upload button, the only one that imports: it uploads the ready mods and leaves the mods
  to check behind, which is why it warns.
- `ImportReviewViewModel.HasModsToCheck` is set with the review's counts, and a trigger on the button sets
  `AppColors.StatusWarning` (`AppPalette.Status.Warning`) while it is true.
