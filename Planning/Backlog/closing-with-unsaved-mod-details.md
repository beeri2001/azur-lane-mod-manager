# Closing the desktop app loses unsaved mod details without asking

- **Status:** Built (2026-12-03), tried in the app with mod details and the import review, not yet with a preview position or a running import
- **Origin:** found 2026-12-03, while writing the feature pages
- **Related:** [closing-during-an-import-loses-failed-mods.md](closing-during-an-import-loses-failed-mods.md),
  [import-review-ends-without-asking.md](import-review-ends-without-asking.md)

## What

Leaving a mod's details with unsaved changes asks "Discard changes?", but closing the window does not: the app closes
and the changes are lost. Seen in the app.

## Cause

Nothing in the desktop app handles the window's closing. Only the navigation asks pages that are an
`ILeaveConfirmation`.

## Done

- `CloseConfirmation` asks when a page of any section has unsaved changes (mod details, preview position), an import
  review is open, changed or not, or an import still runs (chosen by the user, 2026-12-03).
- Windows shutting down and the app updating itself do not ask.
