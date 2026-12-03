# The import review ends without asking

- **Status:** Built (2026-12-03), tried in the app
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [import-button-warns-of-mods-to-check.md](import-button-warns-of-mods-to-check.md)

## What

The desktop app's import review can end, with everything edited in it, without a question:

1. **Import in the sidebar.** Choosing Import again while the review shows goes back to the import's start. Seen in the
   app.
2. **Import with mods that are not ready.** Only the ready mods are imported; the mods to check and to fix, and their
   edits, are gone once the review closes. Seen in the app with a mod to check. The orange button and the line "9 of 10
   mods will be imported" are the only warning.

## Cause

1. `SectionNavigator` only asks a page that is an `ILeaveConfirmation`. `ModDetailsPage` and `PreviewEditorPage` are;
   `ImportReviewPage` is not.
2. `ImportReviewViewModel.UploadAsync` uploads the ready mods and closes the review. Nothing keeps the others: only mods
   whose upload failed are kept.

## Done

- Import sends the ready mods and keeps the review open with the others (chosen by the user, 2026-12-03). Import waits
  until that import ends.
- Choosing Import in the sidebar, and Cancel, always ask first (chosen by the user, 2026-12-03).
